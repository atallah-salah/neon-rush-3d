using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonRush3D
{
    /// Responsive synthwave UI: Main Menu over live 3D attract drive, top-left spaced HUD,
    /// compact Levels/Garage/Pause/GameOver/LevelComplete modals, edge warning, and EN/AR RTL.
    public class SynthUI : MonoBehaviour
    {
        private GameManager3D _gm;
        private Canvas _canvas;
        private Font _font;

        // Panels
        private GameObject _menuPanel;
        private GameObject _hudPanel;
        private GameObject _pauseModal;
        private GameObject _levelsModal;
        private GameObject _shopModal;
        private GameObject _gameOverModal;
        private GameObject _levelCompleteModal;

        // Menu dynamic texts
        private Text _titleTxt;
        private Text _subtitleTxt;
        private Text _menuStatsTxt;
        private Text _endlessBtnTxt;
        private Text _levelsBtnTxt;
        private Text _shopBtnTxt;
        private Text _langBtnTxt;
        private Text _soundBtnTxt;
        private Text _hintTxt;

        // HUD dynamic elements
        private Text _hudDistTxt;
        private Text _hudCoinsTxt;
        private Text _hudSpeedTxt;
        private GameObject _levelBarRoot;
        private Text _levelBarLabel;
        private Image _levelBarFill;
        private GameObject _pickupPill;
        private Text _pickupPillTxt;
        private Image _edgeWarnOverlay;
        private Text _bannerTxt;
        private float _bannerTimer;

        // Pause dynamic texts
        private Text _pauseTitleTxt;
        private Text _pauseResumeTxt;
        private Text _pauseRetryTxt;
        private Text _pauseMenuTxt;

        // GameOver dynamic texts
        private Text _goTitleTxt;
        private Text _goStatsTxt;
        private Text _goRecordTxt;
        private Text _goRetryTxt;
        private Text _goMenuTxt;

        // LevelComplete dynamic texts
        private Text _lcTitleTxt;
        private Text _lcStarsTxt;
        private Text _lcStatsTxt;
        private Text _lcNextTxt;
        private Text _lcRetryTxt;
        private Text _lcMenuTxt;
        private Button _lcNextBtn;

        // Levels & Shop dynamic containers
        private Text _levelsModalTitle;
        private Text _levelsCloseTxt;
        private Transform _levelsGridRoot;

        private Text _shopModalTitle;
        private Text _shopCoinsTxt;
        private Text _shopCloseTxt;
        private Transform _shopGridRoot;

        // Palette
        private static readonly Color ColGlass = new Color(0.03f, 0.07f, 0.22f, 0.84f);
        private static readonly Color ColGlassLight = new Color(0.06f, 0.13f, 0.34f, 0.88f);
        private static readonly Color ColCyan = new Color(0.14f, 0.92f, 1.00f, 1f);
        private static readonly Color ColMagenta = new Color(1.00f, 0.18f, 0.86f, 1f);
        private static readonly Color ColGold = new Color(1.00f, 0.82f, 0.20f, 1f);
        private static readonly Color ColGreen = new Color(0.24f, 0.95f, 0.56f, 1f);
        private static readonly Color ColDim = new Color(0.01f, 0.03f, 0.12f, 0.62f);

        public void Initialize(GameManager3D gm)
        {
            _gm = gm;
            _font = Loc.UIFont;

            if (FindObjectOfType<EventSystem>() == null)
            {
                var es = new GameObject("EventSystem");
                es.AddComponent<EventSystem>();
                es.AddComponent<StandaloneInputModule>();
            }

            var canvasGo = new GameObject("SynthCanvas");
            canvasGo.transform.SetParent(transform, false);
            _canvas = canvasGo.AddComponent<Canvas>();
            _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            _canvas.sortingOrder = 10;

            var scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1280f, 720f);
            scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();

            BuildEdgeWarnAndBanner(canvasGo.transform);
            BuildMenu(canvasGo.transform);
            BuildHUD(canvasGo.transform);
            BuildPauseModal(canvasGo.transform);
            BuildLevelsModal(canvasGo.transform);
            BuildShopModal(canvasGo.transform);
            BuildGameOverModal(canvasGo.transform);
            BuildLevelCompleteModal(canvasGo.transform);

            RefreshAllLocalization();
        }

        private void Update()
        {
            if (_bannerTimer > 0f)
            {
                _bannerTimer -= Time.unscaledDeltaTime;
                if (_bannerTimer <= 0f && _bannerTxt != null)
                    _bannerTxt.gameObject.SetActive(false);
            }
        }

        public void ShowMenu()
        {
            HideAllPanels();
            _menuPanel.SetActive(true);
            RefreshMenuStats();
            RefreshAllLocalization();
        }

        public void ShowHUD()
        {
            HideAllPanels();
            _hudPanel.SetActive(true);
            _levelBarRoot.SetActive(_gm.Mode == GameMode.Level);
        }

        public void ShowPause()
        {
            _pauseModal.SetActive(true);
        }

        public void OpenLevelsModal()
        {
            SynthAudio.Ensure().PlayClick();
            _levelsModal.SetActive(true);
            RebuildLevelsGrid();
        }

        public void OpenShopModal()
        {
            SynthAudio.Ensure().PlayClick();
            _shopModal.SetActive(true);
            RebuildShopGrid();
        }

        public void ShowGameOver(int distance, int best, int coinsEarned, bool newRecord)
        {
            _hudPanel.SetActive(false);
            _gameOverModal.SetActive(true);
            _goTitleTxt.text = Loc.Get("game_over");
            _goRecordTxt.gameObject.SetActive(newRecord);
            _goRecordTxt.text = Loc.Get("new_record");

            string stats = Loc.IsArabic
                ? Loc.Format($"المسافة: {distance}m   •   الأفضل: {best}m\nالعملات المكتسبة: +{coinsEarned}")
                : $"{Loc.Get("score")}: {distance}m   •   {Loc.Get("best")}: {best}m\n{Loc.Get("earned")}: +{coinsEarned}";
            _goStatsTxt.text = stats;
        }

        public void ShowLevelComplete(int levelNum, int stars, int coinsEarned)
        {
            _hudPanel.SetActive(false);
            _levelCompleteModal.SetActive(true);
            _lcTitleTxt.text = Loc.Get("level_complete");
            string starStr = new string('*', stars) + new string('-', Mathf.Max(0, 3 - stars));
            _lcStarsTxt.text = starStr;

            string stats = Loc.IsArabic
                ? Loc.Format($"المرحلة {levelNum}   •   العملات: +{coinsEarned}")
                : $"{Loc.Get("level")} {levelNum}   •   +{coinsEarned} {Loc.Get("coins")}";
            _lcStatsTxt.text = stats;
            _lcNextBtn.gameObject.SetActive(levelNum < LevelsData.Levels.Length);
        }

        public void ShowBanner(string text, Color color)
        {
            if (_bannerTxt == null) return;
            _bannerTxt.text = text;
            _bannerTxt.color = color;
            _bannerTxt.gameObject.SetActive(true);
            _bannerTimer = 1.65f;
        }

        public void UpdateHUD(float distance, int coins, float speed, float edgeWarn, float targetDist,
            bool hasShield, float magnetTimer, float slowTimer)
        {
            int distInt = Mathf.FloorToInt(distance);
            int kmh = Mathf.RoundToInt(speed * 3.2f);
            _hudDistTxt.text = $"{distInt} m";
            _hudCoinsTxt.text = $"$ {coins}";
            _hudSpeedTxt.text = $"{kmh} {Loc.Get("speed")}";

            if (_levelBarRoot.activeSelf && targetDist > 0f)
            {
                float p = Mathf.Clamp01(distance / targetDist);
                _levelBarFill.fillAmount = p;
                _levelBarLabel.text = $"{Loc.Get("level")} {_gm.CurrentLevelNumber}  •  {distInt}/{Mathf.RoundToInt(targetDist)}m";
            }

            // Active pickup indicator
            if (magnetTimer > 0f)
            {
                _pickupPill.SetActive(true);
                _pickupPillTxt.text = $"{Loc.Get("magnet")}  {magnetTimer:0.0}s";
                _pickupPillTxt.color = ColMagenta;
            }
            else if (slowTimer > 0f)
            {
                _pickupPill.SetActive(true);
                _pickupPillTxt.text = $"{Loc.Get("slowmo")}  {slowTimer:0.0}s";
                _pickupPillTxt.color = ColGreen;
            }
            else if (hasShield)
            {
                _pickupPill.SetActive(true);
                _pickupPillTxt.text = Loc.Get("shield");
                _pickupPillTxt.color = ColCyan;
            }
            else
            {
                _pickupPill.SetActive(false);
            }

            // Edge warning pulse
            float alpha = edgeWarn > 0.05f ? edgeWarn * (0.22f + 0.14f * Mathf.Sin(Time.time * 18f)) : 0f;
            _edgeWarnOverlay.color = new Color(1.0f, 0.16f, 0.12f, alpha);
        }

        public void ToggleLanguage()
        {
            SynthAudio.Ensure().PlayClick();
            SaveData.IsArabic = !SaveData.IsArabic;
            RefreshAllLocalization();
            if (_levelsModal.activeSelf) RebuildLevelsGrid();
            if (_shopModal.activeSelf) RebuildShopGrid();
        }

        private void ToggleSound()
        {
            SaveData.Muted = !SaveData.Muted;
            if (!SaveData.Muted) SynthAudio.Ensure().PlayClick();
            RefreshAllLocalization();
        }

        private void HideAllPanels()
        {
            _menuPanel.SetActive(false);
            _hudPanel.SetActive(false);
            _pauseModal.SetActive(false);
            _levelsModal.SetActive(false);
            _shopModal.SetActive(false);
            _gameOverModal.SetActive(false);
            _levelCompleteModal.SetActive(false);
            _edgeWarnOverlay.color = new Color(1f, 0f, 0f, 0f);
        }

        private void RefreshMenuStats()
        {
            _menuStatsTxt.text = Loc.IsArabic
                ? Loc.Format($"الأفضل: {SaveData.BestDistance}m   •   العملات: {SaveData.TotalCoins}")
                : $"{Loc.Get("best")}: {SaveData.BestDistance}m   •   {Loc.Get("coins")}: {SaveData.TotalCoins}";
        }

        private void RefreshAllLocalization()
        {
            _titleTxt.text = Loc.Get("title");
            _subtitleTxt.text = Loc.Get("subtitle");
            _endlessBtnTxt.text = Loc.Get("endless");
            _levelsBtnTxt.text = Loc.Get("levels");
            _shopBtnTxt.text = Loc.Get("shop");
            _langBtnTxt.text = Loc.Get("lang_btn");
            _soundBtnTxt.text = SaveData.Muted ? Loc.Get("sound_off") : Loc.Get("sound_on");
            _hintTxt.text = Loc.Get("controls_hint");
            RefreshMenuStats();

            _pauseTitleTxt.text = Loc.Get("paused");
            _pauseResumeTxt.text = Loc.Get("resume");
            _pauseRetryTxt.text = Loc.Get("retry");
            _pauseMenuTxt.text = Loc.Get("menu");

            _goRetryTxt.text = Loc.Get("retry");
            _goMenuTxt.text = Loc.Get("menu");

            _lcNextTxt.text = Loc.Get("next_level");
            _lcRetryTxt.text = Loc.Get("retry");
            _lcMenuTxt.text = Loc.Get("menu");

            _levelsModalTitle.text = Loc.Get("levels");
            _levelsCloseTxt.text = Loc.Get("close");

            _shopModalTitle.text = Loc.Get("shop");
            _shopCloseTxt.text = Loc.Get("close");
        }

        private void BuildEdgeWarnAndBanner(Transform root)
        {
            var warnGo = new GameObject("EdgeWarnOverlay");
            warnGo.transform.SetParent(root, false);
            var rt = warnGo.AddComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
            _edgeWarnOverlay = warnGo.AddComponent<Image>();
            _edgeWarnOverlay.color = new Color(1f, 0.15f, 0.1f, 0f);
            _edgeWarnOverlay.raycastTarget = false;

            _bannerTxt = MakeText(root, "BannerText", "", 30, ColCyan, TextAnchor.MiddleCenter);
            var brt = _bannerTxt.rectTransform;
            brt.anchorMin = new Vector2(0.5f, 0.78f);
            brt.anchorMax = new Vector2(0.5f, 0.78f);
            brt.sizeDelta = new Vector2(540f, 54f);
            _bannerTxt.gameObject.SetActive(false);
        }

        private void BuildMenu(Transform root)
        {
            _menuPanel = new GameObject("MenuPanel");
            _menuPanel.transform.SetParent(root, false);
            Stretch(_menuPanel.AddComponent<RectTransform>());

            // Top Title Block (floats high so the 3D highway, DeLorean & sun shine below!)
            var topBox = MakePanel(_menuPanel.transform, "TitleBlock", new Color(0.02f, 0.05f, 0.18f, 0.56f), ColCyan, 1.5f);
            var trt = topBox.GetComponent<RectTransform>();
            trt.anchorMin = new Vector2(0.5f, 1f);
            trt.anchorMax = new Vector2(0.5f, 1f);
            trt.pivot = new Vector2(0.5f, 1f);
            trt.anchoredPosition = new Vector2(0f, -28f);
            trt.sizeDelta = new Vector2(490f, 126f);

            _titleTxt = MakeText(topBox.transform, "Title", "NEON RUSH 3D", 44, ColCyan, TextAnchor.MiddleCenter);
            _titleTxt.fontStyle = FontStyle.Bold;
            SetRect(_titleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(460f, 54f));

            _subtitleTxt = MakeText(topBox.transform, "Subtitle", "SYNTHWAVE HIGHWAY", 16, ColMagenta, TextAnchor.MiddleCenter);
            SetRect(_subtitleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -72f), new Vector2(440f, 26f));

            _menuStatsTxt = MakeText(topBox.transform, "MenuStats", "BEST: 0m • COINS: 0", 18, ColGold, TextAnchor.MiddleCenter);
            SetRect(_menuStatsTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -104f), new Vector2(440f, 28f));

            // Bottom Action Bar (leaves center viewport open to admire the car & wet highway!)
            var bottomDock = new GameObject("BottomDock");
            bottomDock.transform.SetParent(_menuPanel.transform, false);
            var brt = bottomDock.AddComponent<RectTransform>();
            brt.anchorMin = new Vector2(0.5f, 0f);
            brt.anchorMax = new Vector2(0.5f, 0f);
            brt.pivot = new Vector2(0.5f, 0f);
            brt.anchoredPosition = new Vector2(0f, 10f);
            brt.sizeDelta = new Vector2(600f, 114f);

            // Primary 3 buttons row
            var endlessBtn = MakeNeonButton(bottomDock.transform, "EndlessBtn", "ENDLESS", ColCyan, new Color(0.03f, 0.20f, 0.36f, 0.92f), out _endlessBtnTxt, () => _gm.StartEndless());
            SetRect(endlessBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-190f, -24f), new Vector2(175f, 44f));

            var levelsBtn = MakeNeonButton(bottomDock.transform, "LevelsBtn", "LEVELS", ColMagenta, new Color(0.24f, 0.05f, 0.28f, 0.92f), out _levelsBtnTxt, OpenLevelsModal);
            SetRect(levelsBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(175f, 44f));

            var shopBtn = MakeNeonButton(bottomDock.transform, "ShopBtn", "GARAGE", ColGold, new Color(0.24f, 0.16f, 0.04f, 0.92f), out _shopBtnTxt, OpenShopModal);
            SetRect(shopBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(190f, -24f), new Vector2(175f, 44f));

            // Utility toggles row (Language + Sound)
            var langBtn = MakeNeonButton(bottomDock.transform, "LangBtn", "عربي", ColCyan, ColGlass, out _langBtnTxt, ToggleLanguage);
            SetRect(langBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-80f, -72f), new Vector2(138f, 32f));
            _langBtnTxt.fontSize = 16;

            var soundBtn = MakeNeonButton(bottomDock.transform, "SoundBtn", "SFX ON", ColMagenta, ColGlass, out _soundBtnTxt, ToggleSound);
            SetRect(soundBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(80f, -72f), new Vector2(138f, 32f));
            _soundBtnTxt.fontSize = 16;

            _hintTxt = MakeText(bottomDock.transform, "Hint", "", 14, new Color(0.76f, 0.90f, 1f, 0.85f), TextAnchor.MiddleCenter);
            SetRect(_hintTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(580f, 24f));
        }

        private void BuildHUD(Transform root)
        {
            _hudPanel = new GameObject("HUDPanel");
            _hudPanel.transform.SetParent(root, false);
            Stretch(_hudPanel.AddComponent<RectTransform>());

            // Top-left HUD spaced cleanly (24px from top & left edges!)
            var hudCard = MakePanel(_hudPanel.transform, "TopLeftHUD", ColGlass, ColCyan, 1.5f);
            var hrt = hudCard.GetComponent<RectTransform>();
            hrt.anchorMin = new Vector2(0f, 1f);
            hrt.anchorMax = new Vector2(0f, 1f);
            hrt.pivot = new Vector2(0f, 1f);
            hrt.anchoredPosition = new Vector2(24f, -24f);
            hrt.sizeDelta = new Vector2(252f, 92f);

            _hudDistTxt = MakeText(hudCard.transform, "Dist", "0 m", 28, Color.white, TextAnchor.MiddleLeft);
            _hudDistTxt.fontStyle = FontStyle.Bold;
            SetRect(_hudDistTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -26f), new Vector2(140f, 34f), new Vector2(0f, 0.5f));

            _hudCoinsTxt = MakeText(hudCard.transform, "Coins", "$ 0", 20, ColGold, TextAnchor.MiddleRight);
            _hudCoinsTxt.fontStyle = FontStyle.Bold;
            SetRect(_hudCoinsTxt.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -26f), new Vector2(96f, 30f), new Vector2(1f, 0.5f));

            _hudSpeedTxt = MakeText(hudCard.transform, "Speed", "140 KM/H", 16, ColMagenta, TextAnchor.MiddleLeft);
            SetRect(_hudSpeedTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -64f), new Vector2(210f, 24f), new Vector2(0f, 0.5f));

            // Level progress bar below top-left card (shown in Level mode)
            _levelBarRoot = MakePanel(_hudPanel.transform, "LevelProgress", ColGlass, ColMagenta, 1.2f);
            var lrt = _levelBarRoot.GetComponent<RectTransform>();
            lrt.anchorMin = new Vector2(0f, 1f);
            lrt.anchorMax = new Vector2(0f, 1f);
            lrt.pivot = new Vector2(0f, 1f);
            lrt.anchoredPosition = new Vector2(24f, -124f);
            lrt.sizeDelta = new Vector2(252f, 44f);

            _levelBarLabel = MakeText(_levelBarRoot.transform, "LvlLabel", "LEVEL 1", 14, Color.white, TextAnchor.MiddleLeft);
            SetRect(_levelBarLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -14f), new Vector2(228f, 20f), new Vector2(0f, 0.5f));

            var barBg = new GameObject("BarBg");
            barBg.transform.SetParent(_levelBarRoot.transform, false);
            var bgImg = barBg.AddComponent<Image>();
            bgImg.color = new Color(0.1f, 0.16f, 0.35f, 0.9f);
            SetRect(bgImg.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 10f), new Vector2(-24f, 8f), new Vector2(0.5f, 0.5f));

            var barFillGo = new GameObject("BarFill");
            barFillGo.transform.SetParent(barBg.transform, false);
            _levelBarFill = barFillGo.AddComponent<Image>();
            _levelBarFill.color = ColCyan;
            _levelBarFill.type = Image.Type.Filled;
            _levelBarFill.fillMethod = Image.FillMethod.Horizontal;
            Stretch(_levelBarFill.rectTransform);

            // Active pickup pill (top-center)
            _pickupPill = MakePanel(_hudPanel.transform, "PickupPill", ColGlass, ColCyan, 1.4f);
            var prt = _pickupPill.GetComponent<RectTransform>();
            prt.anchorMin = new Vector2(0.5f, 1f);
            prt.anchorMax = new Vector2(0.5f, 1f);
            prt.pivot = new Vector2(0.5f, 1f);
            prt.anchoredPosition = new Vector2(0f, -24f);
            prt.sizeDelta = new Vector2(210f, 38f);
            _pickupPillTxt = MakeText(_pickupPill.transform, "PickupTxt", "SHIELD", 17, ColCyan, TextAnchor.MiddleCenter);
            _pickupPillTxt.fontStyle = FontStyle.Bold;
            Stretch(_pickupPillTxt.rectTransform);
            _pickupPill.SetActive(false);

            // Top-right Pause button (24px margin)
            var pauseBtn = MakeNeonButton(_hudPanel.transform, "PauseBtn", "II", ColCyan, ColGlass, out var pauseTxt, () => _gm.PauseGame());
            pauseTxt.fontSize = 20;
            var pbrt = pauseBtn.GetComponent<RectTransform>();
            pbrt.anchorMin = new Vector2(1f, 1f);
            pbrt.anchorMax = new Vector2(1f, 1f);
            pbrt.pivot = new Vector2(1f, 1f);
            pbrt.anchoredPosition = new Vector2(-24f, -24f);
            pbrt.sizeDelta = new Vector2(52f, 52f);
        }

        private void BuildPauseModal(Transform root)
        {
            _pauseModal = MakeModalBackdrop(root, "PauseModal");
            var card = MakePanel(_pauseModal.transform, "Card", ColGlass, ColCyan, 2f);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 270f));

            _pauseTitleTxt = MakeText(card.transform, "Title", "PAUSED", 30, ColCyan, TextAnchor.MiddleCenter);
            _pauseTitleTxt.fontStyle = FontStyle.Bold;
            SetRect(_pauseTitleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(320f, 40f));

            var resumeBtn = MakeNeonButton(card.transform, "Resume", "RESUME", ColCyan, ColGlassLight, out _pauseResumeTxt, () => _gm.ResumeGame());
            SetRect(resumeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -102f), new Vector2(240f, 46f));

            var retryBtn = MakeNeonButton(card.transform, "Retry", "RETRY", ColMagenta, ColGlassLight, out _pauseRetryTxt, () => _gm.RetryRun());
            SetRect(retryBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -160f), new Vector2(240f, 46f));

            var menuBtn = MakeNeonButton(card.transform, "Menu", "MENU", ColGold, ColGlassLight, out _pauseMenuTxt, () => _gm.EnterMenu());
            SetRect(menuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -218f), new Vector2(240f, 46f));
        }

        private void BuildLevelsModal(Transform root)
        {
            _levelsModal = MakeModalBackdrop(root, "LevelsModal");
            var card = MakePanel(_levelsModal.transform, "Card", ColGlass, ColMagenta, 2f);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 390f));

            _levelsModalTitle = MakeText(card.transform, "Title", "LEVELS", 28, ColMagenta, TextAnchor.MiddleCenter);
            _levelsModalTitle.fontStyle = FontStyle.Bold;
            SetRect(_levelsModalTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(400f, 38f));

            var gridGo = new GameObject("LevelsGrid");
            gridGo.transform.SetParent(card.transform, false);
            var grt = gridGo.AddComponent<RectTransform>();
            SetRect(grt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(510f, 250f));
            var glg = gridGo.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(118f, 74f);
            glg.spacing = new Vector2(12f, 12f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 4;
            glg.childAlignment = TextAnchor.MiddleCenter;
            _levelsGridRoot = gridGo.transform;

            var closeBtn = MakeNeonButton(card.transform, "Close", "CLOSE", ColCyan, ColGlassLight, out _levelsCloseTxt, () =>
            {
                SynthAudio.Ensure().PlayClick();
                _levelsModal.SetActive(false);
            });
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(160f, 40f));
        }

        private void RebuildLevelsGrid()
        {
            for (int i = _levelsGridRoot.childCount - 1; i >= 0; i--)
                Destroy(_levelsGridRoot.GetChild(i).gameObject);

            int maxUnlocked = SaveData.HighestUnlockedLevel;
            for (int i = 0; i < LevelsData.Levels.Length; i++)
            {
                var def = LevelsData.Levels[i];
                bool unlocked = def.number <= maxUnlocked;
                int stars = SaveData.GetLevelStars(def.number);
                Color border = unlocked ? ColCyan : new Color(0.35f, 0.40f, 0.55f, 0.6f);
                Color bg = unlocked ? ColGlassLight : new Color(0.05f, 0.06f, 0.14f, 0.7f);

                string starStr = unlocked ? (stars > 0 ? (stars + "/3") : "GO") : Loc.Get("locked");
                string label = $"{def.number}\n{starStr}";

                int lvlNum = def.number;
                var btn = MakeNeonButton(_levelsGridRoot, "Lvl_" + def.number, label, border, bg, out var txt, () =>
                {
                    if (!unlocked) return;
                    _levelsModal.SetActive(false);
                    _gm.StartLevel(lvlNum);
                });
                btn.interactable = unlocked;
                txt.fontSize = 16;
                txt.color = unlocked ? (stars > 0 ? ColGold : Color.white) : new Color(0.55f, 0.6f, 0.7f, 0.7f);
            }
        }

        private void BuildShopModal(Transform root)
        {
            _shopModal = MakeModalBackdrop(root, "ShopModal");
            var card = MakePanel(_shopModal.transform, "Card", ColGlass, ColGold, 2f);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(580f, 396f));

            _shopModalTitle = MakeText(card.transform, "Title", "GARAGE", 28, ColGold, TextAnchor.MiddleLeft);
            _shopModalTitle.fontStyle = FontStyle.Bold;
            SetRect(_shopModalTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -32f), new Vector2(240f, 38f), new Vector2(0f, 0.5f));

            _shopCoinsTxt = MakeText(card.transform, "ShopCoins", "$ 0", 22, ColGold, TextAnchor.MiddleRight);
            _shopCoinsTxt.fontStyle = FontStyle.Bold;
            SetRect(_shopCoinsTxt.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -32f), new Vector2(200f, 38f), new Vector2(1f, 0.5f));

            var gridGo = new GameObject("ShopGrid");
            gridGo.transform.SetParent(card.transform, false);
            var grt = gridGo.AddComponent<RectTransform>();
            SetRect(grt, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(536f, 252f));
            var glg = gridGo.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(168f, 118f);
            glg.spacing = new Vector2(14f, 14f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 3;
            glg.childAlignment = TextAnchor.MiddleCenter;
            _shopGridRoot = gridGo.transform;

            var closeBtn = MakeNeonButton(card.transform, "Close", "CLOSE", ColCyan, ColGlassLight, out _shopCloseTxt, () =>
            {
                SynthAudio.Ensure().PlayClick();
                _shopModal.SetActive(false);
                RefreshMenuStats();
            });
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 32f), new Vector2(160f, 40f));
        }

        private void RebuildShopGrid()
        {
            _shopCoinsTxt.text = $"$ {SaveData.TotalCoins}";
            for (int i = _shopGridRoot.childCount - 1; i >= 0; i--)
                Destroy(_shopGridRoot.GetChild(i).gameObject);

            int selected = SaveData.SelectedSkin;
            for (int i = 0; i < ShopData.Skins.Length; i++)
            {
                var skin = ShopData.Skins[i];
                bool owned = SaveData.IsSkinOwned(i);
                bool isSel = (i == selected);
                int idx = i;

                var tile = MakePanel(_shopGridRoot, "Skin_" + i, ColGlassLight, isSel ? ColCyan : skin.swatchColor, isSel ? 2.2f : 1.3f);

                // Swatch bar
                var sw = new GameObject("Swatch");
                sw.transform.SetParent(tile.transform, false);
                var swImg = sw.AddComponent<Image>();
                swImg.color = skin.swatchColor;
                SetRect(swImg.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -14f), new Vector2(142f, 12f));

                var nameTxt = MakeText(tile.transform, "Name", Loc.Raw(skin.nameEn, skin.nameAr), 15, Color.white, TextAnchor.MiddleCenter);
                nameTxt.fontStyle = FontStyle.Bold;
                SetRect(nameTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -46f), new Vector2(154f, 32f));

                string actionLabel = isSel
                    ? Loc.Get("equipped")
                    : (owned ? Loc.Get("equip") : $"$ {skin.price}");

                Color btnCol = isSel ? ColGreen : (owned ? ColCyan : ColGold);
                var actBtn = MakeNeonButton(tile.transform, "Action", actionLabel, btnCol, ColGlass, out var actTxt, () =>
                {
                    if (owned)
                    {
                        SynthAudio.Ensure().PlayClick();
                        SaveData.SelectedSkin = idx;
                        _gm.RefreshCarSkin();
                        RebuildShopGrid();
                    }
                    else if (SaveData.TotalCoins >= skin.price)
                    {
                        SynthAudio.Ensure().PlayWin();
                        SaveData.TotalCoins -= skin.price;
                        SaveData.UnlockSkin(idx);
                        SaveData.SelectedSkin = idx;
                        _gm.RefreshCarSkin();
                        RebuildShopGrid();
                    }
                    else
                    {
                        SynthAudio.Ensure().PlayEdgeWarn();
                    }
                });
                actTxt.fontSize = 14;
                SetRect(actBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 24f), new Vector2(132f, 32f));
            }
        }

        private void BuildGameOverModal(Transform root)
        {
            _gameOverModal = MakeModalBackdrop(root, "GameOverModal");
            var card = MakePanel(_gameOverModal.transform, "Card", ColGlass, ColMagenta, 2f);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(430f, 286f));

            _goTitleTxt = MakeText(card.transform, "Title", "WIPEOUT!", 32, ColMagenta, TextAnchor.MiddleCenter);
            _goTitleTxt.fontStyle = FontStyle.Bold;
            SetRect(_goTitleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -40f), new Vector2(390f, 44f));

            _goRecordTxt = MakeText(card.transform, "Record", "NEW RECORD!", 18, ColGold, TextAnchor.MiddleCenter);
            _goRecordTxt.fontStyle = FontStyle.Bold;
            SetRect(_goRecordTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -78f), new Vector2(360f, 28f));

            _goStatsTxt = MakeText(card.transform, "Stats", "", 19, Color.white, TextAnchor.MiddleCenter);
            SetRect(_goStatsTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(390f, 70f));

            var retryBtn = MakeNeonButton(card.transform, "Retry", "RETRY", ColCyan, ColGlassLight, out _goRetryTxt, () => _gm.RetryRun());
            SetRect(retryBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-95f, 42f), new Vector2(170f, 48f));

            var menuBtn = MakeNeonButton(card.transform, "Menu", "MENU", ColGold, ColGlassLight, out _goMenuTxt, () => _gm.EnterMenu());
            SetRect(menuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(95f, 42f), new Vector2(170f, 48f));
        }

        private void BuildLevelCompleteModal(Transform root)
        {
            _levelCompleteModal = MakeModalBackdrop(root, "LevelCompleteModal");
            var card = MakePanel(_levelCompleteModal.transform, "Card", ColGlass, ColCyan, 2f);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(450f, 300f));

            _lcTitleTxt = MakeText(card.transform, "Title", "LEVEL COMPLETE!", 30, ColCyan, TextAnchor.MiddleCenter);
            _lcTitleTxt.fontStyle = FontStyle.Bold;
            SetRect(_lcTitleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(420f, 42f));

            _lcStarsTxt = MakeText(card.transform, "Stars", "★★★", 38, ColGold, TextAnchor.MiddleCenter);
            SetRect(_lcStarsTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -90f), new Vector2(360f, 48f));

            _lcStatsTxt = MakeText(card.transform, "Stats", "", 20, Color.white, TextAnchor.MiddleCenter);
            SetRect(_lcStatsTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -150f), new Vector2(400f, 36f));

            _lcNextBtn = MakeNeonButton(card.transform, "Next", "NEXT LEVEL", ColGreen, ColGlassLight, out _lcNextTxt, () => _gm.NextLevel());
            SetRect(_lcNextBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(260f, 46f));

            var retryBtn = MakeNeonButton(card.transform, "Retry", "RETRY", ColCyan, ColGlassLight, out _lcRetryTxt, () => _gm.RetryRun());
            SetRect(retryBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-95f, 36f), new Vector2(165f, 42f));

            var menuBtn = MakeNeonButton(card.transform, "Menu", "MENU", ColGold, ColGlassLight, out _lcMenuTxt, () => _gm.EnterMenu());
            SetRect(menuBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(95f, 36f), new Vector2(165f, 42f));
        }

        // --- UI Factory Helpers ---

        private GameObject MakeModalBackdrop(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Stretch(go.AddComponent<RectTransform>());
            var img = go.AddComponent<Image>();
            img.color = ColDim;
            go.SetActive(false);
            return go;
        }

        private GameObject MakePanel(Transform parent, string name, Color bg, Color border, float borderPx)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var img = go.AddComponent<Image>();
            img.color = bg;
            var outline = go.AddComponent<Outline>();
            outline.effectColor = border;
            outline.effectDistance = new Vector2(borderPx, -borderPx);
            return go;
        }

        private Button MakeNeonButton(Transform parent, string name, string label, Color borderColor, Color bgColor,
            out Text labelText, UnityEngine.Events.UnityAction onClick)
        {
            var go = MakePanel(parent, name, bgColor, borderColor, 1.6f);
            var btn = go.AddComponent<Button>();
            var colors = btn.colors;
            colors.normalColor = Color.white;
            colors.highlightedColor = new Color(1.15f, 1.15f, 1.25f, 1f);
            colors.pressedColor = new Color(0.82f, 0.88f, 1f, 1f);
            btn.colors = colors;
            btn.onClick.AddListener(onClick);

            labelText = MakeText(go.transform, "Label", label, 19, Color.white, TextAnchor.MiddleCenter);
            labelText.fontStyle = FontStyle.Bold;
            Stretch(labelText.rectTransform);
            return btn;
        }

        private Text MakeText(Transform parent, string name, string content, int size, Color color, TextAnchor anchor)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            var txt = go.AddComponent<Text>();
            txt.font = _font;
            txt.text = content;
            txt.fontSize = size;
            txt.color = color;
            txt.alignment = anchor;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;
            txt.raycastTarget = false;
            var shadow = go.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.72f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);
            return txt;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = anchorMin;
            rt.anchorMax = anchorMax;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = size;
        }
    }
}
