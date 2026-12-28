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
    // Week 2.
    [Deck("AdvGemelas", "AI_AdvGemelas", "NotFinished")]
    [Deck("AdvCarbon", "AI_AdvCarbon", "NotFinished")]
    [Deck("AdvVentisca", "AI_AdvVentisca", "NotFinished")]
    [Deck("AdvOropel", "AI_AdvOropel", "NotFinished")]
    [Deck("AdvVillancico", "AI_AdvVillancico", "NotFinished")]
    [Deck("AdvAurora", "AI_AdvAurora", "NotFinished")]
    [Deck("AdvNox", "AI_AdvNox", "NotFinished")]
    // Week 3.
    [Deck("AdvSabueso", "AI_AdvSabueso", "NotFinished")]
    [Deck("AdvBardo", "AI_AdvBardo", "NotFinished")]
    [Deck("AdvVelera", "AI_AdvVelera", "NotFinished")]
    [Deck("AdvReno", "AI_AdvReno", "NotFinished")]
    [Deck("AdvRelojeria", "AI_AdvRelojeria", "NotFinished")]
    [Deck("AdvSierpe", "AI_AdvSierpe", "NotFinished")]
    [Deck("AdvSolsticio", "AI_AdvSolsticio", "NotFinished")]
    // Week 4.
    [Deck("AdvEspectro", "AI_AdvEspectro", "NotFinished")]
    [Deck("AdvGuardia", "AI_AdvGuardia", "NotFinished")]
    [Deck("AdvPrimero", "AI_AdvPrimero", "NotFinished")]
    // Chronicles campaign rivals, from the easiest to the hardest.
    [Deck("CrWarrior", "AI_CrWarrior", "NotFinished")]
    [Deck("CrInsect", "AI_CrInsect", "NotFinished")]
    [Deck("CrOcean", "AI_CrOcean", "NotFinished")]
    [Deck("CrZombie", "AI_CrZombie", "NotFinished")]
    [Deck("CrFlip", "AI_CrFlip", "NotFinished")]
    [Deck("CrDragon", "AI_CrDragon", "NotFinished")]
    // Second arc.
    [Deck("CrReptile", "AI_CrReptile", "NotFinished")]
    [Deck("CrSpell", "AI_CrSpell", "NotFinished")]
    [Deck("CrBurn", "AI_CrBurn", "NotFinished")]
    [Deck("CrGrave", "AI_CrGrave", "NotFinished")]
    [Deck("CrFiend", "AI_CrFiend", "NotFinished")]
    [Deck("CrSerpent", "AI_CrSerpent", "NotFinished")]
    // Chronicles visiting gods.
    [Deck("CrFalcon", "AI_CrFalcon", "NotFinished")]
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
                { _CardId.MysticalSpaceTyphoon, SpellTrapRemoval },
                { _CardId.DustTornado, SpellTrapRemoval },
                { _CardId.HeavyStorm, DefaultHeavyStorm },
                { _CardId.HarpiesFeatherDuster, DefaultHarpiesFeatherDusterFirst },
                { _CardId.BookOfMoon, BookOfMoon },
                { _CardId.Scapegoat, Scapegoat },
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
            foreach (int trick in GoatCards.BattleProtection)
                _knownActivations[trick] = BattleProtection;
            foreach (int boost in GoatCards.AttackBoosts.Keys)
                _knownActivations[boost] = AttackBoost;
            foreach (int equip in GoatCards.FriendlyEquips.Keys)
                _knownActivations[equip] = EquipOwnMonster;

            AddExecutor(ExecutorType.Activate, KnownActivation);
            AddExecutor(ExecutorType.SpSummon, SpecialSummon);
            AddExecutor(ExecutorType.Activate, GenericActivation);
            AddExecutor(ExecutorType.Summon, NormalSummon);
            AddExecutor(ExecutorType.MonsterSet, MonsterSet);
            AddExecutor(ExecutorType.Repos, MonsterRepos);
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
            // A face-up pick among our own monsters is a boost: it goes to the one that can still attack.
            if (hint == HintMsg.Faceup && cards.Count > 0 && cards.All(card => card.Controller == 0))
                return cards
                    .OrderByDescending(card => card.IsAttack() && !card.Attacked)
                    .ThenByDescending(card => card.Attack)
                    .Take(Math.Max(min, 1))
                    .ToList();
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
            if (_knownActivations[OfficialCode(Card)]())
                return true;
            return TargetedByOpponent(Card) && UseBeforeLosing();
        }

        // The opponent's last chain link targets this set card: it is about to
        // be destroyed or flipped, so use it now when it still does something.
        private bool TargetedByOpponent(ClientCard card)
        {
            return Duel.LastChainPlayer == 1 && Duel.LastChainTargets.Contains(card);
        }

        private bool UseBeforeLosing()
        {
            int code = OfficialCode(Card);
            if (code == _CardId.BookOfMoon)
            {
                ClientCard monster = Enemy.GetMonsters()
                    .Where(card => card.IsFaceup() && !IsHandledInCurrentChain(card) && !GivesFlipBack(card))
                    .GetHighestAttackMonster(true)
                    ?? Bot.GetMonsters().FirstOrDefault(card => card.IsFaceup() && card.HasType(CardType.Flip));
                if (monster == null)
                    return false;
                AI.SelectCard(monster);
                return true;
            }
            if (code == _CardId.MysticalSpaceTyphoon || code == _CardId.DustTornado)
            {
                ClientCard target = Enemy.GetSpells().FirstOrDefault(card => !IsHandledInCurrentChain(card));
                if (target == null)
                    return false;
                AI.SelectCard(target);
                return true;
            }
            if (code == _CardId.Scapegoat)
                return Bot.GetMonsterCount() <= 1;
            if (code == _CardId.CallOfTheHaunted)
                return Bot.Graveyard.Any(card => card.IsMonster()) || Enemy.Graveyard.Any(card => card.IsMonster());
            if (code == _CardId.CompulsoryEvacuationDevice)
                return Enemy.GetMonsterCount() > 0;
            return false;
        }

        // Book of Moon, in order: save our monster from an opposing card that
        // needs it face-up; stop an attack that hurts; re-arm our own Flip
        // monster in the opponent's End Phase; in our Main Phase 1, flip down
        // the opposing monster that blocks our attack. Never on an opposing Flip
        // monster or Tsukuyomi, which would get its effect again.
        private bool BookOfMoon()
        {
            if (Duel.CurrentChain.Any(card => card.Controller == 0 && OfficialCode(card) == _CardId.BookOfMoon))
                return false;

            ClientCard last = Duel.CurrentChain.LastOrDefault();
            if (last != null)
            {
                if (last.Controller != 1 || !GoatCards.NeedsFaceUpTarget.Contains(OfficialCode(last)))
                    return false;
                ClientCard saved = Duel.LastChainTargets
                    .FirstOrDefault(card => card.Controller == 0 && card.Location == CardLocation.MonsterZone && card.IsFaceup());
                if (saved == null)
                    return false;
                AI.SelectCard(saved);
                return true;
            }

            if (Duel.Player == 1)
            {
                if (Bot.UnderAttack)
                {
                    ClientCard attacker = Enemy.BattlingMonster;
                    if (attacker == null || !attacker.IsFaceup() || !AttackHurts(attacker, Bot.BattlingMonster))
                        return false;
                    if (GivesFlipBack(attacker) && Bot.BattlingMonster != null)
                        return false;
                    AI.SelectCard(attacker);
                    return true;
                }
                if (Duel.Phase == DuelPhase.End)
                {
                    ClientCard flip = Bot.GetMonsters().FirstOrDefault(card => card.IsFaceup() && card.HasType(CardType.Flip));
                    if (flip == null)
                        return false;
                    AI.SelectCard(flip);
                    return true;
                }
                return false;
            }

            if (Duel.Phase != DuelPhase.Main1)
                return false;
            ClientCard blocker = PathBlocker();
            if (blocker == null)
                return false;
            AI.SelectCard(blocker);
            return true;
        }

        private bool GivesFlipBack(ClientCard card)
        {
            return card.HasType(CardType.Flip) || OfficialCode(card) == 34853266; // Tsukuyomi
        }

        // A direct attack of 1000 or more (or lethal), or one that destroys our monster.
        private bool AttackHurts(ClientCard attacker, ClientCard defender)
        {
            if (defender == null)
                return attacker.Attack >= 1000 || attacker.Attack >= Bot.LifePoints;
            if (defender.IsAttack())
                return attacker.Attack >= defender.Attack;
            return attacker.Attack > defender.Defense;
        }

        // The strongest face-up opposing monster that none of our attackers beats
        // now but one of them beats once it is face-down (its DEF).
        private ClientCard PathBlocker()
        {
            List<ClientCard> attackers = Bot.GetMonsters()
                .Where(card => card.IsFaceup() && !card.Attacked && card.Attack > 0)
                .ToList();
            if (attackers.Count == 0)
                return null;
            int ourBest = attackers.Max(card => card.Attack);
            return Enemy.GetMonsters()
                .Where(card => card.IsFaceup() && !GivesFlipBack(card) && !IsHandledInCurrentChain(card)
                    && card.GetDefensePower() >= ourBest && card.Defense < ourBest)
                .OrderByDescending(card => card.Attack)
                .FirstOrDefault();
        }

        // MST and Dust Tornado: break an opposing Continuous, Equip or Field card
        // in response to its activation; otherwise keep human timing (floodgates
        // at once, set cards at the opponent's End Phase or in our Main Phase 1),
        // never during the Battle Phase.
        private bool SpellTrapRemoval()
        {
            ClientCard last = Duel.CurrentChain.LastOrDefault();
            if (last != null && last.Controller == 1 && last.Location == CardLocation.SpellZone
                && !IsHandledInCurrentChain(last)
                && (last.HasType(CardType.Continuous) || last.HasType(CardType.Equip) || last.HasType(CardType.Field)))
            {
                AI.SelectCard(last);
                return true;
            }
            if (Duel.LastChainPlayer == 0 || IsBattlePhase())
                return false;
            return DefaultEndPhaseSpellTrapRemoval();
        }

        private bool IsBattlePhase()
        {
            return Duel.Phase >= DuelPhase.BattleStart && Duel.Phase <= DuelPhase.Battle;
        }

        // Waboku, Threatening Roar and Negate Attack wait for an attack that hurts:
        // a direct attack, or one that would destroy one of our monsters.
        private bool BattleProtection()
        {
            if (Duel.Player != 1 || !Bot.UnderAttack)
                return false;
            ClientCard attacker = Enemy.BattlingMonster;
            ClientCard defender = Bot.BattlingMonster;
            if (attacker == null)
                return false;
            if (defender == null)
                return true;
            if (defender.IsAttack())
                return attacker.Attack >= defender.Attack;
            return attacker.Attack > defender.Defense;
        }

        // Rush Recklessly and the like: on our turn, in Main Phase 1 or the Battle
        // Phase, when the boost lets a monster that can still attack beat what
        // stops it; on the opponent's turn, to win a battle we would lose. Never
        // at the first open window of the turn.
        private bool AttackBoost()
        {
            int boost = GoatCards.AttackBoosts[OfficialCode(Card)];
            if (Duel.Player == 1)
            {
                ClientCard defender = Bot.BattlingMonster;
                ClientCard attacker = Enemy.BattlingMonster;
                if (!Bot.UnderAttack || defender == null || attacker == null || !defender.IsAttack())
                    return false;
                if (attacker.Attack < defender.Attack || defender.Attack + boost <= attacker.Attack)
                    return false;
                AI.SelectCard(defender);
                return true;
            }
            if (Duel.Phase != DuelPhase.Main1 && !IsBattlePhase())
                return false;
            List<ClientCard> blockers = Enemy.GetMonsters().ToList();
            if (blockers.Count == 0)
                return false;
            int wall = blockers.Max(card => card.GetDefensePower());
            ClientCard striker = Bot.GetMonsters()
                .Where(card => card.IsFaceup() && card.IsAttack() && !card.Attacked && !IsHandledInCurrentChain(card)
                    && card.Attack <= wall && card.Attack + boost > wall)
                .OrderByDescending(card => card.Attack)
                .FirstOrDefault();
            if (striker == null)
                return false;
            AI.SelectCard(striker);
            return true;
        }

        // Defense only for a monster that an opposing attacker beats and that holds
        // better on its DEF; never while our Swords of Revealing Light stop attacks.
        // A monster in defense comes back to attack when nothing on the field beats it.
        private bool MonsterRepos()
        {
            if (Card.IsFacedown() && FlipToStrike())
                return true;
            if (Card.IsFacedown() || Card.IsMonsterInvincible() || Card.Attack == 0)
                return DefaultMonsterRepos();
            int threat = Enemy.GetMonsters()
                .Where(card => card.IsFaceup() && card.IsAttack())
                .Select(card => card.Attack)
                .DefaultIfEmpty(0)
                .Max();
            bool swordsUp = Bot.HasInSpellZone(GoatCards.SwordsOfRevealingLight, true);
            if (Card.IsAttack())
                return !swordsUp && threat > Card.Attack && Card.Defense > Card.Attack;
            return swordsUp || threat <= Card.Attack || Card.Attack >= Card.Defense;
        }

        // Removal that can also hit our own cards needs a target on the opponent's side.
        private bool HasOpposingTarget(ClientCard card)
        {
            int code = OfficialCode(card);
            if (GoatCards.TargetsFaceDownMonster.Contains(code))
                return Enemy.GetMonsters().Any(monster => monster.IsFacedown());
            if (GoatCards.TargetsFaceUpMonster.Contains(code))
                return Enemy.GetMonsters().Any(monster => monster.IsFaceup());
            if (GoatCards.TargetsMonster.Contains(code))
                return Enemy.GetMonsterCount() > 0;
            if (GoatCards.TargetsSpellTrap.Contains(code))
                return Enemy.GetSpells().Count > 0;
            return true;
        }

        private bool SpecialSummon()
        {
            return !DefaultCheckWhetherCardIsNegated(Card);
        }

        private bool GenericActivation()
        {
            if (IsKnown(Card) || DefaultCheckWhetherCardIsNegated(Card))
                return false;
            // An Equip Spell we know nothing about waits for a face-up monster of ours.
            if (Card.HasType(CardType.Equip) && !GoatCards.EquipsForOthers.Contains(OfficialCode(Card))
                && !Bot.GetMonsters().Any(card => card.IsFaceup()))
                return false;
            // Never answer our own chain link with another card.
            if (Duel.LastChainPlayer == 0)
                return false;
            if (!HasOpposingTarget(Card))
                return false;
            if (TargetedByOpponent(Card))
                return true;

            if (Card.IsMonster())
                return true;
            if (Card.IsTrap())
                return TrapWindow();
            if (Card.HasType(CardType.QuickPlay) && Duel.Player == 1)
                return OpponentChainWorthAnswering();
            if (Card.HasType(CardType.Continuous) && Bot.HasInSpellZone(Card.Id, true))
                return false;
            // On our turn a Quick-Play waits for a Main Phase, never the Draw or Standby Phase.
            if (Card.HasType(CardType.QuickPlay))
                return Duel.Phase == DuelPhase.Main1 || Duel.Phase == DuelPhase.Main2;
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

        // Scapegoat is a shield: tokens when an attack would hurt, never spent
        // at the End Phase. A chain link that targets it uses it first (UseBeforeLosing).
        private bool Scapegoat()
        {
            if (Duel.Player != 1 || !Bot.UnderAttack)
                return false;
            ClientCard attacker = Enemy.BattlingMonster;
            return attacker != null && AttackHurts(attacker, Bot.BattlingMonster);
        }

        // Pre-errata Ring of Destruction deals the destroyed monster's ATK to
        // both players. In order: finish the opponent when we survive it;
        // destroy an attacker whose attack hurts; clear a monster that blocks
        // our attacks in their End Phase or our Main Phase 1. Never below the
        // profile's life floor, never on a small monster or a floater, and the
        // blocker case only while we lead on life points.
        private bool RingOfDestruction()
        {
            if (Duel.LastChainPlayer == 0)
                return false;
            List<ClientCard> targets = Enemy.GetMonsters()
                .Where(card => card.IsFaceup() && !IsHandledInCurrentChain(card) && card.Attack < Bot.LifePoints)
                .ToList();

            ClientCard lethal = targets
                .Where(card => card.Attack >= Enemy.LifePoints)
                .OrderBy(card => card.Attack)
                .FirstOrDefault();
            if (lethal != null)
            {
                AI.SelectCard(lethal);
                return true;
            }

            targets = targets
                .Where(card => Bot.LifePoints - card.Attack >= _profile.ChainLifeFloor
                    && card.Attack >= 1500 && !GoatCards.Floaters.Contains(OfficialCode(card)))
                .ToList();

            if (Duel.Player == 1 && Bot.UnderAttack)
            {
                ClientCard attacker = Enemy.BattlingMonster;
                if (attacker == null || !targets.Contains(attacker) || !AttackHurts(attacker, Bot.BattlingMonster))
                    return false;
                AI.SelectCard(attacker);
                return true;
            }

            bool window = (Duel.Player == 1 && Duel.Phase == DuelPhase.End)
                || (Duel.Player == 0 && Duel.Phase == DuelPhase.Main1);
            if (!window || Bot.LifePoints <= Enemy.LifePoints)
                return false;
            int ourBest = Bot.GetMonsterCount() == 0 ? 0 : Util.GetBestPower(Bot);
            ClientCard blocker = targets
                .Where(card => card.GetDefensePower() >= ourBest)
                .OrderByDescending(card => card.Attack)
                .FirstOrDefault();
            if (blocker == null)
                return false;
            AI.SelectCard(blocker);
            return true;
        }

        // Normal Summon the strongest monster that can be summoned now, when it
        // beats the opponent's best monster or their field is empty; the boss's
        // aggression moves that line. The ATK counts the Equip and Field Spells
        // we hold for it. Flip monsters are Set instead.
        private bool NormalSummon()
        {
            if (Card.HasType(CardType.Flip) || !DefaultMonsterSummon())
                return false;
            int attack = BoostedAttack(Card);
            if (Bot.Hand.Any(other => other != Card && other.IsMonster()
                && !other.HasType(CardType.Flip) && other.Level <= 4 && BoostedAttack(other) > attack))
                return false;
            if (Enemy.GetMonsterCount() == 0)
                return true;
            int enemyBest = Util.GetBestPower(Enemy);
            if (attack > enemyBest)
                return _profile.Aggression >= 0.3 || attack >= enemyBest + 300;
            // An aggressive boss also puts a decent beater on the field to pressure.
            return _profile.Aggression >= 0.7 && attack >= 1600;
        }

        // A face-down monster flips up in Main Phase 1 to attack when, with the
        // boosts we hold, it beats every opposing monster or they have none.
        // Flip monsters keep the default timing of their effect.
        private bool FlipToStrike()
        {
            if (Duel.Phase != DuelPhase.Main1 || Card.HasType(CardType.Flip) || Card.Attack == 0)
                return false;
            if (Bot.HasInSpellZone(GoatCards.SwordsOfRevealingLight, true) && Enemy.GetMonsterCount() > 0)
                return false;
            if (Enemy.GetMonsterCount() == 0)
                return true;
            return BoostedAttack(Card) > Util.GetBestPower(Enemy);
        }

        // A boosting Equip Spell goes on a face-up monster of ours that it fits,
        // first one that can still attack; with none, it waits in hand.
        private bool EquipOwnMonster()
        {
            if (Duel.Player != 0 || (Duel.Phase != DuelPhase.Main1 && Duel.Phase != DuelPhase.Main2))
                return false;
            StatBoost boost = GoatCards.FriendlyEquips[OfficialCode(Card)];
            ClientCard target = Bot.GetMonsters()
                .Where(card => card.IsFaceup() && boost.Fits(card) && !IsHandledInCurrentChain(card))
                .OrderByDescending(card => Duel.Phase == DuelPhase.Main1 && card.IsAttack() && !card.Attacked)
                .ThenByDescending(card => card.Attack)
                .FirstOrDefault();
            if (target == null)
                return false;
            AI.SelectCard(target);
            return true;
        }

        // The ATK a monster would have face-up on our field: the best Equip Spell
        // we hold for it (in hand or set) plus the active Field Spell, or ours in
        // hand when no Field Spell is active.
        private int BoostedAttack(ClientCard monster)
        {
            int equip = Bot.Hand.Concat(Bot.GetSpells().Where(card => card.IsFacedown()))
                .Select(card => BoostFrom(GoatCards.FriendlyEquips, card, monster))
                .DefaultIfEmpty(0)
                .Max();
            int field;
            ClientCard active = Bot.GetFieldSpellCard() ?? Enemy.GetFieldSpellCard();
            if (active != null && active.IsFaceup())
            {
                bool alreadyBoosted = monster.Location == CardLocation.MonsterZone && monster.IsFaceup();
                field = alreadyBoosted ? 0 : BoostFrom(GoatCards.FieldBoosts, active, monster);
            }
            else
            {
                field = Bot.Hand
                    .Select(card => BoostFrom(GoatCards.FieldBoosts, card, monster))
                    .DefaultIfEmpty(0)
                    .Max();
            }
            return monster.Attack + equip + field;
        }

        private int BoostFrom(Dictionary<int, StatBoost> table, ClientCard card, ClientCard monster)
        {
            StatBoost boost;
            if (card == null || card.Id == 0 || !table.TryGetValue(OfficialCode(card), out boost))
                return 0;
            return boost.Fits(monster) ? boost.Attack : 0;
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
