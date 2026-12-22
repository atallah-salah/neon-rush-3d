using UnityEngine;

namespace NeonRush3D
{
    public static class SaveData
    {
        private const string KeyBest = "NR3D_BestDist";
        private const string KeyCoins = "NR3D_Coins";
        private const string KeySkin = "NR3D_Skin";
        private const string KeySkinPrefix = "NR3D_SkinOwned_";
        private const string KeyLevelUnlocked = "NR3D_MaxLevel";
        private const string KeyLevelStarsPrefix = "NR3D_LvlStars_";
        private const string KeyLang = "NR3D_Arabic";
        private const string KeyMuted = "NR3D_Muted";

        public static int BestDistance
        {
            get => PlayerPrefs.GetInt(KeyBest, 0);
            set { PlayerPrefs.SetInt(KeyBest, value); PlayerPrefs.Save(); }
        }

        public static int TotalCoins
        {
            get => PlayerPrefs.GetInt(KeyCoins, 0);
            set { PlayerPrefs.SetInt(KeyCoins, Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int SelectedSkin
        {
            get => PlayerPrefs.GetInt(KeySkin, 0);
            set { PlayerPrefs.SetInt(KeySkin, value); PlayerPrefs.Save(); }
        }

        public static bool IsSkinOwned(int index)
        {
            if (index == 0) return true;
            return PlayerPrefs.GetInt(KeySkinPrefix + index, 0) == 1;
        }

        public static void UnlockSkin(int index)
        {
            PlayerPrefs.SetInt(KeySkinPrefix + index, 1);
            PlayerPrefs.Save();
        }

        public static int HighestUnlockedLevel
        {
            get => Mathf.Max(1, PlayerPrefs.GetInt(KeyLevelUnlocked, 1));
            set { PlayerPrefs.SetInt(KeyLevelUnlocked, Mathf.Max(HighestUnlockedLevel, value)); PlayerPrefs.Save(); }
        }

        public static int GetLevelStars(int levelNumber)
        {
            return PlayerPrefs.GetInt(KeyLevelStarsPrefix + levelNumber, 0);
        }

        public static void SetLevelStars(int levelNumber, int stars)
        {
            int cur = GetLevelStars(levelNumber);
            if (stars > cur)
            {
                PlayerPrefs.SetInt(KeyLevelStarsPrefix + levelNumber, stars);
                PlayerPrefs.Save();
            }
        }

        public static bool IsArabic
        {
            get => PlayerPrefs.GetInt(KeyLang, 0) == 1;
            set { PlayerPrefs.SetInt(KeyLang, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static bool Muted
        {
            get => PlayerPrefs.GetInt(KeyMuted, 0) == 1;
            set { PlayerPrefs.SetInt(KeyMuted, value ? 1 : 0); PlayerPrefs.Save(); }
        }
    }
}
