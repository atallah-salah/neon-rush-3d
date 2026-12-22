using UnityEngine;

namespace NeonRush3D
{
    /// Minimal WebGL SendMessage hooks for automated Playwright visual verification.
    public class TestHooks : MonoBehaviour
    {
        public void TestStartEndless(string _) => GameManager3D.Instance?.StartEndless();
        public void TestStartLevel(string arg)
        {
            int lvl = 1;
            int.TryParse(arg, out lvl);
            GameManager3D.Instance?.StartLevel(lvl);
        }
        public void TestOpenMenu(string _) => GameManager3D.Instance?.EnterMenu();
        public void TestOpenLevels(string _) => FindObjectOfType<SynthUI>()?.OpenLevelsModal();
        public void TestOpenShop(string _) => FindObjectOfType<SynthUI>()?.OpenShopModal();
        public void TestToggleArabic(string _) => FindObjectOfType<SynthUI>()?.ToggleLanguage();
        public void TestTriggerCrash(string _) => GameManager3D.Instance?.TriggerDebugCrash();
        public void TestRetry(string _) => GameManager3D.Instance?.RetryRun();
    }
}
