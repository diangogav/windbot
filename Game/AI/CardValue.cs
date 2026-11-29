using System;
using System.Collections.Generic;
using System.Linq;
using YGOSharp.OCGWrapper.Enums;

namespace WindBot.Game.AI
{
    /// <summary>
    /// Deck-agnostic card selection driven by the select hint the core sends
    /// before each selection (HINT_SELECTMSG). A gain for us (add to hand,
    /// summon, equip...) takes our best cards; a cost (tribute, discard,
    /// material...) pays with our worst; removal goes to the opponent's best.
    /// </summary>
    public static class CardValue
    {
        private const int SpellTrapValue = 1000;
        private const int FloodgateValue = 3000;
        private const int UnknownValue = 1500;
        private const int TributePenalty = 1000;

        private static readonly HashSet<int> GainHints = new HashSet<int>
        {
            HintMsg.AddToHand, HintMsg.Summon, HintMsg.SpSummon, HintMsg.ToField,
            HintMsg.Faceup, HintMsg.FaceupAttack, HintMsg.FaceupDefense, HintMsg.Set
        };

        private static readonly HashSet<int> CostHints = new HashSet<int>
        {
            HintMsg.Release, HintMsg.Tribute, HintMsg.Discard, HintMsg.FusionMaterial,
            HintMsg.SynchroMaterial, HintMsg.XyzMaterial, HintMsg.LinkMaterial,
            HintMsg.RemoveXyz, HintMsg.DeattachFrom
        };

        private static readonly HashSet<int> RemovalHints = new HashSet<int>
        {
            HintMsg.Destroy, HintMsg.Remove, HintMsg.ToGrave, HintMsg.ReturnToHand,
            HintMsg.ToDeck, HintMsg.Control, HintMsg.Disable, HintMsg.Facedown,
            HintMsg.FacedownDefense, HintMsg.PosChange, HintMsg.Target
        };

        /// <summary>
        /// Rough worth of a card where it stands: the better of ATK and DEF for
        /// a monster, a fixed value for a Spell or Trap, a guess for a card we
        /// cannot see. A monster in hand or Deck loses value per tribute it needs.
        /// </summary>
        public static int Value(ClientCard card)
        {
            if (card == null)
                return 0;
            if (card.Id == 0 || card.Data == null)
                return UnknownValue;
            if (card.IsFacedown() && card.Controller == 1)
                return UnknownValue;
            if (!card.IsMonster())
                return card.IsFaceup() && card.IsFloodgate() ? FloodgateValue : SpellTrapValue;

            int value = System.Math.Max(card.Attack, card.Defense);
            bool notOnField = card.Location == CardLocation.Hand || card.Location == CardLocation.Deck;
            if (notOnField && card.Level > 4)
                value -= TributePenalty * (card.Level > 6 ? 2 : 1);
            return value;
        }

        /// <summary>
        /// Chooses cards for a selection from its hint. Returns null when the
        /// list cannot satisfy <paramref name="min"/>, so the caller falls back
        /// to the default selection. <paramref name="value"/> replaces
        /// <see cref="Value"/> to weigh cards with format knowledge.
        /// </summary>
        public static IList<ClientCard> ByHint(IList<ClientCard> cards, int hint, int min, int max, Func<ClientCard, int> value = null)
        {
            Func<ClientCard, int> worth = value ?? new Func<ClientCard, int>(Value);
            if (cards == null || cards.Count < min)
                return null;
            if (max > cards.Count)
                max = cards.Count;

            List<ClientCard> ours = cards.Where(card => card.Controller == 0).ToList();
            List<ClientCard> theirs = cards.Where(card => card.Controller == 1).ToList();
            List<ClientCard> selected = new List<ClientCard>();

            if (hint == HintMsg.Equip)
            {
                // Our best monster first; an opposing one only if it is the only choice (Snatch Steal).
                selected.AddRange(ours.OrderByDescending(worth));
                selected.AddRange(theirs.OrderByDescending(worth));
                return selected.Take(min > 0 ? min : 1).Take(max).ToList();
            }

            if (CostHints.Contains(hint) || IsOwnCost(hint, ours, theirs))
            {
                selected.AddRange(ours.OrderBy(worth));
                selected.AddRange(theirs.OrderBy(worth));
                return selected.Take(min).ToList();
            }

            if (RemovalHints.Contains(hint))
            {
                // As many opposing cards as allowed, best first; ours only to reach the minimum.
                selected.AddRange(theirs.OrderByDescending(worth).Take(max));
                selected.AddRange(ours.OrderBy(worth).Take(System.Math.Max(0, min - selected.Count)));
                return selected.Count >= min ? selected : null;
            }

            if (GainHints.Contains(hint))
            {
                selected.AddRange(ours.OrderByDescending(worth));
                selected.AddRange(theirs.OrderByDescending(worth));
                return selected.Take(max).ToList();
            }

            // Unknown purpose: pick the minimum, best cards first.
            selected.AddRange(ours.OrderByDescending(worth));
            selected.AddRange(theirs.OrderByDescending(worth));
            return selected.Take(min).ToList();
        }

        // Banishing or sending our own cards from hand, field or GY is a cost
        // (Black Luster Soldier, Chaos Sorcerer) when no opposing card is offered;
        // from the Deck it is a gain.
        private static bool IsOwnCost(int hint, List<ClientCard> ours, List<ClientCard> theirs)
        {
            if (hint != HintMsg.Remove && hint != HintMsg.ToGrave)
                return false;
            return theirs.Count == 0 && ours.Count > 0 && ours.All(card => card.Location != CardLocation.Deck);
        }
    }
}
