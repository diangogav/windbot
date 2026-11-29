using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.Serialization;
using System.Runtime.Serialization.Json;

namespace WindBot.Game.AI
{
    [DataContract]
    public class GoatBossProfileData
    {
        [DataMember(Name = "name")]
        public string Name { get; set; }
        [DataMember(Name = "aggression")]
        public double? Aggression { get; set; }
        [DataMember(Name = "holdTraps")]
        public bool? HoldTraps { get; set; }
        [DataMember(Name = "chainLifeFloor")]
        public int? ChainLifeFloor { get; set; }
    }

    /// <summary>
    /// How one Goat boss plays, read from Decks/goat-bosses.json by bot name.
    /// The boss's deck list comes from its [Deck] attribute on GoatExecutor.
    /// A boss without an entry, or a missing file, gets the defaults.
    /// </summary>
    public class GoatBossProfile
    {
        public const double DefaultAggression = 0.5;
        public const bool DefaultHoldTraps = true;
        public const int DefaultChainLifeFloor = 1000;

        private static readonly object LoadLock = new object();
        private static Dictionary<string, GoatBossProfile> _profiles;

        /// <summary>0 sets monsters and avoids blind attacks; 1 summons and attacks with anything decent.</summary>
        public double Aggression { get; private set; }
        /// <summary>True keeps free-chain traps for removal, summons and the End Phase; false spends them at the first opposing action.</summary>
        public bool HoldTraps { get; private set; }
        /// <summary>At or below these Life Points the bot stops paying Life Points to chain (Solemn Judgment).</summary>
        public int ChainLifeFloor { get; private set; }

        private GoatBossProfile(double aggression, bool holdTraps, int chainLifeFloor)
        {
            Aggression = Math.Max(0, Math.Min(1, aggression));
            HoldTraps = holdTraps;
            ChainLifeFloor = Math.Max(0, chainLifeFloor);
        }

        public static GoatBossProfile Default
        {
            get { return new GoatBossProfile(DefaultAggression, DefaultHoldTraps, DefaultChainLifeFloor); }
        }

        public static GoatBossProfile For(string deckName)
        {
            Dictionary<string, GoatBossProfile> profiles = Load();
            GoatBossProfile profile;
            if (deckName != null && profiles.TryGetValue(deckName, out profile))
                return profile;
            return Default;
        }

        private static Dictionary<string, GoatBossProfile> Load()
        {
            lock (LoadLock)
            {
                if (_profiles != null)
                    return _profiles;
                Dictionary<string, GoatBossProfile> profiles = new Dictionary<string, GoatBossProfile>();
                try
                {
                    DataContractJsonSerializer serializer = new DataContractJsonSerializer(typeof(GoatBossProfileData[]));
                    using (FileStream fs = Program.ReadFile("Decks", "goat-bosses", "json"))
                    {
                        GoatBossProfileData[] entries = (GoatBossProfileData[])serializer.ReadObject(fs);
                        foreach (GoatBossProfileData entry in entries.Where(entry => !String.IsNullOrEmpty(entry.Name)))
                        {
                            profiles[entry.Name] = new GoatBossProfile(
                                entry.Aggression ?? DefaultAggression,
                                entry.HoldTraps ?? DefaultHoldTraps,
                                entry.ChainLifeFloor ?? DefaultChainLifeFloor);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Logger.WriteErrorLine("Goat boss profiles not loaded, using defaults: " + ex.Message);
                }
                _profiles = profiles;
                return _profiles;
            }
        }
    }
}
