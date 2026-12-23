using UnityEngine;

namespace NeonRush3D
{
    public enum LevelGoalType
    {
        Distance = 0,
        Coins = 1,
        Survive = 2,
        TimeTrial = 3,
        BeatBot = 4
    }

    public enum BotDifficulty
    {
        Easy = 0,
        Normal = 1,
        Hard = 2
    }

    public struct LevelDef
    {
        public int number;
        public string nameEn;
        public string nameAr;
        public LevelGoalType goalType;
        public float target;        // meters (Distance/TimeTrial/BeatBot), coins (Coins), seconds (Survive)
        public float timeLimit;     // TimeTrial limit in seconds
        public BotDifficulty botDiff;
        public int rewardCoins;
        public float startSpeed;
        public float maxSpeed;
        public float roadHalfWidth;
        public float curveIntensity;
    }

    /// Exact 10-level progression ported from Neon Rush (all 5 goal types + rewards + stars by lives left).
    public static class LevelsData
    {
        public static readonly LevelDef[] Levels = new LevelDef[]
        {
            new LevelDef { number = 1,  nameEn = "FIRST LIGHT",       nameAr = "الضوء الأول",     goalType = LevelGoalType.Distance,  target = 150,  timeLimit = 0,  botDiff = BotDifficulty.Easy,   rewardCoins = 30,  startSpeed = 42f, maxSpeed = 54f, roadHalfWidth = 7.4f, curveIntensity = 0.55f },
            new LevelDef { number = 2,  nameEn = "COIN ROOKIE",       nameAr = "جامع العملات",    goalType = LevelGoalType.Coins,     target = 15,   timeLimit = 0,  botDiff = BotDifficulty.Easy,   rewardCoins = 40,  startSpeed = 45f, maxSpeed = 58f, roadHalfWidth = 7.2f, curveIntensity = 0.65f },
            new LevelDef { number = 3,  nameEn = "HOLD THE LINE",     nameAr = "ثبات المسار",     goalType = LevelGoalType.Survive,   target = 45,   timeLimit = 0,  botDiff = BotDifficulty.Easy,   rewardCoins = 50,  startSpeed = 48f, maxSpeed = 64f, roadHalfWidth = 7.0f, curveIntensity = 0.78f },
            new LevelDef { number = 4,  nameEn = "LONG HAUL",         nameAr = "المسافة الطويلة", goalType = LevelGoalType.Distance,  target = 400,  timeLimit = 0,  botDiff = BotDifficulty.Easy,   rewardCoins = 60,  startSpeed = 52f, maxSpeed = 70f, roadHalfWidth = 6.8f, curveIntensity = 0.88f },
            new LevelDef { number = 5,  nameEn = "EASY RIVAL",        nameAr = "منافس سهل",       goalType = LevelGoalType.BeatBot,   target = 500,  timeLimit = 0,  botDiff = BotDifficulty.Easy,   rewardCoins = 70,  startSpeed = 54f, maxSpeed = 72f, roadHalfWidth = 6.8f, curveIntensity = 0.90f },
            new LevelDef { number = 6,  nameEn = "GOLD RUSH",         nameAr = "حمى الذهب",       goalType = LevelGoalType.Coins,     target = 50,   timeLimit = 0,  botDiff = BotDifficulty.Normal, rewardCoins = 80,  startSpeed = 56f, maxSpeed = 76f, roadHalfWidth = 6.6f, curveIntensity = 0.96f },
            new LevelDef { number = 7,  nameEn = "AGAINST THE CLOCK", nameAr = "سباق الزمن",      goalType = LevelGoalType.TimeTrial, target = 420,  timeLimit = 60, botDiff = BotDifficulty.Normal, rewardCoins = 90,  startSpeed = 58f, maxSpeed = 80f, roadHalfWidth = 6.5f, curveIntensity = 1.04f },
            new LevelDef { number = 8,  nameEn = "IRON NERVE",        nameAr = "أعصاب فولاذية",   goalType = LevelGoalType.Survive,   target = 100,  timeLimit = 0,  botDiff = BotDifficulty.Normal, rewardCoins = 110, startSpeed = 62f, maxSpeed = 84f, roadHalfWidth = 6.2f, curveIntensity = 1.12f },
            new LevelDef { number = 9,  nameEn = "STREET RIVAL",      nameAr = "منافس الشارع",    goalType = LevelGoalType.BeatBot,   target = 900,  timeLimit = 0,  botDiff = BotDifficulty.Normal, rewardCoins = 130, startSpeed = 64f, maxSpeed = 88f, roadHalfWidth = 6.1f, curveIntensity = 1.18f },
            new LevelDef { number = 10, nameEn = "NEON MARATHON",     nameAr = "ماراثون النيون",  goalType = LevelGoalType.Distance,  target = 1200, timeLimit = 0,  botDiff = BotDifficulty.Hard,   rewardCoins = 150, startSpeed = 68f, maxSpeed = 96f, roadHalfWidth = 5.9f, curveIntensity = 1.28f },
        };

        public static LevelDef Get(int number) => Levels[Mathf.Clamp(number - 1, 0, Levels.Length - 1)];

        public static string GoalSummary(LevelDef def)
        {
            switch (def.goalType)
            {
                case LevelGoalType.Coins:
                    return Loc.IsArabic ? Loc.Format($"اجمع {(int)def.target} عملة") : $"COLLECT {(int)def.target} COINS";
                case LevelGoalType.Survive:
                    return Loc.IsArabic ? Loc.Format($"ابقَ {(int)def.target} ثانية") : $"SURVIVE {(int)def.target}s";
                case LevelGoalType.TimeTrial:
                    return Loc.IsArabic ? Loc.Format($"{(int)def.target}m خلال {(int)def.timeLimit}ث") : $"{(int)def.target}m IN {(int)def.timeLimit}s";
                case LevelGoalType.BeatBot:
                    return Loc.IsArabic ? Loc.Format($"اهزم المنافس {(int)def.target}m") : $"BEAT RIVAL {(int)def.target}m";
                default:
                    return Loc.IsArabic ? Loc.Format($"الوصول إلى {(int)def.target}m") : $"REACH {(int)def.target}m";
            }
        }
    }
}
