using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace NeonRush3D
{
    /// Clean, compact synthwave UI exposing all Neon Rush 3D modes, 3-tab Garage, 10 Levels,
    /// Online Lobby, Race Position HUD & Results, Lives/Combo, Tutorial, About, and EN/AR RTL.
    public class SynthUI : MonoBehaviour
    {
        private GameManager3D _gm;
        private Canvas _canvas;
        private Font _font;

        // Panels & Modals
        private GameObject _menuPanel, _hudPanel, _pauseModal, _levelsModal, _shopModal;
        private GameObject _onlineModal, _tutorialModal, _aboutModal, _gameOverModal, _levelCompleteModal, _raceCompleteModal;

        // Menu texts
        private Text _titleTxt, _subtitleTxt, _menuStatsTxt;
        private Text _endlessBtnTxt, _levelsBtnTxt, _raceBtnTxt, _onlineBtnTxt, _shopBtnTxt;
        private Text _tutBtnTxt, _aboutBtnTxt, _langBtnTxt, _soundBtnTxt, _hintTxt;

        // HUD elements
        private Text _hudDistTxt, _hudCoinsTxt, _hudSpeedTxt, _hudLivesTxt, _hudRankTxt;
        private GameObject _levelBarRoot, _pickupPill, _rankPill;
        private Text _levelBarLabel, _pickupPillTxt;
        private Image _levelBarFill, _edgeWarnOverlay, _fxFlashOverlay;
        private Text _bannerTxt;
        private float _bannerTimer;

        // Modals texts
        private Text _pauseTitleTxt, _pauseResumeTxt, _pauseRetryTxt, _pauseMenuTxt;
        private Text _goTitleTxt, _goStatsTxt, _goRecordTxt, _goRetryTxt, _goMenuTxt;
        private Text _lcTitleTxt, _lcStarsTxt, _lcStatsTxt, _lcNextTxt, _lcRetryTxt, _lcMenuTxt;
        private Button _lcNextBtn;
        private Text _rcTitleTxt, _rcRankTxt, _rcStandingsTxt, _rcRetryTxt, _rcMenuTxt;

        private Text _levelsModalTitle, _levelsCloseTxt;
        private Transform _levelsGridRoot;

        private Text _shopModalTitle, _shopWalletTxt, _shopCloseTxt;
        private Text _tabCarsTxt, _tabTrailsTxt, _tabThemesTxt;
        private Transform _shopGridRoot;
        private int _shopTab; // 0=Cars, 1=Trails, 2=Themes

        // Online modal
        private Text _onlineTitleTxt, _onlineStatusTxt, _onlineSlotsTxt, _onlineCloseTxt;
        private Text _onQuickTxt, _onCreateTxt, _onBotsTxt, _onStartTxt, _onCopyTxt, _onLeaveTxt;

        // Tutorial & About
        private Text _tutTitleTxt, _tutBodyTxt, _tutCloseTxt;
        private Text _aboutTitleTxt, _aboutBodyTxt, _aboutCloseTxt;

        private static readonly Color ColGlass = new Color(0.03f, 0.07f, 0.22f, 0.86f);
        private static readonly Color ColGlassLight = new Color(0.06f, 0.13f, 0.34f, 0.90f);
        private static readonly Color ColCyan = new Color(0.14f, 0.92f, 1.00f, 1f);
        private static readonly Color ColMagenta = new Color(1.00f, 0.18f, 0.86f, 1f);
        private static readonly Color ColGold = new Color(1.00f, 0.82f, 0.20f, 1f);
        private static readonly Color ColGreen = new Color(0.24f, 0.95f, 0.56f, 1f);
        private static readonly Color ColRed = new Color(1.00f, 0.26f, 0.30f, 1f);
        private static readonly Color ColDim = new Color(0.01f, 0.03f, 0.12f, 0.64f);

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

            BuildOverlays(canvasGo.transform);
            BuildMenu(canvasGo.transform);
            BuildHUD(canvasGo.transform);
            BuildPauseModal(canvasGo.transform);
            BuildLevelsModal(canvasGo.transform);
            BuildShopModal(canvasGo.transform);
            BuildOnlineModal(canvasGo.transform);
            BuildTutorialModal(canvasGo.transform);
            BuildAboutModal(canvasGo.transform);
            BuildGameOverModal(canvasGo.transform);
            BuildLevelCompleteModal(canvasGo.transform);
            BuildRaceCompleteModal(canvasGo.transform);

            OnlineSession3D.Ensure().OnLobbyChanged += RefreshOnlineView;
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
            _rankPill.SetActive(_gm.Mode == GameMode.BotRace || _gm.Mode == GameMode.OnlineRace);
        }

        public void ShowPause() => _pauseModal.SetActive(true);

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

        public void OpenOnlineModal()
        {
            SynthAudio.Ensure().PlayClick();
            _onlineModal.SetActive(true);
            RefreshOnlineView();
        }

        public void OpenTutorialModal()
        {
            SynthAudio.Ensure().PlayClick();
            SaveData.TutorialSeen = true;
            _tutorialModal.SetActive(true);
        }

        public void OpenAboutModal()
        {
            SynthAudio.Ensure().PlayClick();
            _aboutModal.SetActive(true);
        }

        public void ShowGameOver(int distance, int best, int coinsEarned, bool newRecord)
        {
            _hudPanel.SetActive(false);
            _gameOverModal.SetActive(true);
            _goTitleTxt.text = Loc.Get("game_over");
            _goRecordTxt.gameObject.SetActive(newRecord);
            _goRecordTxt.text = Loc.Get("new_record");
            _goStatsTxt.text = Loc.IsArabic
                ? Loc.Format($"المسافة: {distance}m   •   الأفضل: {best}m\nالعملات المكتسبة: +{coinsEarned}")
                : $"{Loc.Get("score")}: {distance}m   •   {Loc.Get("best")}: {best}m\n{Loc.Get("earned")}: +{coinsEarned}";
        }

        public void ShowLevelComplete(int levelNum, int stars, int coinsEarned)
        {
            _hudPanel.SetActive(false);
            _levelCompleteModal.SetActive(true);
            _lcTitleTxt.text = Loc.Get("level_complete");
            _lcStarsTxt.text = $"STARS: {stars} / 3";
            _lcStatsTxt.text = Loc.IsArabic
                ? Loc.Format($"المرحلة {levelNum}   •   +{coinsEarned} عملة   •   +2 جواهر")
                : $"{Loc.Get("level")} {levelNum}   •   +{coinsEarned} {Loc.Get("coins")}   •   +2 {Loc.Get("gems")}";
            _lcNextBtn.gameObject.SetActive(levelNum < LevelsData.Levels.Length);
        }

        public void ShowRaceComplete(int rank, int coinsEarned, IReadOnlyList<RivalCarState> rivals)
        {
            _hudPanel.SetActive(false);
            _raceCompleteModal.SetActive(true);
            _rcTitleTxt.text = Loc.Get("race_complete");
            _rcRankTxt.text = RankLabel(rank) + (rank == 1 ? "  (+3 GEMS)" : "");
            _rcRankTxt.color = rank == 1 ? ColGold : ColCyan;

            string lines = $"YOU: {RankLabel(rank)}   •   +{coinsEarned} {Loc.Get("coins")}";
            foreach (var r in rivals)
                lines += $"\n{r.name} — {Mathf.FloorToInt(r.z)}m";
            _rcStandingsTxt.text = lines;
        }

        public void ShowBanner(string text, Color color)
        {
            if (_bannerTxt == null) return;
            _bannerTxt.text = text;
            _bannerTxt.color = color;
            _bannerTxt.gameObject.SetActive(true);
            _bannerTimer = 1.6f;
        }

        public void UpdateHUD(float distance, int scorePts, int coins, float speed, float edgeWarn, float targetDist,
            int lives, int combo, int rank, float elapsed, bool hasShield, float magnetT, float doubleT, float slowT,
            float lightning, float glitch)
        {
            int distInt = Mathf.FloorToInt(distance);
            int kmh = Mathf.RoundToInt(speed * 3.2f);
            _hudDistTxt.text = combo > 1 ? $"{distInt} m  x{combo}" : $"{distInt} m";
            _hudCoinsTxt.text = $"$ {coins}";
            _hudSpeedTxt.text = $"{kmh} {Loc.Get("speed")}";
            _hudLivesTxt.text = $"HP: {lives}/3";
            _hudLivesTxt.color = lives <= 1 ? ColRed : (lives == 2 ? ColGold : ColGreen);

            if (_rankPill.activeSelf && rank > 0)
            {
                _hudRankTxt.text = $"{RankLabel(rank)} / 4";
                _hudRankTxt.color = rank == 1 ? ColGold : ColCyan;
            }

            if (_levelBarRoot.activeSelf)
            {
                var def = LevelsData.Get(_gm.CurrentLevelNumber);
                float prog = 0f;
                string txt = "";
                switch (def.goalType)
                {
                    case LevelGoalType.Coins:
                        prog = Mathf.Clamp01(coins / Mathf.Max(1f, def.target));
                        txt = $"L{def.number} • {coins}/{(int)def.target} COINS";
                        break;
                    case LevelGoalType.Survive:
                        prog = Mathf.Clamp01(elapsed / Mathf.Max(1f, def.target));
                        txt = $"L{def.number} • {Mathf.FloorToInt(elapsed)}/{(int)def.target}s";
                        break;
                    case LevelGoalType.TimeTrial:
                        prog = Mathf.Clamp01(distance / Mathf.Max(1f, def.target));
                        int rem = Mathf.Max(0, Mathf.CeilToInt(def.timeLimit - elapsed));
                        txt = $"L{def.number} • {distInt}/{(int)def.target}m • {rem}s";
                        break;
                    default:
                        prog = Mathf.Clamp01(distance / Mathf.Max(1f, def.target));
                        txt = $"L{def.number} • {distInt}/{(int)def.target}m";
                        break;
                }
                _levelBarFill.fillAmount = prog;
                _levelBarLabel.text = txt;
            }

            // Active pickup pill
            if (doubleT > 0f) { _pickupPill.SetActive(true); _pickupPillTxt.text = $"{Loc.Get("double")} {doubleT:0.0}s"; _pickupPillTxt.color = ColGold; }
            else if (magnetT > 0f) { _pickupPill.SetActive(true); _pickupPillTxt.text = $"{Loc.Get("magnet")} {magnetT:0.0}s"; _pickupPillTxt.color = ColMagenta; }
            else if (slowT > 0f) { _pickupPill.SetActive(true); _pickupPillTxt.text = $"{Loc.Get("slowmo")} {slowT:0.0}s"; _pickupPillTxt.color = ColGreen; }
            else if (hasShield) { _pickupPill.SetActive(true); _pickupPillTxt.text = Loc.Get("shield"); _pickupPillTxt.color = ColCyan; }
            else _pickupPill.SetActive(false);

            float alpha = edgeWarn > 0.05f ? edgeWarn * (0.22f + 0.14f * Mathf.Sin(Time.time * 18f)) : 0f;
            _edgeWarnOverlay.color = new Color(1.0f, 0.16f, 0.12f, alpha);

            if (lightning > 0.02f) _fxFlashOverlay.color = new Color(0.75f, 0.94f, 1f, lightning * 0.45f);
            else if (glitch > 0.02f) _fxFlashOverlay.color = new Color(1.0f, 0.18f, 0.88f, glitch * 0.16f);
            else _fxFlashOverlay.color = new Color(0f, 0f, 0f, 0f);
        }

        public void ToggleLanguage()
        {
            SynthAudio.Ensure().PlayClick();
            SaveData.IsArabic = !SaveData.IsArabic;
            RefreshAllLocalization();
            if (_levelsModal.activeSelf) RebuildLevelsGrid();
            if (_shopModal.activeSelf) RebuildShopGrid();
            if (_onlineModal.activeSelf) RefreshOnlineView();
        }

        private void ToggleSound()
        {
            SaveData.Muted = !SaveData.Muted;
            if (!SaveData.Muted) SynthAudio.Ensure().PlayClick();
            RefreshAllLocalization();
        }

        private string RankLabel(int rank) => Loc.Get("pos_" + Mathf.Clamp(rank, 1, 4));

        private void HideAllPanels()
        {
            _menuPanel.SetActive(false);
            _hudPanel.SetActive(false);
            _pauseModal.SetActive(false);
            _levelsModal.SetActive(false);
            _shopModal.SetActive(false);
            _onlineModal.SetActive(false);
            _tutorialModal.SetActive(false);
            _aboutModal.SetActive(false);
            _gameOverModal.SetActive(false);
            _levelCompleteModal.SetActive(false);
            _raceCompleteModal.SetActive(false);
            _edgeWarnOverlay.color = Color.clear;
            _fxFlashOverlay.color = Color.clear;
        }

        private void RefreshMenuStats()
        {
            _menuStatsTxt.text = Loc.IsArabic
                ? Loc.Format($"الأفضل: {SaveData.BestDistance}m   •   العملات: {SaveData.TotalCoins}   •   الجواهر: {SaveData.TotalGems}")
                : $"{Loc.Get("best")}: {SaveData.BestDistance}m   •   {Loc.Get("coins")}: {SaveData.TotalCoins}   •   {Loc.Get("gems")}: {SaveData.TotalGems}";
        }

        private void RefreshAllLocalization()
        {
            _titleTxt.text = Loc.Get("title");
            _subtitleTxt.text = Loc.Get("subtitle");
            _endlessBtnTxt.text = Loc.Get("endless");
            _levelsBtnTxt.text = Loc.Get("levels");
            _raceBtnTxt.text = Loc.Get("race");
            _onlineBtnTxt.text = Loc.Get("online");
            _shopBtnTxt.text = Loc.Get("shop");
            _tutBtnTxt.text = Loc.Get("tutorial");
            _aboutBtnTxt.text = Loc.Get("about");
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
            _rcRetryTxt.text = Loc.Get("retry");
            _rcMenuTxt.text = Loc.Get("menu");

            _levelsModalTitle.text = Loc.Get("levels");
            _levelsCloseTxt.text = Loc.Get("close");

            _shopModalTitle.text = Loc.Get("shop");
            _shopCloseTxt.text = Loc.Get("close");
            _tabCarsTxt.text = Loc.Get("tab_cars");
            _tabTrailsTxt.text = Loc.Get("tab_trails");
            _tabThemesTxt.text = Loc.Get("tab_themes");

            _onlineTitleTxt.text = Loc.Get("online_title");
            _onQuickTxt.text = Loc.Get("quick_match");
            _onCreateTxt.text = Loc.Get("create_room");
            _onBotsTxt.text = Loc.Get("add_bot");
            _onStartTxt.text = Loc.Get("start_race");
            _onCopyTxt.text = Loc.Get("copy_code");
            _onLeaveTxt.text = Loc.Get("leave_room");
            _onlineCloseTxt.text = Loc.Get("close");

            _tutTitleTxt.text = Loc.Get("tutorial");
            _tutBodyTxt.text = Loc.Get("tut_body");
            _tutCloseTxt.text = Loc.Get("close");

            _aboutTitleTxt.text = Loc.Get("about");
            _aboutBodyTxt.text = Loc.Get("about_body");
            _aboutCloseTxt.text = Loc.Get("close");
        }

        private void BuildOverlays(Transform root)
        {
            _edgeWarnOverlay = MakeFullImage(root, "EdgeWarnOverlay", Color.clear);
            _fxFlashOverlay = MakeFullImage(root, "FXFlashOverlay", Color.clear);

            _bannerTxt = MakeText(root, "BannerText", "", 30, ColCyan, TextAnchor.MiddleCenter);
            _bannerTxt.fontStyle = FontStyle.Bold;
            SetRect(_bannerTxt.rectTransform, new Vector2(0.5f, 0.78f), new Vector2(0.5f, 0.78f), Vector2.zero, new Vector2(580f, 54f));
            _bannerTxt.gameObject.SetActive(false);
        }

        private void BuildMenu(Transform root)
        {
            _menuPanel = new GameObject("MenuPanel");
            _menuPanel.transform.SetParent(root, false);
            Stretch(_menuPanel.AddComponent<RectTransform>());

            // Top title card
            var topBox = MakePanel(_menuPanel.transform, "TitleBlock", new Color(0.02f, 0.05f, 0.18f, 0.58f), ColCyan, 1.5f);
            SetRect(topBox.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(540f, 118f), new Vector2(0.5f, 1f));

            _titleTxt = MakeText(topBox.transform, "Title", "NEON RUSH 3D", 42, ColCyan, TextAnchor.MiddleCenter);
            _titleTxt.fontStyle = FontStyle.Bold;
            SetRect(_titleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -32f), new Vector2(500f, 50f));

            _subtitleTxt = MakeText(topBox.transform, "Subtitle", "SYNTHWAVE HIGHWAY", 15, ColMagenta, TextAnchor.MiddleCenter);
            SetRect(_subtitleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -68f), new Vector2(480f, 24f));

            _menuStatsTxt = MakeText(topBox.transform, "MenuStats", "", 17, ColGold, TextAnchor.MiddleCenter);
            SetRect(_menuStatsTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -96f), new Vector2(500f, 26f));

            // Compact bottom dock with all 5 modes + 4 utility buttons (keeps center 3D scene open!)
            var dock = new GameObject("BottomDock");
            dock.transform.SetParent(_menuPanel.transform, false);
            SetRect(dock.AddComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 10f), new Vector2(760f, 114f), new Vector2(0.5f, 0f));

            // Row 1: 5 Mode buttons
            MakeNeonButton(dock.transform, "EndlessBtn", "ENDLESS", ColCyan, new Color(0.03f, 0.20f, 0.36f, 0.92f), out _endlessBtnTxt, () => _gm.StartEndless());
            SetRect(dock.transform.Find("EndlessBtn").GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-296f, -24f), new Vector2(138f, 44f));

            MakeNeonButton(dock.transform, "LevelsBtn", "LEVELS", ColMagenta, new Color(0.24f, 0.05f, 0.28f, 0.92f), out _levelsBtnTxt, OpenLevelsModal);
            SetRect(dock.transform.Find("LevelsBtn").GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-148f, -24f), new Vector2(138f, 44f));

            MakeNeonButton(dock.transform, "RaceBtn", "RACE 4P", ColGreen, new Color(0.04f, 0.22f, 0.16f, 0.92f), out _raceBtnTxt, () => _gm.StartBotRace());
            SetRect(dock.transform.Find("RaceBtn").GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(138f, 44f));

            MakeNeonButton(dock.transform, "OnlineBtn", "ONLINE", ColCyan, new Color(0.08f, 0.14f, 0.36f, 0.92f), out _onlineBtnTxt, OpenOnlineModal);
            SetRect(dock.transform.Find("OnlineBtn").GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(148f, -24f), new Vector2(138f, 44f));

            MakeNeonButton(dock.transform, "ShopBtn", "GARAGE", ColGold, new Color(0.24f, 0.16f, 0.04f, 0.92f), out _shopBtnTxt, OpenShopModal);
            SetRect(dock.transform.Find("ShopBtn").GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(296f, -24f), new Vector2(138f, 44f));

            _endlessBtnTxt.fontSize = _levelsBtnTxt.fontSize = _raceBtnTxt.fontSize = _onlineBtnTxt.fontSize = _shopBtnTxt.fontSize = 17;

            // Row 2: 4 Utility buttons
            MakeNeonButton(dock.transform, "TutBtn", "HOW TO PLAY", ColCyan, ColGlass, out _tutBtnTxt, OpenTutorialModal);
            SetRect(dock.transform.Find("TutBtn").GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-216f, -72f), new Vector2(138f, 32f));

            MakeNeonButton(dock.transform, "AboutBtn", "ABOUT", ColMagenta, ColGlass, out _aboutBtnTxt, OpenAboutModal);
            SetRect(dock.transform.Find("AboutBtn").GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-72f, -72f), new Vector2(130f, 32f));

            MakeNeonButton(dock.transform, "LangBtn", "عربي", ColCyan, ColGlass, out _langBtnTxt, ToggleLanguage);
            SetRect(dock.transform.Find("LangBtn").GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(72f, -72f), new Vector2(130f, 32f));

            MakeNeonButton(dock.transform, "SoundBtn", "SFX ON", ColGold, ColGlass, out _soundBtnTxt, ToggleSound);
            SetRect(dock.transform.Find("SoundBtn").GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(216f, -72f), new Vector2(138f, 32f));

            _tutBtnTxt.fontSize = _aboutBtnTxt.fontSize = _langBtnTxt.fontSize = _soundBtnTxt.fontSize = 14;

            _hintTxt = MakeText(dock.transform, "Hint", "", 13, new Color(0.76f, 0.90f, 1f, 0.85f), TextAnchor.MiddleCenter);
            SetRect(_hintTxt.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 8f), new Vector2(720f, 20f));
        }

        private void BuildHUD(Transform root)
        {
            _hudPanel = new GameObject("HUDPanel");
            _hudPanel.transform.SetParent(root, false);
            Stretch(_hudPanel.AddComponent<RectTransform>());

            // Top-left HUD spaced 24px from screen edges
            var hudCard = MakePanel(_hudPanel.transform, "TopLeftHUD", ColGlass, ColCyan, 1.5f);
            SetRect(hudCard.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -24f), new Vector2(276f, 94f), new Vector2(0f, 1f));

            _hudDistTxt = MakeText(hudCard.transform, "Dist", "0 m", 26, Color.white, TextAnchor.MiddleLeft);
            _hudDistTxt.fontStyle = FontStyle.Bold;
            SetRect(_hudDistTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -26f), new Vector2(170f, 32f), new Vector2(0f, 0.5f));

            _hudCoinsTxt = MakeText(hudCard.transform, "Coins", "$ 0", 19, ColGold, TextAnchor.MiddleRight);
            _hudCoinsTxt.fontStyle = FontStyle.Bold;
            SetRect(_hudCoinsTxt.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -26f), new Vector2(90f, 28f), new Vector2(1f, 0.5f));

            _hudSpeedTxt = MakeText(hudCard.transform, "Speed", "140 KM/H", 15, ColMagenta, TextAnchor.MiddleLeft);
            SetRect(_hudSpeedTxt.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(16f, -66f), new Vector2(140f, 24f), new Vector2(0f, 0.5f));

            _hudLivesTxt = MakeText(hudCard.transform, "Lives", "HP: 3/3", 16, ColGreen, TextAnchor.MiddleRight);
            _hudLivesTxt.fontStyle = FontStyle.Bold;
            SetRect(_hudLivesTxt.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-16f, -66f), new Vector2(100f, 24f), new Vector2(1f, 0.5f));

            // Level progress bar below top-left card
            _levelBarRoot = MakePanel(_hudPanel.transform, "LevelProgress", ColGlass, ColMagenta, 1.2f);
            SetRect(_levelBarRoot.GetComponent<RectTransform>(), new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(24f, -126f), new Vector2(276f, 44f), new Vector2(0f, 1f));

            _levelBarLabel = MakeText(_levelBarRoot.transform, "LvlLabel", "L1", 14, Color.white, TextAnchor.MiddleLeft);
            SetRect(_levelBarLabel.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(12f, -14f), new Vector2(252f, 20f), new Vector2(0f, 0.5f));

            var barBg = new GameObject("BarBg");
            barBg.transform.SetParent(_levelBarRoot.transform, false);
            var bgImg = barBg.AddComponent<Image>();
            bgImg.color = new Color(0.1f, 0.16f, 0.35f, 0.9f);
            SetRect(bgImg.rectTransform, new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 10f), new Vector2(-24f, 8f));

            var barFillGo = new GameObject("BarFill");
            barFillGo.transform.SetParent(barBg.transform, false);
            _levelBarFill = barFillGo.AddComponent<Image>();
            _levelBarFill.color = ColCyan;
            _levelBarFill.type = Image.Type.Filled;
            _levelBarFill.fillMethod = Image.FillMethod.Horizontal;
            Stretch(_levelBarFill.rectTransform);

            // Race position pill (top-center)
            _rankPill = MakePanel(_hudPanel.transform, "RankPill", ColGlass, ColGold, 1.5f);
            SetRect(_rankPill.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -24f), new Vector2(160f, 42f), new Vector2(0.5f, 1f));
            _hudRankTxt = MakeText(_rankPill.transform, "RankTxt", "1ST / 4", 22, ColGold, TextAnchor.MiddleCenter);
            _hudRankTxt.fontStyle = FontStyle.Bold;
            Stretch(_hudRankTxt.rectTransform);
            _rankPill.SetActive(false);

            // Active pickup pill
            _pickupPill = MakePanel(_hudPanel.transform, "PickupPill", ColGlass, ColCyan, 1.4f);
            SetRect(_pickupPill.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -74f), new Vector2(210f, 36f), new Vector2(0.5f, 1f));
            _pickupPillTxt = MakeText(_pickupPill.transform, "PickupTxt", "SHIELD", 16, ColCyan, TextAnchor.MiddleCenter);
            _pickupPillTxt.fontStyle = FontStyle.Bold;
            Stretch(_pickupPillTxt.rectTransform);
            _pickupPill.SetActive(false);

            // Top-right Pause button
            var pauseBtn = MakeNeonButton(_hudPanel.transform, "PauseBtn", "II", ColCyan, ColGlass, out var pauseTxt, () => _gm.PauseGame());
            pauseTxt.fontSize = 20;
            SetRect(pauseBtn.GetComponent<RectTransform>(), new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-24f, -24f), new Vector2(52f, 52f), new Vector2(1f, 1f));
        }

        private void BuildPauseModal(Transform root)
        {
            _pauseModal = MakeModalBackdrop(root, "PauseModal");
            var card = MakePanel(_pauseModal.transform, "Card", ColGlass, ColCyan, 2f);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(360f, 270f));

            _pauseTitleTxt = MakeText(card.transform, "Title", "PAUSED", 28, ColCyan, TextAnchor.MiddleCenter);
            _pauseTitleTxt.fontStyle = FontStyle.Bold;
            SetRect(_pauseTitleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(320f, 38f));

            var b1 = MakeNeonButton(card.transform, "Resume", "RESUME", ColCyan, ColGlassLight, out _pauseResumeTxt, () => _gm.ResumeGame());
            SetRect(b1.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -100f), new Vector2(240f, 44f));

            var b2 = MakeNeonButton(card.transform, "Retry", "RETRY", ColMagenta, ColGlassLight, out _pauseRetryTxt, () => _gm.RetryRun());
            SetRect(b2.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -158f), new Vector2(240f, 44f));

            var b3 = MakeNeonButton(card.transform, "Menu", "MENU", ColGold, ColGlassLight, out _pauseMenuTxt, () => _gm.EnterMenu());
            SetRect(b3.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -216f), new Vector2(240f, 44f));
        }

        private void BuildLevelsModal(Transform root)
        {
            _levelsModal = MakeModalBackdrop(root, "LevelsModal");
            var card = MakePanel(_levelsModal.transform, "Card", ColGlass, ColMagenta, 2f);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(640f, 404f));

            _levelsModalTitle = MakeText(card.transform, "Title", "LEVELS", 26, ColMagenta, TextAnchor.MiddleCenter);
            _levelsModalTitle.fontStyle = FontStyle.Bold;
            SetRect(_levelsModalTitle.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -28f), new Vector2(400f, 36f));

            var gridGo = new GameObject("LevelsGrid");
            gridGo.transform.SetParent(card.transform, false);
            SetRect(gridGo.AddComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -2f), new Vector2(600f, 270f));
            var glg = gridGo.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(112f, 118f);
            glg.spacing = new Vector2(10f, 12f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 5;
            glg.childAlignment = TextAnchor.MiddleCenter;
            _levelsGridRoot = gridGo.transform;

            var closeBtn = MakeNeonButton(card.transform, "Close", "CLOSE", ColCyan, ColGlassLight, out _levelsCloseTxt, () => { SynthAudio.Ensure().PlayClick(); _levelsModal.SetActive(false); });
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 28f), new Vector2(160f, 38f));
        }

        private void RebuildLevelsGrid()
        {
            for (int i = _levelsGridRoot.childCount - 1; i >= 0; i--) Destroy(_levelsGridRoot.GetChild(i).gameObject);
            int maxUnlocked = SaveData.HighestUnlockedLevel;
            for (int i = 0; i < LevelsData.Levels.Length; i++)
            {
                var def = LevelsData.Levels[i];
                bool unlocked = def.number <= maxUnlocked;
                int stars = SaveData.GetLevelStars(def.number);
                Color border = unlocked ? ColCyan : new Color(0.35f, 0.40f, 0.55f, 0.6f);
                Color bg = unlocked ? ColGlassLight : new Color(0.05f, 0.06f, 0.14f, 0.7f);

                string goalLine = LevelsData.GoalSummary(def);
                string status = unlocked ? (stars > 0 ? $"{stars}/3 *" : "PLAY") : Loc.Get("locked");
                string label = $"{def.number}\n{goalLine}\n{status}";
                int lvlNum = def.number;

                var btn = MakeNeonButton(_levelsGridRoot, "Lvl_" + def.number, label, border, bg, out var txt, () =>
                {
                    if (!unlocked) return;
                    _levelsModal.SetActive(false);
                    _gm.StartLevel(lvlNum);
                });
                btn.interactable = unlocked;
                txt.fontSize = 12;
                txt.color = unlocked ? (stars > 0 ? ColGold : Color.white) : new Color(0.55f, 0.6f, 0.7f, 0.7f);
            }
        }

        private void BuildShopModal(Transform root)
        {
            _shopModal = MakeModalBackdrop(root, "ShopModal");
            var card = MakePanel(_shopModal.transform, "Card", ColGlass, ColGold, 2f);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(680f, 430f));

            _shopModalTitle = MakeText(card.transform, "Title", "GARAGE", 26, ColGold, TextAnchor.MiddleLeft);
            _shopModalTitle.fontStyle = FontStyle.Bold;
            SetRect(_shopModalTitle.rectTransform, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(22f, -26f), new Vector2(180f, 34f), new Vector2(0f, 0.5f));

            _shopWalletTxt = MakeText(card.transform, "Wallet", "$ 0  •  G 10", 18, ColGold, TextAnchor.MiddleRight);
            _shopWalletTxt.fontStyle = FontStyle.Bold;
            SetRect(_shopWalletTxt.rectTransform, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-22f, -26f), new Vector2(260f, 34f), new Vector2(1f, 0.5f));

            // 3 Tabs: CARS | TRAILS | THEMES
            var t0 = MakeNeonButton(card.transform, "TabCars", "CARS", ColCyan, ColGlassLight, out _tabCarsTxt, () => { _shopTab = 0; RebuildShopGrid(); });
            SetRect(t0.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-140f, -66f), new Vector2(126f, 32f));
            var t1 = MakeNeonButton(card.transform, "TabTrails", "TRAILS", ColMagenta, ColGlassLight, out _tabTrailsTxt, () => { _shopTab = 1; RebuildShopGrid(); });
            SetRect(t1.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -66f), new Vector2(126f, 32f));
            var t2 = MakeNeonButton(card.transform, "TabThemes", "THEMES", ColGold, ColGlassLight, out _tabThemesTxt, () => { _shopTab = 2; RebuildShopGrid(); });
            SetRect(t2.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(140f, -66f), new Vector2(126f, 32f));
            _tabCarsTxt.fontSize = _tabTrailsTxt.fontSize = _tabThemesTxt.fontSize = 14;

            var gridGo = new GameObject("ShopGrid");
            gridGo.transform.SetParent(card.transform, false);
            SetRect(gridGo.AddComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -14f), new Vector2(640f, 250f));
            var glg = gridGo.AddComponent<GridLayoutGroup>();
            glg.cellSize = new Vector2(120f, 112f);
            glg.spacing = new Vector2(10f, 10f);
            glg.constraint = GridLayoutGroup.Constraint.FixedColumnCount;
            glg.constraintCount = 5;
            glg.childAlignment = TextAnchor.MiddleCenter;
            _shopGridRoot = gridGo.transform;

            var closeBtn = MakeNeonButton(card.transform, "Close", "CLOSE", ColCyan, ColGlassLight, out _shopCloseTxt, () =>
            {
                SynthAudio.Ensure().PlayClick();
                _shopModal.SetActive(false);
                RefreshMenuStats();
            });
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(160f, 36f));
        }

        private void RebuildShopGrid()
        {
            _shopWalletTxt.text = $"$ {SaveData.TotalCoins}   •   G {SaveData.TotalGems}";
            for (int i = _shopGridRoot.childCount - 1; i >= 0; i--) Destroy(_shopGridRoot.GetChild(i).gameObject);

            if (_shopTab == 0)
            {
                for (int i = 0; i < ShopData.Skins.Length; i++)
                {
                    var s = ShopData.Skins[i];
                    int idx = i;
                    bool owned = SaveData.IsSkinOwned(i);
                    bool sel = SaveData.SelectedSkin == i;
                    string priceTxt = s.currency == ShopCurrency.Gems ? $"G {s.price}" : $"$ {s.price}";
                    AddShopTile(Loc.Raw(s.nameEn, s.nameAr), s.swatchColor, owned, sel, priceTxt, () =>
                    {
                        if (owned) { SaveData.SelectedSkin = idx; _gm.RefreshCarCosmetics(); RebuildShopGrid(); }
                        else if (TrySpend(s.price, s.currency)) { SaveData.UnlockSkin(idx); SaveData.SelectedSkin = idx; _gm.RefreshCarCosmetics(); RebuildShopGrid(); }
                    });
                }
            }
            else if (_shopTab == 1)
            {
                for (int i = 0; i < ShopData.Trails.Length; i++)
                {
                    var t = ShopData.Trails[i];
                    int idx = i;
                    bool owned = SaveData.IsTrailOwned(i);
                    bool sel = SaveData.SelectedTrail == i;
                    string priceTxt = t.currency == ShopCurrency.Gems ? $"G {t.price}" : $"$ {t.price}";
                    AddShopTile(Loc.Raw(t.nameEn, t.nameAr), t.rainbow ? ColMagenta : t.headColor, owned, sel, priceTxt, () =>
                    {
                        if (owned) { SaveData.SelectedTrail = idx; _gm.RefreshCarCosmetics(); RebuildShopGrid(); }
                        else if (TrySpend(t.price, t.currency)) { SaveData.UnlockTrail(idx); SaveData.SelectedTrail = idx; _gm.RefreshCarCosmetics(); RebuildShopGrid(); }
                    });
                }
            }
            else
            {
                for (int i = 0; i < ShopData.Themes.Length; i++)
                {
                    var th = ShopData.Themes[i];
                    int idx = i;
                    bool owned = SaveData.IsThemeOwned(i);
                    bool sel = SaveData.SelectedTheme == i;
                    AddShopTile(Loc.Raw(th.nameEn, th.nameAr), th.swatch, owned, sel, $"$ {th.price}", () =>
                    {
                        if (owned) { SaveData.SelectedTheme = idx; _gm.RefreshCarCosmetics(); RebuildShopGrid(); }
                        else if (TrySpend(th.price, ShopCurrency.Coins)) { SaveData.UnlockTheme(idx); SaveData.SelectedTheme = idx; _gm.RefreshCarCosmetics(); RebuildShopGrid(); }
                    });
                }
            }
        }

        private bool TrySpend(int price, ShopCurrency cur)
        {
            if (cur == ShopCurrency.Gems)
            {
                if (SaveData.TotalGems < price) { SynthAudio.Ensure().PlayEdgeWarn(); return false; }
                SaveData.TotalGems -= price;
            }
            else
            {
                if (SaveData.TotalCoins < price) { SynthAudio.Ensure().PlayEdgeWarn(); return false; }
                SaveData.TotalCoins -= price;
            }
            SynthAudio.Ensure().PlayWin();
            return true;
        }

        private void AddShopTile(string title, Color swatch, bool owned, bool selected, string priceTxt, UnityEngine.Events.UnityAction onClick)
        {
            var tile = MakePanel(_shopGridRoot, "Tile", ColGlassLight, selected ? ColCyan : swatch, selected ? 2.2f : 1.2f);
            var sw = new GameObject("Swatch");
            sw.transform.SetParent(tile.transform, false);
            sw.AddComponent<Image>().color = swatch;
            SetRect(sw.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -12f), new Vector2(98f, 10f));

            var nt = MakeText(tile.transform, "Name", title, 12, Color.white, TextAnchor.MiddleCenter);
            nt.fontStyle = FontStyle.Bold;
            SetRect(nt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -44f), new Vector2(110f, 34f));

            string lbl = selected ? Loc.Get("equipped") : (owned ? Loc.Get("equip") : priceTxt);
            var b = MakeNeonButton(tile.transform, "Act", lbl, selected ? ColGreen : (owned ? ColCyan : ColGold), ColGlass, out var bt, onClick);
            bt.fontSize = 12;
            SetRect(b.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 20f), new Vector2(98f, 28f));
        }

        private void BuildOnlineModal(Transform root)
        {
            _onlineModal = MakeModalBackdrop(root, "OnlineModal");
            var card = MakePanel(_onlineModal.transform, "Card", ColGlass, ColCyan, 2f);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(560f, 396f));

            _onlineTitleTxt = MakeText(card.transform, "Title", "ONLINE MULTIPLAYER", 26, ColCyan, TextAnchor.MiddleCenter);
            _onlineTitleTxt.fontStyle = FontStyle.Bold;
            SetRect(_onlineTitleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -30f), new Vector2(500f, 36f));

            _onlineStatusTxt = MakeText(card.transform, "Status", "", 14, ColGold, TextAnchor.MiddleCenter);
            SetRect(_onlineStatusTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -62f), new Vector2(520f, 24f));

            var sess = OnlineSession3D.Ensure();
            var bQuick = MakeNeonButton(card.transform, "Quick", "QUICK MATCH", ColCyan, ColGlassLight, out _onQuickTxt, () => sess.QuickMatch());
            SetRect(bQuick.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(-170f, -102f), new Vector2(160f, 38f));

            var bCreate = MakeNeonButton(card.transform, "Create", "CREATE ROOM", ColMagenta, ColGlassLight, out _onCreateTxt, () => sess.CreateRoom());
            SetRect(bCreate.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -102f), new Vector2(160f, 38f));

            var bBots = MakeNeonButton(card.transform, "Bots", "+ FILL BOTS", ColGold, ColGlassLight, out _onBotsTxt, () => sess.FillWithBots());
            SetRect(bBots.GetComponent<RectTransform>(), new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(170f, -102f), new Vector2(160f, 38f));
            _onQuickTxt.fontSize = _onCreateTxt.fontSize = _onBotsTxt.fontSize = 14;

            var slotsBox = MakePanel(card.transform, "SlotsBox", new Color(0.02f, 0.05f, 0.16f, 0.9f), ColMagenta, 1.2f);
            SetRect(slotsBox.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -18f), new Vector2(500f, 134f));
            _onlineSlotsTxt = MakeText(slotsBox.transform, "SlotsTxt", "", 16, Color.white, TextAnchor.MiddleCenter);
            Stretch(_onlineSlotsTxt.rectTransform);

            var bStart = MakeNeonButton(card.transform, "Start", "START RACE", ColGreen, ColGlassLight, out _onStartTxt, () => { _onlineModal.SetActive(false); sess.RequestStartRace(); });
            SetRect(bStart.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-170f, 76f), new Vector2(160f, 38f));

            var bCopy = MakeNeonButton(card.transform, "Copy", "COPY CODE", ColCyan, ColGlassLight, out _onCopyTxt, () => { sess.CopyRoomCode(); ShowBanner("CODE COPIED: " + sess.RoomCode, ColCyan); });
            SetRect(bCopy.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 76f), new Vector2(150f, 38f));

            var bLeave = MakeNeonButton(card.transform, "Leave", "LEAVE", ColRed, ColGlassLight, out _onLeaveTxt, () => sess.LeaveRoom());
            SetRect(bLeave.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(170f, 76f), new Vector2(150f, 38f));
            _onStartTxt.fontSize = _onCopyTxt.fontSize = _onLeaveTxt.fontSize = 14;

            var closeBtn = MakeNeonButton(card.transform, "Close", "CLOSE", ColCyan, ColGlassLight, out _onlineCloseTxt, () => _onlineModal.SetActive(false));
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 26f), new Vector2(160f, 36f));
        }

        private void RefreshOnlineView()
        {
            if (_onlineStatusTxt == null) return;
            var sess = OnlineSession3D.Ensure();
            _onlineStatusTxt.text = sess.StatusText;
            if (!sess.InRoom)
            {
                _onlineSlotsTxt.text = Loc.IsArabic
                    ? Loc.Format("اضغط مباراة سريعة أو إنشاء غرفة لبدء سباق من 4 سيارات")
                    : "Tap QUICK MATCH or CREATE ROOM to start a 4-car lobby";
                return;
            }
            string s = $"ROOM CODE: {sess.RoomCode}\n";
            for (int i = 0; i < sess.Slots.Count; i++)
            {
                var sl = sess.Slots[i];
                s += sl.occupied ? $"[{i + 1}] {sl.name}   " : $"[{i + 1}] ---   ";
                if (i == 1) s += "\n";
            }
            _onlineSlotsTxt.text = s;
        }

        private void BuildTutorialModal(Transform root)
        {
            _tutorialModal = MakeModalBackdrop(root, "TutorialModal");
            var card = MakePanel(_tutorialModal.transform, "Card", ColGlass, ColCyan, 2f);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 310f));

            _tutTitleTxt = MakeText(card.transform, "Title", "HOW TO PLAY", 26, ColCyan, TextAnchor.MiddleCenter);
            _tutTitleTxt.fontStyle = FontStyle.Bold;
            SetRect(_tutTitleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(480f, 36f));

            _tutBodyTxt = MakeText(card.transform, "Body", "", 17, Color.white, TextAnchor.MiddleCenter);
            SetRect(_tutBodyTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(490f, 170f));

            var closeBtn = MakeNeonButton(card.transform, "Close", "CLOSE", ColCyan, ColGlassLight, out _tutCloseTxt, () => _tutorialModal.SetActive(false));
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(160f, 40f));
        }

        private void BuildAboutModal(Transform root)
        {
            _aboutModal = MakeModalBackdrop(root, "AboutModal");
            var card = MakePanel(_aboutModal.transform, "Card", ColGlass, ColMagenta, 2f);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(540f, 300f));

            _aboutTitleTxt = MakeText(card.transform, "Title", "ABOUT", 26, ColMagenta, TextAnchor.MiddleCenter);
            _aboutTitleTxt.fontStyle = FontStyle.Bold;
            SetRect(_aboutTitleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -34f), new Vector2(480f, 36f));

            _aboutBodyTxt = MakeText(card.transform, "Body", "", 16, Color.white, TextAnchor.MiddleCenter);
            SetRect(_aboutBodyTxt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -4f), new Vector2(490f, 160f));

            var closeBtn = MakeNeonButton(card.transform, "Close", "CLOSE", ColCyan, ColGlassLight, out _aboutCloseTxt, () => _aboutModal.SetActive(false));
            SetRect(closeBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(160f, 40f));
        }

        private void BuildGameOverModal(Transform root)
        {
            _gameOverModal = MakeModalBackdrop(root, "GameOverModal");
            var card = MakePanel(_gameOverModal.transform, "Card", ColGlass, ColMagenta, 2f);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(430f, 286f));

            _goTitleTxt = MakeText(card.transform, "Title", "WIPEOUT!", 30, ColMagenta, TextAnchor.MiddleCenter);
            _goTitleTxt.fontStyle = FontStyle.Bold;
            SetRect(_goTitleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(390f, 42f));

            _goRecordTxt = MakeText(card.transform, "Record", "NEW RECORD!", 18, ColGold, TextAnchor.MiddleCenter);
            _goRecordTxt.fontStyle = FontStyle.Bold;
            SetRect(_goRecordTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -76f), new Vector2(360f, 28f));

            _goStatsTxt = MakeText(card.transform, "Stats", "", 19, Color.white, TextAnchor.MiddleCenter);
            SetRect(_goStatsTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -138f), new Vector2(390f, 70f));

            var r = MakeNeonButton(card.transform, "Retry", "RETRY", ColCyan, ColGlassLight, out _goRetryTxt, () => _gm.RetryRun());
            SetRect(r.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-95f, 40f), new Vector2(170f, 46f));

            var m = MakeNeonButton(card.transform, "Menu", "MENU", ColGold, ColGlassLight, out _goMenuTxt, () => _gm.EnterMenu());
            SetRect(m.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(95f, 40f), new Vector2(170f, 46f));
        }

        private void BuildLevelCompleteModal(Transform root)
        {
            _levelCompleteModal = MakeModalBackdrop(root, "LevelCompleteModal");
            var card = MakePanel(_levelCompleteModal.transform, "Card", ColGlass, ColCyan, 2f);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(450f, 300f));

            _lcTitleTxt = MakeText(card.transform, "Title", "LEVEL COMPLETE!", 28, ColCyan, TextAnchor.MiddleCenter);
            _lcTitleTxt.fontStyle = FontStyle.Bold;
            SetRect(_lcTitleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -38f), new Vector2(420f, 40f));

            _lcStarsTxt = MakeText(card.transform, "Stars", "STARS: 3 / 3", 26, ColGold, TextAnchor.MiddleCenter);
            _lcStarsTxt.fontStyle = FontStyle.Bold;
            SetRect(_lcStarsTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -88f), new Vector2(360f, 40f));

            _lcStatsTxt = MakeText(card.transform, "Stats", "", 18, Color.white, TextAnchor.MiddleCenter);
            SetRect(_lcStatsTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -144f), new Vector2(420f, 36f));

            _lcNextBtn = MakeNeonButton(card.transform, "Next", "NEXT LEVEL", ColGreen, ColGlassLight, out _lcNextTxt, () => _gm.NextLevel());
            SetRect(_lcNextBtn.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 92f), new Vector2(260f, 44f));

            var r = MakeNeonButton(card.transform, "Retry", "RETRY", ColCyan, ColGlassLight, out _lcRetryTxt, () => _gm.RetryRun());
            SetRect(r.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-95f, 36f), new Vector2(165f, 40f));

            var m = MakeNeonButton(card.transform, "Menu", "MENU", ColGold, ColGlassLight, out _lcMenuTxt, () => _gm.EnterMenu());
            SetRect(m.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(95f, 36f), new Vector2(165f, 40f));
        }

        private void BuildRaceCompleteModal(Transform root)
        {
            _raceCompleteModal = MakeModalBackdrop(root, "RaceCompleteModal");
            var card = MakePanel(_raceCompleteModal.transform, "Card", ColGlass, ColGreen, 2f);
            SetRect(card.GetComponent<RectTransform>(), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(450f, 310f));

            _rcTitleTxt = MakeText(card.transform, "Title", "RACE FINISHED!", 28, ColGreen, TextAnchor.MiddleCenter);
            _rcTitleTxt.fontStyle = FontStyle.Bold;
            SetRect(_rcTitleTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -36f), new Vector2(410f, 40f));

            _rcRankTxt = MakeText(card.transform, "Rank", "1ST", 30, ColGold, TextAnchor.MiddleCenter);
            _rcRankTxt.fontStyle = FontStyle.Bold;
            SetRect(_rcRankTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -84f), new Vector2(390f, 40f));

            _rcStandingsTxt = MakeText(card.transform, "Standings", "", 16, Color.white, TextAnchor.MiddleCenter);
            SetRect(_rcStandingsTxt.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -168f), new Vector2(410f, 110f));

            var r = MakeNeonButton(card.transform, "Retry", "RETRY", ColCyan, ColGlassLight, out _rcRetryTxt, () => _gm.RetryRun());
            SetRect(r.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-95f, 36f), new Vector2(165f, 42f));

            var m = MakeNeonButton(card.transform, "Menu", "MENU", ColGold, ColGlassLight, out _rcMenuTxt, () => _gm.EnterMenu());
            SetRect(m.GetComponent<RectTransform>(), new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(95f, 36f), new Vector2(165f, 42f));
        }

        // --- Helpers ---
        private Image MakeFullImage(Transform parent, string name, Color col)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Stretch(go.AddComponent<RectTransform>());
            var img = go.AddComponent<Image>();
            img.color = col;
            img.raycastTarget = false;
            return img;
        }

        private GameObject MakeModalBackdrop(Transform parent, string name)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Stretch(go.AddComponent<RectTransform>());
            go.AddComponent<Image>().color = ColDim;
            go.SetActive(false);
            return go;
        }

        private GameObject MakePanel(Transform parent, string name, Color bg, Color border, float borderPx)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.AddComponent<RectTransform>();
            go.AddComponent<Image>().color = bg;
            var o = go.AddComponent<Outline>();
            o.effectColor = border;
            o.effectDistance = new Vector2(borderPx, -borderPx);
            return go;
        }

        private Button MakeNeonButton(Transform parent, string name, string label, Color borderColor, Color bgColor,
            out Text labelText, UnityEngine.Events.UnityAction onClick)
        {
            var go = MakePanel(parent, name, bgColor, borderColor, 1.5f);
            var btn = go.AddComponent<Button>();
            btn.onClick.AddListener(onClick);
            labelText = MakeText(go.transform, "Label", label, 18, Color.white, TextAnchor.MiddleCenter);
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
            var sh = go.AddComponent<Shadow>();
            sh.effectColor = new Color(0f, 0f, 0f, 0.72f);
            sh.effectDistance = new Vector2(1.4f, -1.4f);
            return txt;
        }

        private static void Stretch(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        }

        private static void SetRect(RectTransform rt, Vector2 anchorMin, Vector2 anchorMax, Vector2 pos, Vector2 size, Vector2? pivot = null)
        {
            rt.anchorMin = anchorMin; rt.anchorMax = anchorMax;
            rt.pivot = pivot ?? new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos; rt.sizeDelta = size;
        }
    }
}
