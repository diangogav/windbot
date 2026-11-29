using System;
using System.Collections.Generic;
using System.Linq;
using YGOSharp.OCGWrapper.Enums;
using WindBot;
using WindBot.Game;
using WindBot.Game.AI;

namespace WindBot.Game.AI.Decks
{
    // Generic bot for Goat Format (TCG April 2005) decks, with no logic tied
    // to one deck list: targets come from the core's select hint (CardValue),
    // turn play follows fixed priorities, and the handful of staples the
    // default executor already knows (MST, Heavy Storm, Book of Moon...) use
    // those routines. Goat decks play pre-errata copies whose passcodes differ
    // from the official ones, so those staples are matched by their official
    // code (the alias) instead of one executor per passcode.
    // Decks: AI_GoatControl.ydk by default; any Goat list through DeckFile or DeckCode.
    // NotFinished keeps it out of the random bot pool until it beats the Lucky baseline.
    [Deck("Goat", "AI_GoatControl", "NotFinished")]
    public class GoatExecutor : DefaultExecutor
    {
        private const int MaxSpellTrapSetsPerTurn = 3;

        private readonly Dictionary<int, Func<bool>> _knownActivations;
        private int _spellTrapSetsThisTurn;

        public GoatExecutor(GameAI ai, Duel duel)
            : base(ai, duel)
        {
            _knownActivations = new Dictionary<int, Func<bool>>
            {
                { _CardId.MysticalSpaceTyphoon, DefaultMysticalSpaceTyphoon },
                { _CardId.HeavyStorm, DefaultHeavyStorm },
                { _CardId.HarpiesFeatherDuster, DefaultHarpiesFeatherDusterFirst },
                { _CardId.BookOfMoon, DefaultBookOfMoon },
                { _CardId.Scapegoat, DefaultScapegoat },
                { _CardId.CallOfTheHaunted, DefaultCallOfTheHaunted },
                { _CardId.CompulsoryEvacuationDevice, DefaultCompulsoryEvacuationDevice },
                { _CardId.SolemnJudgment, DefaultSolemnJudgment },
                { _CardId.TorrentialTribute, DefaultTorrentialTribute },
                { _CardId.BottomlessTrapHole, DefaultBottomlessTrapHole },
                { _CardId.DarkHole, DefaultDarkHole },
                { _CardId.Raigeki, DefaultRaigeki },
                { _CardId.RingOfDestruction, RingOfDestruction }
            };

            AddExecutor(ExecutorType.Activate, KnownActivation);
            AddExecutor(ExecutorType.SpSummon, SpecialSummon);
            AddExecutor(ExecutorType.Activate, GenericActivation);
            AddExecutor(ExecutorType.Summon, NormalSummon);
            AddExecutor(ExecutorType.MonsterSet, MonsterSet);
            AddExecutor(ExecutorType.Repos, DefaultMonsterRepos);
            AddExecutor(ExecutorType.SpellSet, SpellTrapSet);
        }

        public override void OnNewTurn()
        {
            base.OnNewTurn();
            _spellTrapSetsThisTurn = 0;
        }

        public override IList<ClientCard> OnSelectCard(IList<ClientCard> cards, int min, int max, int hint, bool cancelable)
        {
            // A routine that chose its targets on activation (AI.SelectCard) wins.
            if (AI.HaveSelectedCards())
                return null;
            IList<ClientCard> baseSelection = base.OnSelectCard(cards, min, max, hint, cancelable);
            if (baseSelection != null)
                return baseSelection;
            return CardValue.ByHint(cards, hint, min, max);
        }

        public override IList<ClientCard> OnSelectTribute(IList<ClientCard> cards, int min, int max, int hint, bool cancelable)
        {
            if (AI.HaveSelectedCards())
                return null;
            return CardValue.ByHint(cards, HintMsg.Release, min, max);
        }

        public override IList<ClientCard> OnSelectFusionMaterial(IList<ClientCard> cards, int min, int max)
        {
            return CardValue.ByHint(cards, HintMsg.FusionMaterial, min, max);
        }

        private int OfficialCode(ClientCard card)
        {
            return card.Alias != 0 ? card.Alias : card.Id;
        }

        private bool IsKnown(ClientCard card)
        {
            return card != null && _knownActivations.ContainsKey(OfficialCode(card));
        }

        private bool KnownActivation()
        {
            if (!IsKnown(Card))
                return false;
            if (DefaultCheckWhetherCardIsNegated(Card))
                return false;
            return _knownActivations[OfficialCode(Card)]();
        }

        private bool SpecialSummon()
        {
            return !DefaultCheckWhetherCardIsNegated(Card);
        }

        private bool GenericActivation()
        {
            if (IsKnown(Card) || DefaultCheckWhetherCardIsNegated(Card))
                return false;
            // Never answer our own chain link with another card.
            if (Duel.LastChainPlayer == 0)
                return false;

            if (Card.IsMonster())
                return true;
            if (Card.IsTrap())
                return TrapWindow();
            if (Card.HasType(CardType.QuickPlay) && Duel.Player == 1)
                return Duel.LastChainPlayer == 1;
            if (Card.HasType(CardType.Continuous) && Bot.HasInSpellZone(Card.Id, true))
                return false;
            return Duel.Player == 0;
        }

        // The core offers a trap only where it can be activated, so Mirror Force
        // and Sakuretsu Armor come up on an attack and Drop Off on a draw. Free
        // chain traps wait for the opponent to act or for their Draw and End
        // Phases instead of being spent at the first open window.
        private bool TrapWindow()
        {
            bool opponentActed = Duel.LastChainPlayer == 1
                || (Duel.LastChainPlayer == -1 && Duel.LastSummonPlayer == 1);
            if (Duel.Player == 0)
                return opponentActed;
            return opponentActed
                || Bot.UnderAttack
                || Duel.Phase == DuelPhase.Draw
                || Duel.Phase == DuelPhase.End;
        }

        // Pre-errata Ring of Destruction deals the destroyed monster's ATK to
        // both players: never pick a monster whose ATK would end the bot first.
        private bool RingOfDestruction()
        {
            if (Duel.LastChainPlayer == 0)
                return false;
            List<ClientCard> targets = Enemy.GetMonsters()
                .Where(card => card.IsFaceup() && card.Attack < Bot.LifePoints)
                .OrderByDescending(card => card.Attack)
                .ToList();
            ClientCard lethal = targets.FirstOrDefault(card => card.Attack >= Enemy.LifePoints);
            ClientCard target = lethal ?? targets.FirstOrDefault(card => card.Attack >= Util.GetBestPower(Bot));
            if (target == null)
                return false;
            AI.SelectCard(target);
            return true;
        }

        // Normal Summon the strongest monster that can be summoned now, when it
        // beats the opponent's best monster or their field is empty. Flip
        // monsters are Set instead.
        private bool NormalSummon()
        {
            if (Card.HasType(CardType.Flip) || !DefaultMonsterSummon())
                return false;
            if (Bot.Hand.Any(other => other != Card && other.IsMonster()
                && !other.HasType(CardType.Flip) && other.Level <= 4 && other.Attack > Card.Attack))
                return false;
            if (Enemy.GetMonsterCount() == 0)
                return true;
            return Card.Attack > Util.GetBestPower(Enemy);
        }

        // Set a monster when no Normal Summon was worth it: a Flip monster first,
        // otherwise the best defender.
        private bool MonsterSet()
        {
            if (Card.Level > 4)
                return false;
            bool flipInHand = Bot.Hand.Any(other => other.IsMonster() && other.Level <= 4 && other.HasType(CardType.Flip));
            if (flipInHand)
                return Card.HasType(CardType.Flip);
            return !Bot.Hand.Any(other => other != Card && other.IsMonster()
                && other.Level <= 4 && other.Defense > Card.Defense);
        }

        // Set Traps and Quick-Play Spells for the opponent's turn: in Main Phase 2,
        // or in Main Phase 1 when no attack is coming (first turn, or no monster
        // that would attack), at most three a turn and keeping one zone free.
        private bool SpellTrapSet()
        {
            if (!(Card.IsTrap() || Card.HasType(CardType.QuickPlay)))
                return false;
            if (_spellTrapSetsThisTurn >= MaxSpellTrapSetsPerTurn || Bot.GetSpellCountWithoutField() >= 4)
                return false;
            if (Duel.Phase == DuelPhase.Main1 && AttackIsComing())
                return false;
            _spellTrapSetsThisTurn++;
            return true;
        }

        private bool AttackIsComing()
        {
            if (Duel.Turn == 1)
                return false;
            int enemyBest = Enemy.GetMonsterCount() == 0 ? -1 : Util.GetBestPower(Enemy);
            return Bot.GetMonsters().Any(card => card.IsAttack() && !card.Attacked && card.Attack > enemyBest);
        }
    }
}
