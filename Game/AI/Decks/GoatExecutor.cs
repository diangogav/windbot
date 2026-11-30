using System;
using System.Collections.Generic;
using System.Linq;
using YGOSharp.OCGWrapper.Enums;
using WindBot;
using WindBot.Game;
using WindBot.Game.AI;
using WindBot.Game.AI.Enums;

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
    // Sample bosses: one executor, a deck each, behaviour from Decks/goat-bosses.json.
    [Deck("GoatSampleMachine", "AI_GoatSampleMachine", "NotFinished")]
    [Deck("GoatSampleFire", "AI_GoatSampleFire", "NotFinished")]
    // Advent calendar (December), week 1: one Frost Sentinel per door, see Decks/goat-bosses.json.
    [Deck("AdvFenn", "AI_AdvFenn", "NotFinished")]
    [Deck("AdvCeniza", "AI_AdvCeniza", "NotFinished")]
    [Deck("AdvFarolero", "AI_AdvFarolero", "NotFinished")]
    [Deck("AdvPina", "AI_AdvPina", "NotFinished")]
    [Deck("AdvCascabel", "AI_AdvCascabel", "NotFinished")]
    [Deck("AdvCarambano", "AI_AdvCarambano", "NotFinished")]
    [Deck("AdvJengibre", "AI_AdvJengibre", "NotFinished")]
    public class GoatExecutor : DefaultExecutor
    {
        private const int MaxSpellTrapSetsPerTurn = 3;

        private readonly Dictionary<int, Func<bool>> _knownActivations;
        private readonly GoatBossProfile _profile;
        private int _spellTrapSetsThisTurn;

        public GoatExecutor(GameAI ai, Duel duel)
            : base(ai, duel)
        {
            _profile = GoatBossProfile.For(ai.Game.Deck);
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
            // Solemn Judgment keeps its default routine; the other negators wait for removal or a big summon.
            foreach (int negator in GoatCards.Negation)
            {
                if (!_knownActivations.ContainsKey(negator))
                    _knownActivations.Add(negator, NegationResponse);
            }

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
            return CardValue.ByHint(cards, hint, min, max, GoatValue);
        }

        public override IList<ClientCard> OnSelectTribute(IList<ClientCard> cards, int min, int max, int hint, bool cancelable)
        {
            if (AI.HaveSelectedCards())
                return null;
            return CardValue.ByHint(cards, HintMsg.Release, min, max, GoatValue);
        }

        public override IList<ClientCard> OnSelectFusionMaterial(IList<ClientCard> cards, int min, int max)
        {
            return CardValue.ByHint(cards, HintMsg.FusionMaterial, min, max, GoatValue);
        }

        // Spirit Reaper survives battle and Giant Germ hurts the attacker: leave them alone.
        public override bool OnPreBattleBetween(ClientCard attacker, ClientCard defender)
        {
            if (defender.IsFaceup() && !defender.IsDisabled() && GoatCards.DoNotAttack.Contains(OfficialCode(defender)))
                return false;
            // A cautious boss does not swing blindly into a face-down monster with a small attacker.
            if (_profile.Aggression < 0.4 && defender.IsFacedown() && attacker.Attack < 1900)
                return false;
            return base.OnPreBattleBetween(attacker, defender);
        }

        // Floaters (Sangan, Sinister Serpent...) gain value when they leave the
        // field: a poor removal target and the first card to pay a cost with.
        private int GoatValue(ClientCard card)
        {
            int value = CardValue.Value(card);
            if (card != null && card.Id != 0 && GoatCards.Floaters.Contains(OfficialCode(card)))
                return value / 4;
            return value;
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
            if (OfficialCode(Card) == _CardId.SolemnJudgment && Bot.LifePoints <= _profile.ChainLifeFloor)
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
                return OpponentChainWorthAnswering();
            if (Card.HasType(CardType.Continuous) && Bot.HasInSpellZone(Card.Id, true))
                return false;
            return Duel.Player == 0;
        }

        // The core offers a trap only where it can be activated, so Mirror Force
        // and Sakuretsu Armor come up on an attack and Drop Off on a draw. Free
        // chain traps answer removal and summons, and otherwise wait for the
        // opponent's End Phase instead of being spent at the first open window.
        private bool TrapWindow()
        {
            if (!_profile.HoldTraps)
                return EagerTrapWindow();
            bool summoned = Duel.LastChainPlayer == -1 && Duel.LastSummonPlayer == 1;
            bool answer = OpponentChainWorthAnswering() || summoned;
            if (Duel.Player == 0)
                return answer;
            if (answer || Bot.UnderAttack)
                return true;
            if (Duel.Phase == DuelPhase.Draw)
                return GoatCards.DrawWindow.Contains(OfficialCode(Card));
            return Duel.Phase == DuelPhase.End;
        }

        // A boss that does not hold its traps spends them at the first opposing
        // action, attack, Draw Phase or End Phase.
        private bool EagerTrapWindow()
        {
            bool opponentActed = Duel.LastChainPlayer == 1
                || (Duel.LastChainPlayer == -1 && Duel.LastSummonPlayer == 1);
            if (Duel.Player == 0)
                return opponentActed;
            return opponentActed || Bot.UnderAttack
                || Duel.Phase == DuelPhase.Draw || Duel.Phase == DuelPhase.End;
        }

        // Answer an opposing chain link when it is removal, or when our card
        // pays off on any link (Jar of Greed, Scapegoat...). A harmless link
        // such as Pot of Greed is not worth a card.
        private bool OpponentChainWorthAnswering()
        {
            if (Duel.LastChainPlayer != 1)
                return false;
            if (GoatCards.FreeValue.Contains(OfficialCode(Card)))
                return true;
            ClientCard last = Duel.CurrentChain.LastOrDefault();
            return last != null && last.Controller == 1 && GoatCards.Removal.Contains(OfficialCode(last));
        }

        // Magic Jammer, Seven Tools, Divine Wrath and Horn of Heaven: negate
        // opposing removal, or a summon of a monster that beats our field.
        private bool NegationResponse()
        {
            ClientCard last = Duel.CurrentChain.LastOrDefault();
            if (last != null)
                return last.Controller == 1 && GoatCards.Removal.Contains(OfficialCode(last));
            if (Duel.LastSummonPlayer != 1)
                return false;
            int ourBest = Bot.GetMonsterCount() == 0 ? 0 : Util.GetBestPower(Bot);
            return Enemy.GetMonsters().Any(card => card.IsFaceup() && card.Attack >= 1900 && card.Attack > ourBest);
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
        // beats the opponent's best monster or their field is empty; the boss's
        // aggression moves that line. Flip monsters are Set instead.
        private bool NormalSummon()
        {
            if (Card.HasType(CardType.Flip) || !DefaultMonsterSummon())
                return false;
            if (Bot.Hand.Any(other => other != Card && other.IsMonster()
                && !other.HasType(CardType.Flip) && other.Level <= 4 && other.Attack > Card.Attack))
                return false;
            if (Enemy.GetMonsterCount() == 0)
                return true;
            int enemyBest = Util.GetBestPower(Enemy);
            if (Card.Attack > enemyBest)
                return _profile.Aggression >= 0.3 || Card.Attack >= enemyBest + 300;
            // An aggressive boss also puts a decent beater on the field to pressure.
            return _profile.Aggression >= 0.7 && Card.Attack >= 1600;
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
