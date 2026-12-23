using UnityEngine;

namespace NeonRush3D
{
    public class TestHooks : MonoBehaviour
    {
        public void TestStartEndless(string _) => GameManager3D.Instance?.StartEndless();
        public void TestStartLevel(string arg) { int.TryParse(arg, out int l); GameManager3D.Instance?.StartLevel(l > 0 ? l : 1); }
        public void TestStartRace(string _) => GameManager3D.Instance?.StartBotRace();
        public void TestOpenMenu(string _) => GameManager3D.Instance?.EnterMenu();
        public void TestOpenLevels(string _) => FindObjectOfType<SynthUI>()?.OpenLevelsModal();
        public void TestOpenShop(string _) => FindObjectOfType<SynthUI>()?.OpenShopModal();
        public void TestOpenOnline(string _) => FindObjectOfType<SynthUI>()?.OpenOnlineModal();
        public void TestOpenTutorial(string _) => FindObjectOfType<SynthUI>()?.OpenTutorialModal();
        public void TestOpenAbout(string _) => FindObjectOfType<SynthUI>()?.OpenAboutModal();
        public void TestToggleArabic(string _) => FindObjectOfType<SynthUI>()?.ToggleLanguage();
        public void TestSetWeather(string arg) { int.TryParse(arg, out int w); GameManager3D.Instance?.SetDebugWeather(w); }
        public void TestTriggerCrash(string _) => GameManager3D.Instance?.TriggerDebugCrash();
        public void TestRetry(string _) => GameManager3D.Instance?.RetryRun();
    }
}
