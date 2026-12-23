using UnityEngine;

namespace NeonRush3D
{
    public static class SaveData
    {
        private const string KeyBest = "NR3D_BestDist";
        private const string KeyCoins = "NR3D_Coins";
        private const string KeyGems = "NR3D_Gems";
        private const string KeySkin = "NR3D_Skin";
        private const string KeySkinPrefix = "NR3D_SkinOwned_";
        private const string KeyTrail = "NR3D_Trail";
        private const string KeyTrailPrefix = "NR3D_TrailOwned_";
        private const string KeyTheme = "NR3D_Theme";
        private const string KeyThemePrefix = "NR3D_ThemeOwned_";
        private const string KeyLevelUnlocked = "NR3D_MaxLevel";
        private const string KeyLevelStarsPrefix = "NR3D_LvlStars_";
        private const string KeyLevelRewardPrefix = "NR3D_LvlReward_";
        private const string KeyLang = "NR3D_Arabic";
        private const string KeyMuted = "NR3D_Muted";
        private const string KeyGhost = "NR3D_GhostRun";
        private const string KeyGhostDist = "NR3D_GhostDist";
        private const string KeyTutSeen = "NR3D_TutSeen";
        private const string KeyPlayerName = "NR3D_PlayerName";
        private const string KeyRaceWins = "NR3D_RaceWins";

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

        public static int TotalGems
        {
            get => PlayerPrefs.GetInt(KeyGems, 10); // starter gems so player can see gem economy
            set { PlayerPrefs.SetInt(KeyGems, Mathf.Max(0, value)); PlayerPrefs.Save(); }
        }

        public static int SelectedSkin
        {
            get => PlayerPrefs.GetInt(KeySkin, 0);
            set { PlayerPrefs.SetInt(KeySkin, value); PlayerPrefs.Save(); }
        }

        public static bool IsSkinOwned(int index) => index == 0 || PlayerPrefs.GetInt(KeySkinPrefix + index, 0) == 1;
        public static void UnlockSkin(int index) { PlayerPrefs.SetInt(KeySkinPrefix + index, 1); PlayerPrefs.Save(); }

        public static int SelectedTrail
        {
            get => PlayerPrefs.GetInt(KeyTrail, 0);
            set { PlayerPrefs.SetInt(KeyTrail, value); PlayerPrefs.Save(); }
        }

        public static bool IsTrailOwned(int index) => index == 0 || PlayerPrefs.GetInt(KeyTrailPrefix + index, 0) == 1;
        public static void UnlockTrail(int index) { PlayerPrefs.SetInt(KeyTrailPrefix + index, 1); PlayerPrefs.Save(); }

        public static int SelectedTheme
        {
            get => PlayerPrefs.GetInt(KeyTheme, 0);
            set { PlayerPrefs.SetInt(KeyTheme, value); PlayerPrefs.Save(); }
        }

        public static bool IsThemeOwned(int index) => index == 0 || PlayerPrefs.GetInt(KeyThemePrefix + index, 0) == 1;
        public static void UnlockTheme(int index) { PlayerPrefs.SetInt(KeyThemePrefix + index, 1); PlayerPrefs.Save(); }

        public static int HighestUnlockedLevel
        {
            get => Mathf.Max(1, PlayerPrefs.GetInt(KeyLevelUnlocked, 1));
            set { PlayerPrefs.SetInt(KeyLevelUnlocked, Mathf.Max(HighestUnlockedLevel, value)); PlayerPrefs.Save(); }
        }

        public static int GetLevelStars(int levelNumber) => PlayerPrefs.GetInt(KeyLevelStarsPrefix + levelNumber, 0);
        public static void SetLevelStars(int levelNumber, int stars)
        {
            if (stars > GetLevelStars(levelNumber))
            {
                PlayerPrefs.SetInt(KeyLevelStarsPrefix + levelNumber, stars);
                PlayerPrefs.Save();
            }
        }

        public static bool IsLevelRewardClaimed(int levelNumber) => PlayerPrefs.GetInt(KeyLevelRewardPrefix + levelNumber, 0) == 1;
        public static void ClaimLevelReward(int levelNumber) { PlayerPrefs.SetInt(KeyLevelRewardPrefix + levelNumber, 1); PlayerPrefs.Save(); }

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

        public static string GhostRunData
        {
            get => PlayerPrefs.GetString(KeyGhost, "");
            set { PlayerPrefs.SetString(KeyGhost, value ?? ""); PlayerPrefs.Save(); }
        }

        public static float GhostBestDistance
        {
            get => PlayerPrefs.GetFloat(KeyGhostDist, 0f);
            set { PlayerPrefs.SetFloat(KeyGhostDist, value); PlayerPrefs.Save(); }
        }

        public static bool TutorialSeen
        {
            get => PlayerPrefs.GetInt(KeyTutSeen, 0) == 1;
            set { PlayerPrefs.SetInt(KeyTutSeen, value ? 1 : 0); PlayerPrefs.Save(); }
        }

        public static string PlayerName
        {
            get => PlayerPrefs.GetString(KeyPlayerName, "DRIVER");
            set { PlayerPrefs.SetString(KeyPlayerName, string.IsNullOrWhiteSpace(value) ? "DRIVER" : value.Trim()); PlayerPrefs.Save(); }
        }

        public static int RaceWins
        {
            get => PlayerPrefs.GetInt(KeyRaceWins, 0);
            set { PlayerPrefs.SetInt(KeyRaceWins, value); PlayerPrefs.Save(); }
        }
    }
}
