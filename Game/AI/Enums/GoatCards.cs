using System.Collections.Generic;
using YGOSharp.OCGWrapper.Enums;

namespace WindBot.Game.AI.Enums
{
    // Goat Format (TCG April 2005) card roles for GoatExecutor, by official code.
    // Pre-errata copies carry their own passcodes; compare against the card's
    // alias (GoatExecutor.OfficialCode), not ClientCard.Id.
    public static class GoatCards
    {
        public const int SwordsOfRevealingLight = 72302403;

        // Quick-Play boosts of one of our monster's ATK until the end of the turn, by the amount they add.
        public static readonly Dictionary<int, int> AttackBoosts = new Dictionary<int, int>
        {
            { 70046172, 700 }, // Rush Recklessly
        };

        // Opposing cards that destroy, banish, take, flip, discard or bounce our cards.
        // A chain link from one of these is worth answering.
        public static readonly HashSet<int> Removal = new HashSet<int>
        {
            5318639, // Mystical Space Typhoon
            19613556, // Heavy Storm
            18144506, // Harpie's Feather Duster
            12580477, // Raigeki
            53129443, // Dark Hole
            71044499, // Nobleman of Crossout
            45986603, // Snatch Steal
            4031928, // Change of Heart
            74131780, // Exiled Force
            71413901, // Breaker the Magical Warrior
            33184167, // Tribe-Infecting Virus
            83555666, // Ring of Destruction
            97169186, // Smashing Ground
            66788016, // Fissure
            69162969, // Lightning Vortex
            53582587, // Torrential Tribute
            44095762, // Mirror Force
            56120475, // Sakuretsu Armor
            29401950, // Bottomless Trap Hole
            60082869, // Dust Tornado
            4178474, // Raigeki Break
            63356631, // Phoenix Wing Wind Blast
            14087893, // Book of Moon
            98045062, // Enemy Controller
            72989439, // Black Luster Soldier - Envoy of the Beginning
            9596126, // Chaos Sorcerer
            47507260, // Mystic Swordsman LV2
            51945556, // Zaborg the Thunder Monarch
            4929256, // Mobius the Frost Monarch
            26205777, // Thestalos the Firestorm Monarch
            16226786, // Night Assailant
            94192409, // Compulsory Evacuation Device
            7572887, // D.D. Warrior Lady
            19230407, // Offerings to the Doomed
            34853266, // Tsukuyomi
            77754944, // Widespread Ruin
            17375316, // Confiscation
            44763025, // Delinquent Duo
            55773067, // Drop Off
            64697231, // Trap Dustshoot
            31036355, // Creature Swap
            88240808, // Kycoo the Ghost Destroyer
        };

        // Our negation cards: keep them for removal and summons, not for any chain.
        public static readonly HashSet<int> Negation = new HashSet<int>
        {
            41420027, // Solemn Judgment
            77414722, // Magic Jammer
            3819470, // Seven Tools of the Bandit
            49010598, // Divine Wrath
            98069388, // Horn of Heaven
            19252988, // Trap Jammer
        };

        // Our cards that pay off whenever the opponent acts, so any chain link is a good moment.
        public static readonly HashSet<int> FreeValue = new HashSet<int>
        {
            83968380, // Jar of Greed
            37576645, // Reckless Greed
            53046408, // Emergency Provisions
            73915051, // Scapegoat
            97077563, // Call of the Haunted
        };

        // Battle tricks: kept for an attack that would deal damage or destroy one of our monsters.
        public static readonly HashSet<int> BattleProtection = new HashSet<int>
        {
            12607053, // Waboku
            36361633, // Threatening Roar
            14315573, // Negate Attack
        };

        // Removal that may also hit our own cards: activated only when the opponent
        // has a card it can take. Grouped by what the card targets.
        public static readonly HashSet<int> TargetsFaceDownMonster = new HashSet<int>
        {
            71044499, // Nobleman of Crossout
        };

        public static readonly HashSet<int> TargetsFaceUpMonster = new HashSet<int>
        {
            34853266, // Tsukuyomi
            19230407, // Offerings to the Doomed
        };

        public static readonly HashSet<int> TargetsMonster = new HashSet<int>
        {
            74131780, // Exiled Force
        };

        public static readonly HashSet<int> TargetsSpellTrap = new HashSet<int>
        {
            71413901, // Breaker the Magical Warrior
        };

        // Traps whose best moment is the opponent's Draw Phase.
        public static readonly HashSet<int> DrawWindow = new HashSet<int>
        {
            55773067, // Drop Off
            64697231, // Trap Dustshoot
            35316708, // Time Seal
        };

        // Opposing cards that need a face-up monster: flipping our target face-down
        // in response (Book of Moon) makes them lose their effect.
        public static readonly HashSet<int> NeedsFaceUpTarget = new HashSet<int>
        {
            45986603, // Snatch Steal
            83555666, // Ring of Destruction
            98045062, // Enemy Controller
            19230407, // Offerings to the Doomed
            34853266, // Tsukuyomi
        };

        // Equip Spells that strengthen the monster they go on, with the ATK they add
        // and the Types/Attributes they fit (0 for any monster).
        public static readonly Dictionary<int, StatBoost> FriendlyEquips = new Dictionary<int, StatBoost>
        {
            { 2370081, new StatBoost(400, 0, (int)CardAttribute.Water) }, // Steel Shell
            { 4614116, new StatBoost(300, (int)CardRace.Fiend, 0) }, // Dark Energy
            { 15052462, new StatBoost(300, (int)CardRace.Zombie, 0) }, // Violet Crystal
            { 39774685, new StatBoost(300, (int)CardRace.Plant, 0) }, // Vile Germs
            { 55321970, new StatBoost(400, 0, (int)CardAttribute.Wind) }, // Gust Fan
            { 61854111, new StatBoost(300, (int)CardRace.Warrior, 0) }, // Legendary Sword
            { 65169794, new StatBoost(500, 0, 0) }, // Black Pendant
            { 77007920, new StatBoost(300, (int)CardRace.Insect, 0) }, // Laser Cannon Armor
            { 77027445, new StatBoost(300, (int)CardRace.Aqua, 0) }, // Power of Kaishin
            { 83746708, new StatBoost(500, 0, 0) }, // Mage Power: 500 at least, for itself
            { 91595718, new StatBoost(300, (int)CardRace.SpellCaster, 0) }, // Book of Secret Arts
            { 99597615, new StatBoost(700, 0, 0) }, // Malevolent Nuzzler
        };

        // Field Spells and the ATK they add to the monsters they fit.
        public static readonly Dictionary<int, StatBoost> FieldBoosts = new Dictionary<int, StatBoost>
        {
            { 19384334, new StatBoost(500, 0, (int)CardAttribute.Fire) }, // Molten Destruction
            { 22702055, new StatBoost(200, (int)CardRace.Fish | (int)CardRace.SeaSerpent | (int)CardRace.Thunder | (int)CardRace.Aqua, 0) }, // Umi
            { 59197169, new StatBoost(200, (int)CardRace.Fiend | (int)CardRace.SpellCaster, 0) }, // Yami
            { 86318356, new StatBoost(200, (int)CardRace.Warrior | (int)CardRace.BeastWarrior, 0) }, // Sogen
            { 87430998, new StatBoost(200, (int)CardRace.Insect | (int)CardRace.Beast | (int)CardRace.Plant | (int)CardRace.BeastWarrior, 0) }, // Forest
        };

        // Equip Spells meant for an opposing monster or a monster in the Graveyard.
        public static readonly HashSet<int> EquipsForOthers = new HashSet<int>
        {
            45986603, // Snatch Steal
            50152549, // Paralyzing Potion
            70828912, // Premature Burial
        };

        // Opposing monsters that survive battle or punish the attacker.
        public static readonly HashSet<int> DoNotAttack = new HashSet<int>
        {
            23205979, // Spirit Reaper
            95178994, // Giant Germ
        };

        // Monsters that gain value when they leave the field: cheap costs for us, poor targets for removal.
        public static readonly HashSet<int> Floaters = new HashSet<int>
        {
            26202165, // Sangan
            78010363, // Witch of the Black Forest
            8131171, // Sinister Serpent
            83011277, // Mystic Tomato
            97017120, // Giant Rat
            77044671, // Pyramid Turtle
            95956346, // Shining Angel
            60806437, // UFO Turtle
            95178994, // Giant Germ
            22567609, // Nimble Momonga
            23205979, // Spirit Reaper
            31560081, // Magician of Faith
            33508719, // Morphing Jar
            34124316, // Cyber Jar
            18318842, // Abyss Soldier
        };
    }

    // ATK a card adds to the monsters of the given Types and Attributes (0 for any).
    public sealed class StatBoost
    {
        public readonly int Attack;
        public readonly int Races;
        public readonly int Attributes;

        public StatBoost(int attack, int races, int attributes)
        {
            Attack = attack;
            Races = races;
            Attributes = attributes;
        }

        public bool Fits(ClientCard monster)
        {
            if (Races != 0 && (monster.Race & Races) == 0)
                return false;
            return Attributes == 0 || (monster.Attribute & Attributes) != 0;
        }
    }
}
