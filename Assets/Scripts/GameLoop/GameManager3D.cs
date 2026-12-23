using UnityEngine;
using UnityEngine.EventSystems;

namespace NeonRush3D
{
    public enum GameState
    {
        Menu = 0,
        Countdown = 1,
        Playing = 2,
        Paused = 3,
        GameOver = 4,
        LevelComplete = 5,
        RaceComplete = 6
    }

    public enum GameMode
    {
        Endless = 0,
        Level = 1,
        BotRace = 2,
        OnlineRace = 3
    }

    /// Central Neon Rush 3D game loop: Endless + Ghost, 10 Levels (5 goal types), 4P Bot Race,
    /// Online Multiplayer, 3 Lives + Respawn, Edge Combos, Weather/Glitch/Earthquake patterns, 4 Pickups.
    public class GameManager3D : MonoBehaviour
    {
        public const int MaxLives = 3;
        public static GameManager3D Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Menu;
        public GameMode Mode { get; private set; } = GameMode.Endless;
        public int CurrentLevelNumber { get; private set; } = 1;

        public float DistanceMeters { get; private set; }
        public int ScorePoints { get; private set; }
        public int RunCoins { get; private set; }
        public float CurrentSpeed { get; private set; }
        public int LivesLeft { get; private set; } = MaxLives;
        public float ElapsedTime { get; private set; }
        public bool NewRecord { get; private set; }
        public int EarnedStars { get; private set; }
        public int FinalRank { get; private set; } = 1;
        public int EdgeCombo { get; private set; } = 1;

        // Active pickups
        public bool HasShield { get; private set; }
        public float MagnetTimer { get; private set; }
        public float DoubleScoreTimer { get; private set; }
        public float SlowMoTimer { get; private set; }
        public float EdgeWarnAmount { get; private set; }

        private RoadTrack3D _road;
        private SynthEnvironment _env;
        private DeLoreanCar3D _car;
        private Collectibles3D _collectibles;
        private GhostCar3D _ghost;
        private BotRacer3D _bots;
        private WeatherFX3D _weather;
        private ChaseCamera3D _chaseCam;
        private SynthUI _ui;
        private SynthAudio _audio;
        private OnlineSession3D _online;

        private float _carZ;
        private float _carX;
        private float _steerSmooth;
        private float _startSpeed = 46f;
        private float _maxSpeed = 104f;
        private float _targetDistance = -1f;
        private float _crashSlowMoTimer;
        private float _invulnTimer;
        private float _countdownTimer;
        private int _lastCountInt;
        private float _edgeDriftAccum;
        private float _eventTimer;
        private int _eventIndex;
        private float _quakeTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Application.targetFrameRate = 60;
        }

        private void Start()
        {
            _audio = SynthAudio.Ensure();
            _online = OnlineSession3D.Ensure();
            _online.OnRaceStartRequested += StartOnlineRace;
            _online.OnRemoteTick += (actor, z, u, yaw, lives, fin) => _bots?.ApplyRemoteState(actor, z, u, yaw, lives, fin);

            var cam = Camera.main;
            if (cam == null)
            {
                var camGo = new GameObject("Main Camera");
                camGo.tag = "MainCamera";
                cam = camGo.AddComponent<Camera>();
                camGo.AddComponent<AudioListener>();
            }
            _chaseCam = cam.gameObject.GetComponent<ChaseCamera3D>() ?? cam.gameObject.AddComponent<ChaseCamera3D>();
            _chaseCam.Initialize(cam);

            _road = new GameObject("RoadTrack3D").AddComponent<RoadTrack3D>();
            _road.Initialize();

            _env = new GameObject("SynthEnvironment").AddComponent<SynthEnvironment>();
            _env.Initialize(_road);

            _car = new GameObject("DeLoreanCar3D").AddComponent<DeLoreanCar3D>();
            _car.Initialize();

            _collectibles = new GameObject("Collectibles3D").AddComponent<Collectibles3D>();
            _collectibles.Initialize(_road);

            _ghost = new GameObject("GhostCar3D").AddComponent<GhostCar3D>();
            _ghost.Initialize(_road);

            _bots = new GameObject("BotRacer3D").AddComponent<BotRacer3D>();
            _bots.Initialize(_road);

            _weather = new GameObject("WeatherFX3D").AddComponent<WeatherFX3D>();
            _weather.Initialize();

            _ui = new GameObject("SynthUI").AddComponent<SynthUI>();
            _ui.Initialize(this);

            gameObject.AddComponent<TestHooks>();

            EnterMenu();
        }

        public void EnterMenu()
        {
            Time.timeScale = 1f;
            State = GameState.Menu;
            _crashSlowMoTimer = 0f;
            _invulnTimer = 0f;
            HasShield = false;
            MagnetTimer = 0f;
            DoubleScoreTimer = 0f;
            SlowMoTimer = 0f;
            EdgeWarnAmount = 0f;
            EdgeCombo = 1;

            _bots.ClearRivals();
            _ghost.Hide();
            _weather.SetWeather(WeatherType.Clear);

            _road.ConfigureTrack(true, 7.2f, 0.72f, -1f, 1.37f);
            _carZ = 0f;
            _carX = 0f;
            _steerSmooth = 0f;
            CurrentSpeed = 42f;
            _car.SetVisible(true);
            _car.SetShieldActive(false);
            _car.ClearTrails();
            RefreshCarCosmetics();
            _env.ResetAround(0f);
            _collectibles.ResetRun(0f);
            UpdateVisualTransforms(0f);
            _chaseCam.SnapTo(_car.transform.position, _road.GetCenterX(_carZ + 32f));

            _ui.ShowMenu();
        }

        public void StartEndless()
        {
            _audio.PlayClick();
            Mode = GameMode.Endless;
            CurrentLevelNumber = 1;
            _startSpeed = 46f;
            _maxSpeed = 104f;
            _targetDistance = -1f;
            BeginRun(true, 7.2f, 0.90f, -1f, Random.Range(0.5f, 9.5f), false);
            _ghost.StartRun(true);
            if (_ghost.HasGhost) _ui.ShowBanner(Loc.Get("ghost_active"), new Color(0.18f, 0.96f, 1f));
        }

        public void StartLevel(int levelNumber)
        {
            _audio.PlayClick();
            Mode = GameMode.Level;
            CurrentLevelNumber = Mathf.Clamp(levelNumber, 1, LevelsData.Levels.Length);
            var def = LevelsData.Get(CurrentLevelNumber);
            _startSpeed = def.startSpeed;
            _maxSpeed = def.maxSpeed;
            _targetDistance = (def.goalType == LevelGoalType.Distance || def.goalType == LevelGoalType.TimeTrial || def.goalType == LevelGoalType.BeatBot) ? def.target : -1f;
            BeginRun(false, def.roadHalfWidth, def.curveIntensity, _targetDistance, CurrentLevelNumber * 1.93f, def.goalType == LevelGoalType.BeatBot);
            if (def.goalType == LevelGoalType.BeatBot)
                _bots.SpawnBotRivals(1, def.botDiff, _startSpeed);
        }

        public void StartBotRace()
        {
            _audio.PlayClick();
            Mode = GameMode.BotRace;
            _startSpeed = 52f;
            _maxSpeed = 92f;
            _targetDistance = 1000f;
            BeginRun(false, 7.2f, 0.95f, _targetDistance, Random.Range(1f, 8f), true);
            _bots.SpawnBotRivals(3, BotDifficulty.Normal, _startSpeed);
        }

        public void StartOnlineRace()
        {
            _audio.PlayClick();
            Mode = GameMode.OnlineRace;
            _startSpeed = 52f;
            _maxSpeed = 92f;
            _targetDistance = 1000f;
            BeginRun(false, 7.2f, 0.95f, _targetDistance, 4.21f, true);
            _bots.SpawnOnlineRivals(_online.Slots, _online.MyActorNr, _startSpeed);
        }

        public void RetryRun()
        {
            if (Mode == GameMode.Level) StartLevel(CurrentLevelNumber);
            else if (Mode == GameMode.BotRace) StartBotRace();
            else if (Mode == GameMode.OnlineRace) StartOnlineRace();
            else StartEndless();
        }

        public void NextLevel() => StartLevel(Mathf.Min(CurrentLevelNumber + 1, LevelsData.Levels.Length));

        private void BeginRun(bool endless, float halfWidth, float curveIntensity, float finishZ, float seed, bool useCountdown)
        {
            Time.timeScale = 1f;
            DistanceMeters = 0f;
            ScorePoints = 0;
            RunCoins = 0;
            ElapsedTime = 0f;
            LivesLeft = MaxLives;
            NewRecord = false;
            EarnedStars = 0;
            FinalRank = 1;
            EdgeCombo = 1;
            _edgeDriftAccum = 0f;
            HasShield = false;
            MagnetTimer = 0f;
            DoubleScoreTimer = 0f;
            SlowMoTimer = 0f;
            EdgeWarnAmount = 0f;
            _crashSlowMoTimer = 0f;
            _invulnTimer = 0f;
            _quakeTimer = 0f;
            _eventTimer = 14f;
            _eventIndex = 0;

            _bots.ClearRivals();
            _ghost.Hide();
            _weather.SetWeather(WeatherType.Clear);

            _road.ConfigureTrack(endless, halfWidth, curveIntensity, finishZ, seed);
            _carZ = 0f;
            _carX = _road.GetCenterX(0f);
            _steerSmooth = 0f;
            CurrentSpeed = _startSpeed;

            _car.SetVisible(true);
            _car.SetShieldActive(false);
            _car.ClearTrails();
            RefreshCarCosmetics();
            _env.ResetAround(0f);
            _collectibles.ResetRun(0f);
            UpdateVisualTransforms(0f);
            _chaseCam.SnapTo(_car.transform.position, _road.GetCenterX(32f));

            _ui.ShowHUD();
            if (useCountdown)
            {
                State = GameState.Countdown;
                _countdownTimer = 2.6f;
                _lastCountInt = 4;
            }
            else
            {
                State = GameState.Playing;
            }
        }

        public void PauseGame()
        {
            if (State != GameState.Playing) return;
            _audio.PlayClick();
            State = GameState.Paused;
            Time.timeScale = 0f;
            _ui.ShowPause();
        }

        public void ResumeGame()
        {
            if (State != GameState.Paused) return;
            _audio.PlayClick();
            State = GameState.Playing;
            Time.timeScale = 1f;
            _ui.ShowHUD();
        }

        public void RefreshCarCosmetics()
        {
            if (_car != null)
            {
                _car.ApplySkin(SaveData.SelectedSkin);
                _car.ApplyTrail(SaveData.SelectedTrail);
            }
            if (_env != null) _env.ApplyTheme(ShopData.GetTheme(SaveData.SelectedTheme));
        }

        public void SetDebugWeather(int idx)
        {
            _weather?.SetWeather((WeatherType)Mathf.Clamp(idx, 0, 3));
        }

        public void TriggerDebugCrash()
        {
            if (State == GameState.Playing)
            {
                LivesLeft = 1;
                HandleOffRoadCrash(_road.GetCenterX(_carZ), _road.GetHalfWidth(_carZ), 1f);
            }
        }

        private void Update()
        {
            if (State == GameState.Playing && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))) { PauseGame(); return; }
            if (State == GameState.Paused && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P))) { ResumeGame(); return; }
            if (State == GameState.GameOver && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return))) { RetryRun(); return; }

            if (State == GameState.Paused) { _audio.SetEngineState(false, 0f); return; }

            if (_crashSlowMoTimer > 0f)
            {
                _crashSlowMoTimer -= Time.unscaledDeltaTime;
                if (_crashSlowMoTimer <= 0f && State == GameState.GameOver) Time.timeScale = 1f;
            }

            if (State == GameState.Menu) { UpdateMenuAttract(); return; }

            if (State == GameState.Countdown)
            {
                _countdownTimer -= Time.deltaTime;
                int c = Mathf.CeilToInt(_countdownTimer);
                if (c != _lastCountInt && c > 0)
                {
                    _lastCountInt = c;
                    _audio.PlayCountdown(false);
                    _ui.ShowBanner(c.ToString(), new Color(1f, 0.84f, 0.2f));
                }
                UpdateVisualTransforms(0f);
                if (_countdownTimer <= 0f)
                {
                    State = GameState.Playing;
                    _audio.PlayCountdown(true);
                    _ui.ShowBanner("GO!", new Color(0.24f, 1f, 0.56f));
                }
                return;
            }

            if (State == GameState.Playing) UpdateGameplay();
            else
            {
                _audio.SetEngineState(false, 0f);
                UpdateVisualTransforms(EdgeWarnAmount);
            }
        }

        private void UpdateMenuAttract()
        {
            _audio.SetEngineState(false, 0f);
            float dt = Time.deltaTime;
            CurrentSpeed = 40f;
            _carZ += CurrentSpeed * dt;
            float targetX = _road.GetCenterX(_carZ + 5f);
            float diff = targetX - _carX;
            _carX += Mathf.Clamp(diff * 4.5f, -22f, 22f) * dt;
            _steerSmooth = Mathf.Lerp(_steerSmooth, Mathf.Clamp(diff * 0.25f, -1f, 1f), 1f - Mathf.Exp(-6f * dt));
            UpdateVisualTransforms(0f);
        }

        private void UpdateGameplay()
        {
            float dt = Time.deltaTime;
            ElapsedTime += dt;

            if (MagnetTimer > 0f) MagnetTimer = Mathf.Max(0f, MagnetTimer - dt);
            if (DoubleScoreTimer > 0f) DoubleScoreTimer = Mathf.Max(0f, DoubleScoreTimer - dt);
            if (SlowMoTimer > 0f) SlowMoTimer = Mathf.Max(0f, SlowMoTimer - dt);
            if (_invulnTimer > 0f)
            {
                _invulnTimer -= dt;
                _car.SetVisible(Mathf.Sin(Time.time * 32f) > 0f);
                if (_invulnTimer <= 0f) _car.SetVisible(true);
            }
            if (_quakeTimer > 0f)
            {
                _quakeTimer -= dt;
                _chaseCam.AddShake(0.08f, 0.14f);
            }

            // Dynamic synthwave weather & road events during Endless mode
            if (Mode == GameMode.Endless)
            {
                _eventTimer -= dt;
                if (_eventTimer <= 0f)
                {
                    _eventTimer = 18f;
                    _eventIndex = (_eventIndex + 1) % 4;
                    if (_eventIndex == 1) { _weather.SetWeather(WeatherType.NeonRain); _ui.ShowBanner(Loc.Get("pat_rain"), new Color(0.2f, 0.92f, 1f)); }
                    else if (_eventIndex == 2) { _weather.SetWeather(WeatherType.StormWind); _ui.ShowBanner(Loc.Get("pat_wind"), new Color(1f, 0.28f, 0.88f)); }
                    else if (_eventIndex == 3) { _weather.SetWeather(WeatherType.NeonGlitch); _quakeTimer = 4f; _ui.ShowBanner(Loc.Get("pat_glitch"), new Color(1f, 0.82f, 0.2f)); }
                    else { _weather.SetWeather(WeatherType.Clear); }
                }
            }

            // Speed ramp
            float progressT = _targetDistance > 0f
                ? Mathf.Clamp01(DistanceMeters / _targetDistance)
                : Mathf.Clamp01(DistanceMeters / 2200f);
            float targetSpeed = Mathf.Lerp(_startSpeed, _maxSpeed, progressT);
            if (SlowMoTimer > 0f) targetSpeed *= 0.65f;
            CurrentSpeed = Mathf.Lerp(CurrentSpeed, targetSpeed, 1f - Mathf.Exp(-3f * dt));

            float rawInput = ReadSteerInput();
            float rampSpeed = Mathf.Abs(rawInput) > 0.01f ? 11.5f : 14f;
            _steerSmooth = Mathf.MoveTowards(_steerSmooth, rawInput, rampSpeed * dt);

            float prevZ = _carZ;
            _carZ += CurrentSpeed * dt;
            DistanceMeters = _carZ;
            float deltaDist = _carZ - prevZ;

            float steerSpeed = Mathf.Lerp(17.5f, 34f, Mathf.InverseLerp(40f, 105f, CurrentSpeed));
            _carX += (_steerSmooth * steerSpeed + _weather.WindForce) * dt;

            float centerX = _road.GetCenterX(_carZ);
            float hw = _road.GetHalfWidth(_carZ);
            float u = (_carX - centerX) / hw;
            float absU = Mathf.Abs(u);

            // Edge drift combo (x2..x4) when riding close to curb!
            if (absU > 0.64f && absU <= 1.0f && _invulnTimer <= 0f)
            {
                _edgeDriftAccum += dt;
                int newCombo = Mathf.Clamp(1 + Mathf.FloorToInt(_edgeDriftAccum / 1.1f), 1, 4);
                if (newCombo > EdgeCombo)
                {
                    EdgeCombo = newCombo;
                    _audio.PlayCombo(EdgeCombo);
                    _ui.ShowBanner($"{Loc.Get("edge_combo")} x{EdgeCombo}", new Color(1f, 0.84f, 0.2f));
                }
                _audio.PlaySpark();
            }
            else
            {
                _edgeDriftAccum = Mathf.MoveTowards(_edgeDriftAccum, 0f, dt * 1.4f);
                if (_edgeDriftAccum <= 0.1f) EdgeCombo = 1;
            }

            float scoreMult = (DoubleScoreTimer > 0f ? 2f : 1f) * EdgeCombo;
            ScorePoints += Mathf.RoundToInt(deltaDist * scoreMult);

            if (absU > 0.74f)
            {
                EdgeWarnAmount = Mathf.InverseLerp(0.74f, 1.0f, absU);
                _audio.PlayEdgeWarn();
            }
            else EdgeWarnAmount = Mathf.MoveTowards(EdgeWarnAmount, 0f, dt * 4f);

            // Off-road check
            if (absU > 1.04f && _invulnTimer <= 0f)
            {
                if (HandleOffRoadCrash(centerX, hw, u)) return;
            }

            // Collectibles
            _collectibles.UpdateAndCollect(new Vector3(_carX, 0f, _carZ), _carZ, MagnetTimer > 0f, OnCoinCollected, OnPickupCollected);

            // Ghost & Bots & Online sync
            float roadYaw = Mathf.Atan(_road.GetSlopeX(_carZ)) * Mathf.Rad2Deg;
            float carYaw = roadYaw * 0.55f + _steerSmooth * 17f;
            if (Mode == GameMode.Endless) _ghost.Tick(dt, _carZ, u, carYaw, true);
            if (Mode == GameMode.BotRace || Mode == GameMode.OnlineRace || (Mode == GameMode.Level && LevelsData.Get(CurrentLevelNumber).goalType == LevelGoalType.BeatBot))
            {
                _bots.UpdateRivals(dt, _carZ, u, _startSpeed, _maxSpeed, _targetDistance, ElapsedTime);
                if (Mode == GameMode.OnlineRace) _online.SendCarState(_carZ, u, carYaw, LivesLeft, false);
            }

            // Goal completion checks
            if (Mode == GameMode.Level && CheckLevelGoals()) return;
            if ((Mode == GameMode.BotRace || Mode == GameMode.OnlineRace) && DistanceMeters >= _targetDistance)
            {
                TriggerRaceComplete();
                return;
            }

            float speedNorm = Mathf.InverseLerp(40f, 105f, CurrentSpeed);
            _audio.SetEngineState(true, speedNorm, EdgeWarnAmount);
            UpdateVisualTransforms(EdgeWarnAmount);

            int rank = (Mode == GameMode.BotRace || Mode == GameMode.OnlineRace) ? _bots.GetPlayerRank(_carZ) : 0;
            _ui.UpdateHUD(DistanceMeters, ScorePoints, RunCoins, CurrentSpeed, EdgeWarnAmount, _targetDistance,
                LivesLeft, EdgeCombo, rank, ElapsedTime, HasShield, MagnetTimer, DoubleScoreTimer, SlowMoTimer,
                _weather.LightningFlash, _weather.GlitchAmount);
        }

        private bool HandleOffRoadCrash(float centerX, float hw, float u)
        {
            if (HasShield)
            {
                HasShield = false;
                _car.SetShieldActive(false);
                _carX = centerX + Mathf.Sign(u) * (hw * 0.55f);
                _audio.PlayShield();
                _chaseCam.AddShake(0.28f, 0.35f);
                _ui.ShowBanner(Loc.Get("shield_saved"), new Color(0.2f, 0.95f, 1f));
                return false;
            }

            LivesLeft--;
            _car.TriggerCrashSparks();
            _audio.PlayCrash();
            _chaseCam.AddShake(0.45f, 0.65f);
            EdgeCombo = 1;
            _edgeDriftAccum = 0f;

            if (LivesLeft > 0)
            {
                // Respawn safely on center of road with brief invulnerability!
                _carX = centerX;
                _steerSmooth = 0f;
                _invulnTimer = 1.6f;
                _car.ClearTrails();
                _ui.ShowBanner(Loc.Get("respawn"), new Color(1f, 0.36f, 0.25f));
                return false;
            }

            TriggerWipeout();
            return true;
        }

        private bool CheckLevelGoals()
        {
            var def = LevelsData.Get(CurrentLevelNumber);
            switch (def.goalType)
            {
                case LevelGoalType.Distance:
                    if (DistanceMeters >= def.target) { TriggerLevelComplete(); return true; }
                    break;
                case LevelGoalType.Coins:
                    if (RunCoins >= def.target) { TriggerLevelComplete(); return true; }
                    break;
                case LevelGoalType.Survive:
                    if (ElapsedTime >= def.target) { TriggerLevelComplete(); return true; }
                    break;
                case LevelGoalType.TimeTrial:
                    if (DistanceMeters >= def.target) { TriggerLevelComplete(); return true; }
                    if (ElapsedTime > def.timeLimit) { TriggerWipeout(); return true; }
                    break;
                case LevelGoalType.BeatBot:
                    if (DistanceMeters >= def.target)
                    {
                        int rank = _bots.GetPlayerRank(_carZ);
                        if (rank == 1) TriggerLevelComplete();
                        else TriggerWipeout();
                        return true;
                    }
                    break;
            }
            return false;
        }

        private float ReadSteerInput()
        {
            float key = 0f;
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) key -= 1f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) key += 1f;
            if (Mathf.Abs(key) > 0.01f) return key;

            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                    return touch.position.x < Screen.width * 0.5f ? -1f : 1f;
            }
            if (Input.GetMouseButton(0))
            {
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                    return Input.mousePosition.x < Screen.width * 0.5f ? -1f : 1f;
            }
            return 0f;
        }

        private void OnCoinCollected()
        {
            RunCoins += DoubleScoreTimer > 0f ? 2 : 1;
            _audio.PlayCoin();
        }

        private void OnPickupCollected(PickupKind kind)
        {
            _audio.PlayPickup();
            switch (kind)
            {
                case PickupKind.Shield:
                    HasShield = true; _car.SetShieldActive(true);
                    _ui.ShowBanner(Loc.Get("shield"), new Color(0.18f, 0.94f, 1f));
                    break;
                case PickupKind.Magnet:
                    MagnetTimer = 8.0f;
                    _ui.ShowBanner(Loc.Get("magnet"), new Color(1f, 0.25f, 0.88f));
                    break;
                case PickupKind.DoubleScore:
                    DoubleScoreTimer = 10.0f;
                    _ui.ShowBanner(Loc.Get("double"), new Color(1f, 0.84f, 0.2f));
                    break;
                case PickupKind.SlowMo:
                    SlowMoTimer = 5.0f;
                    _ui.ShowBanner(Loc.Get("slowmo"), new Color(0.68f, 0.35f, 1f));
                    break;
            }
        }

        private void TriggerWipeout()
        {
            State = GameState.GameOver;
            _audio.SetEngineState(false, 0f);
            Time.timeScale = 0.28f;
            _crashSlowMoTimer = 0.45f;

            int distInt = Mathf.FloorToInt(DistanceMeters);
            if (Mode == GameMode.Endless)
            {
                _ghost.FinishRunAndSaveIfBest(DistanceMeters);
                if (distInt > SaveData.BestDistance) { SaveData.BestDistance = distInt; NewRecord = true; }
            }
            SaveData.TotalCoins += RunCoins;
            _ui.ShowGameOver(distInt, SaveData.BestDistance, RunCoins, NewRecord);
        }

        private void TriggerLevelComplete()
        {
            State = GameState.LevelComplete;
            _audio.SetEngineState(false, 0f);
            _audio.PlayWin();

            var def = LevelsData.Get(CurrentLevelNumber);
            // Neon Rush star rule: 3 = no life lost, 2 = one life lost, 1 = finished
            EarnedStars = LivesLeft >= 3 ? 3 : (LivesLeft == 2 ? 2 : 1);

            int firstReward = SaveData.IsLevelRewardClaimed(CurrentLevelNumber) ? 0 : def.rewardCoins;
            if (firstReward > 0) SaveData.ClaimLevelReward(CurrentLevelNumber);
            int totalEarned = RunCoins + firstReward;
            SaveData.TotalCoins += totalEarned;
            SaveData.TotalGems += 2;
            SaveData.SetLevelStars(CurrentLevelNumber, EarnedStars);
            if (CurrentLevelNumber < LevelsData.Levels.Length) SaveData.HighestUnlockedLevel = CurrentLevelNumber + 1;

            _ui.ShowLevelComplete(CurrentLevelNumber, EarnedStars, totalEarned);
        }

        private void TriggerRaceComplete()
        {
            State = GameState.RaceComplete;
            _audio.SetEngineState(false, 0f);
            _audio.PlayWin();

            FinalRank = _bots.GetPlayerRank(_carZ);
            if (Mode == GameMode.OnlineRace) _online.SendCarState(_carZ, 0f, 0f, LivesLeft, true);

            int prize = FinalRank == 1 ? 80 : (FinalRank == 2 ? 45 : (FinalRank == 3 ? 25 : 10));
            if (FinalRank == 1) { SaveData.RaceWins++; SaveData.TotalGems += 3; }
            SaveData.TotalCoins += RunCoins + prize;

            _ui.ShowRaceComplete(FinalRank, RunCoins + prize, _bots.Rivals);
        }

        private void UpdateVisualTransforms(float edgeWarn)
        {
            float centerX = _road.GetCenterX(_carZ);
            float hw = _road.GetHalfWidth(_carZ);
            float carU = Mathf.Clamp((_carX - centerX) / hw, -1.35f, 1.35f);

            _car.transform.position = new Vector3(_carX, 0f, _carZ);
            float roadYaw = Mathf.Atan(_road.GetSlopeX(_carZ)) * Mathf.Rad2Deg;
            _car.SetTilt(roadYaw * 0.55f + _steerSmooth * 17f, -_steerSmooth * 7.5f, 0f);

            _road.UpdateRoadMesh(_carZ, carU, edgeWarn, _car.CurrentTaillightColor);

            float speedNorm = Mathf.InverseLerp(40f, 105f, CurrentSpeed);
            _chaseCam.UpdateChase(_car.transform.position, _road.GetCenterX(_carZ + 36f), _steerSmooth, speedNorm);
            _env.UpdateEnvironment(_chaseCam.transform.position, _carZ);
            _weather.UpdateFX(_chaseCam.transform.position, _car.transform.position, edgeWarn, speedNorm);
        }
    }
}
