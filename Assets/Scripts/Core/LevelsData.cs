using UnityEngine;

namespace NeonRush3D
{
    public struct LevelDef
    {
        public int number;
        public string nameEn;
        public string nameAr;
        public int targetDistance;
        public float startSpeed;
        public float maxSpeed;
        public float roadHalfWidth;
        public float curveIntensity;
        public int coinsForTwoStars;
        public int coinsForThreeStars;
    }

    public static class LevelsData
    {
        public static readonly LevelDef[] Levels = new LevelDef[]
        {
            new LevelDef { number = 1,  nameEn = "NEON DAWN",      nameAr = "فجر النيون",       targetDistance = 450,  startSpeed = 42f, maxSpeed = 54f, roadHalfWidth = 7.4f, curveIntensity = 0.55f, coinsForTwoStars = 8,  coinsForThreeStars = 14 },
            new LevelDef { number = 2,  nameEn = "PALM BOULEVARD", nameAr = "شارع النخيل",      targetDistance = 600,  startSpeed = 46f, maxSpeed = 60f, roadHalfWidth = 7.2f, curveIntensity = 0.68f, coinsForTwoStars = 10, coinsForThreeStars = 18 },
            new LevelDef { number = 3,  nameEn = "CYAN HORIZON",   nameAr = "الأفق السماوي",    targetDistance = 750,  startSpeed = 50f, maxSpeed = 66f, roadHalfWidth = 7.0f, curveIntensity = 0.78f, coinsForTwoStars = 12, coinsForThreeStars = 22 },
            new LevelDef { number = 4,  nameEn = "OUTRUN BEND",    nameAr = "منعطف السرعة",     targetDistance = 900,  startSpeed = 53f, maxSpeed = 70f, roadHalfWidth = 6.8f, curveIntensity = 0.88f, coinsForTwoStars = 14, coinsForThreeStars = 25 },
            new LevelDef { number = 5,  nameEn = "WET ASPHALT",    nameAr = "الإسفلت المبلل",   targetDistance = 1050, startSpeed = 56f, maxSpeed = 74f, roadHalfWidth = 6.6f, curveIntensity = 0.96f, coinsForTwoStars = 16, coinsForThreeStars = 28 },
            new LevelDef { number = 6,  nameEn = "MAGENTA RIDGE",  nameAr = "قمة الماجنتا",     targetDistance = 1200, startSpeed = 59f, maxSpeed = 78f, roadHalfWidth = 6.4f, curveIntensity = 1.05f, coinsForTwoStars = 18, coinsForThreeStars = 32 },
            new LevelDef { number = 7,  nameEn = "MIDNIGHT DRIFT", nameAr = "انجراف منتصف الليل", targetDistance = 1350, startSpeed = 62f, maxSpeed = 82f, roadHalfWidth = 6.2f, curveIntensity = 1.12f, coinsForTwoStars = 20, coinsForThreeStars = 35 },
            new LevelDef { number = 8,  nameEn = "LASER SLALOM",   nameAr = "تعرج الليزر",      targetDistance = 1500, startSpeed = 65f, maxSpeed = 86f, roadHalfWidth = 6.0f, curveIntensity = 1.20f, coinsForTwoStars = 22, coinsForThreeStars = 38 },
            new LevelDef { number = 9,  nameEn = "SYNTH OVERDRIVE",nameAr = "أقصى سرعة",        targetDistance = 1700, startSpeed = 68f, maxSpeed = 90f, roadHalfWidth = 5.9f, curveIntensity = 1.26f, coinsForTwoStars = 25, coinsForThreeStars = 42 },
            new LevelDef { number = 10, nameEn = "HYPER HIGHWAY",  nameAr = "الطريق الفائق",    targetDistance = 1900, startSpeed = 71f, maxSpeed = 94f, roadHalfWidth = 5.7f, curveIntensity = 1.32f, coinsForTwoStars = 28, coinsForThreeStars = 46 },
            new LevelDef { number = 11, nameEn = "CYBER APEX",     nameAr = "ذروة السايبر",     targetDistance = 2150, startSpeed = 74f, maxSpeed = 98f, roadHalfWidth = 5.6f, curveIntensity = 1.38f, coinsForTwoStars = 30, coinsForThreeStars = 50 },
            new LevelDef { number = 12, nameEn = "SOLAR ECLIPSE",  nameAr = "كسوف الشمس",       targetDistance = 2400, startSpeed = 77f, maxSpeed = 104f,roadHalfWidth = 5.5f, curveIntensity = 1.45f, coinsForTwoStars = 34, coinsForThreeStars = 56 },
        };

        public static LevelDef Get(int number)
        {
            int idx = Mathf.Clamp(number - 1, 0, Levels.Length - 1);
            return Levels[idx];
        }
    }
}
