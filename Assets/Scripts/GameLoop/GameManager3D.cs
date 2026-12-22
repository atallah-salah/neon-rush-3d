using UnityEngine;
using UnityEngine.EventSystems;

namespace NeonRush3D
{
    public enum GameState
    {
        Menu = 0,
        Playing = 1,
        Paused = 2,
        GameOver = 3,
        LevelComplete = 4
    }

    public enum GameMode
    {
        Endless = 0,
        Level = 1
    }

    /// Central single-player game loop for Neon Rush 3D.
    public class GameManager3D : MonoBehaviour
    {
        public static GameManager3D Instance { get; private set; }

        public GameState State { get; private set; } = GameState.Menu;
        public GameMode Mode { get; private set; } = GameMode.Endless;
        public int CurrentLevelNumber { get; private set; } = 1;

        public float DistanceMeters { get; private set; }
        public int RunCoins { get; private set; }
        public float CurrentSpeed { get; private set; }
        public bool NewRecord { get; private set; }
        public int EarnedStars { get; private set; }

        // Active pickups
        public bool HasShield { get; private set; }
        public float MagnetTimer { get; private set; }
        public float SlowMoTimer { get; private set; }
        public float EdgeWarnAmount { get; private set; }

        private RoadTrack3D _road;
        private SynthEnvironment _env;
        private DeLoreanCar3D _car;
        private Collectibles3D _collectibles;
        private ChaseCamera3D _chaseCam;
        private SynthUI _ui;
        private SynthAudio _audio;

        // Car physics state
        private float _carZ;
        private float _carX;
        private float _steerSmooth;
        private float _startSpeed = 46f;
        private float _maxSpeed = 104f;
        private float _targetDistance = -1f;
        private float _crashSlowMoTimer;
        private float _shieldFlashTimer;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            Application.targetFrameRate = 60;
        }

        private void Start()
        {
            _audio = SynthAudio.Ensure();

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
            HasShield = false;
            MagnetTimer = 0f;
            SlowMoTimer = 0f;
            EdgeWarnAmount = 0f;

            _road.ConfigureTrack(true, 7.2f, 0.72f, -1f, 1.37f);
            _carZ = 0f;
            _carX = 0f;
            _steerSmooth = 0f;
            CurrentSpeed = 42f;
            _car.SetVisible(true);
            _car.SetShieldActive(false);
            _car.ApplySkin(SaveData.SelectedSkin);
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
            BeginRun(true, 7.2f, 0.90f, -1f, Random.Range(0.5f, 9.5f));
        }

        public void StartLevel(int levelNumber)
        {
            _audio.PlayClick();
            Mode = GameMode.Level;
            CurrentLevelNumber = Mathf.Clamp(levelNumber, 1, LevelsData.Levels.Length);
            var def = LevelsData.Get(CurrentLevelNumber);
            _startSpeed = def.startSpeed;
            _maxSpeed = def.maxSpeed;
            _targetDistance = def.targetDistance;
            BeginRun(false, def.roadHalfWidth, def.curveIntensity, def.targetDistance, CurrentLevelNumber * 1.93f);
        }

        public void RetryRun()
        {
            if (Mode == GameMode.Level) StartLevel(CurrentLevelNumber);
            else StartEndless();
        }

        public void NextLevel()
        {
            int next = Mathf.Min(CurrentLevelNumber + 1, LevelsData.Levels.Length);
            StartLevel(next);
        }

        private void BeginRun(bool endless, float halfWidth, float curveIntensity, float finishZ, float seed)
        {
            Time.timeScale = 1f;
            State = GameState.Playing;
            DistanceMeters = 0f;
            RunCoins = 0;
            NewRecord = false;
            EarnedStars = 0;
            HasShield = false;
            MagnetTimer = 0f;
            SlowMoTimer = 0f;
            EdgeWarnAmount = 0f;
            _crashSlowMoTimer = 0f;

            _road.ConfigureTrack(endless, halfWidth, curveIntensity, finishZ, seed);
            _carZ = 0f;
            _carX = _road.GetCenterX(0f);
            _steerSmooth = 0f;
            CurrentSpeed = _startSpeed;

            _car.SetVisible(true);
            _car.SetShieldActive(false);
            _car.ApplySkin(SaveData.SelectedSkin);
            _env.ResetAround(0f);
            _collectibles.ResetRun(0f);
            UpdateVisualTransforms(0f);
            _chaseCam.SnapTo(_car.transform.position, _road.GetCenterX(32f));

            _ui.ShowHUD();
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

        public void RefreshCarSkin()
        {
            if (_car != null) _car.ApplySkin(SaveData.SelectedSkin);
        }

        public void TriggerDebugCrash()
        {
            if (State == GameState.Playing)
                TriggerWipeout();
        }

        private void Update()
        {
            if (State == GameState.Playing && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)))
            {
                PauseGame();
                return;
            }
            else if (State == GameState.Paused && (Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)))
            {
                ResumeGame();
                return;
            }
            else if (State == GameState.GameOver && (Input.GetKeyDown(KeyCode.Space) || Input.GetKeyDown(KeyCode.Return)))
            {
                RetryRun();
                return;
            }

            if (State == GameState.Paused)
            {
                _audio.SetEngineState(false, 0f);
                return;
            }

            if (_crashSlowMoTimer > 0f)
            {
                _crashSlowMoTimer -= Time.unscaledDeltaTime;
                if (_crashSlowMoTimer <= 0f && State == GameState.GameOver)
                    Time.timeScale = 1f;
            }

            if (State == GameState.Menu)
            {
                UpdateMenuAttract();
                return;
            }

            if (State == GameState.Playing)
            {
                UpdateGameplay();
            }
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

            // Smooth auto-pilot driving down the center of the curving highway behind the menu
            float targetX = _road.GetCenterX(_carZ + 5f);
            float diff = targetX - _carX;
            _carX += Mathf.Clamp(diff * 4.5f, -22f, 22f) * dt;
            _steerSmooth = Mathf.Lerp(_steerSmooth, Mathf.Clamp(diff * 0.25f, -1f, 1f), 1f - Mathf.Exp(-6f * dt));

            UpdateVisualTransforms(0f);
        }

        private void UpdateGameplay()
        {
            float dt = Time.deltaTime;

            // Timers
            if (MagnetTimer > 0f) MagnetTimer = Mathf.Max(0f, MagnetTimer - dt);
            if (SlowMoTimer > 0f) SlowMoTimer = Mathf.Max(0f, SlowMoTimer - dt);
            if (_shieldFlashTimer > 0f) _shieldFlashTimer -= dt;

            // Speed ramp
            float progressT = Mode == GameMode.Level
                ? Mathf.Clamp01(DistanceMeters / Mathf.Max(1f, _targetDistance))
                : Mathf.Clamp01(DistanceMeters / 2200f);
            float targetSpeed = Mathf.Lerp(_startSpeed, _maxSpeed, progressT);
            if (SlowMoTimer > 0f) targetSpeed *= 0.65f;
            CurrentSpeed = Mathf.Lerp(CurrentSpeed, targetSpeed, 1f - Mathf.Exp(-3f * dt));

            // Input: keyboard + touch/mouse screen halves
            float rawInput = ReadSteerInput();
            float rampSpeed = Mathf.Abs(rawInput) > 0.01f ? 11.5f : 14f;
            _steerSmooth = Mathf.MoveTowards(_steerSmooth, rawInput, rampSpeed * dt);

            // Advance along road
            _carZ += CurrentSpeed * dt;
            DistanceMeters = _carZ;

            // Lateral steering speed scales smoothly with forward speed so curves are always playable
            float steerSpeed = Mathf.Lerp(17.5f, 34f, Mathf.InverseLerp(40f, 105f, CurrentSpeed));
            _carX += _steerSmooth * steerSpeed * dt;

            float centerX = _road.GetCenterX(_carZ);
            float hw = _road.GetHalfWidth(_carZ);
            float u = (_carX - centerX) / hw;
            float absU = Mathf.Abs(u);

            // Edge warning
            if (absU > 0.74f)
            {
                EdgeWarnAmount = Mathf.InverseLerp(0.74f, 1.0f, absU);
                _audio.PlayEdgeWarn();
            }
            else
            {
                EdgeWarnAmount = Mathf.MoveTowards(EdgeWarnAmount, 0f, dt * 4f);
            }

            // Off-road check
            if (absU > 1.04f)
            {
                if (HasShield)
                {
                    HasShield = false;
                    _car.SetShieldActive(false);
                    _carX = centerX + Mathf.Sign(u) * (hw * 0.62f);
                    _shieldFlashTimer = 1.0f;
                    _audio.PlayShield();
                    _chaseCam.AddShake(0.28f, 0.35f);
                    _ui.ShowBanner(Loc.Get("shield_saved"), new Color(0.2f, 0.95f, 1f));
                }
                else
                {
                    TriggerWipeout();
                    return;
                }
            }

            // Collectibles
            _collectibles.UpdateAndCollect(
                new Vector3(_carX, 0f, _carZ),
                _carZ,
                MagnetTimer > 0f,
                OnCoinCollected,
                OnPickupCollected
            );

            // Level complete check
            if (Mode == GameMode.Level && DistanceMeters >= _targetDistance)
            {
                TriggerLevelComplete();
                return;
            }

            float speedNorm = Mathf.InverseLerp(40f, 105f, CurrentSpeed);
            _audio.SetEngineState(true, speedNorm);
            UpdateVisualTransforms(EdgeWarnAmount);
            _ui.UpdateHUD(DistanceMeters, RunCoins, CurrentSpeed, EdgeWarnAmount, _targetDistance, HasShield, MagnetTimer, SlowMoTimer);
        }

        private float ReadSteerInput()
        {
            float key = 0f;
            if (Input.GetKey(KeyCode.LeftArrow) || Input.GetKey(KeyCode.A)) key -= 1f;
            if (Input.GetKey(KeyCode.RightArrow) || Input.GetKey(KeyCode.D)) key += 1f;
            if (Mathf.Abs(key) > 0.01f) return key;

            // Touch input
            if (Input.touchCount > 0)
            {
                var touch = Input.GetTouch(0);
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                    return touch.position.x < Screen.width * 0.5f ? -1f : 1f;
            }

            // Mouse hold fallback (desktop testing / mobile browser click-hold)
            if (Input.GetMouseButton(0))
            {
                if (EventSystem.current == null || !EventSystem.current.IsPointerOverGameObject())
                    return Input.mousePosition.x < Screen.width * 0.5f ? -1f : 1f;
            }

            return 0f;
        }

        private void OnCoinCollected()
        {
            RunCoins++;
            _audio.PlayCoin();
        }

        private void OnPickupCollected(PickupKind kind)
        {
            _audio.PlayPickup();
            switch (kind)
            {
                case PickupKind.Shield:
                    HasShield = true;
                    _car.SetShieldActive(true);
                    _ui.ShowBanner(Loc.Get("shield"), new Color(0.18f, 0.94f, 1f));
                    break;
                case PickupKind.Magnet:
                    MagnetTimer = 8.0f;
                    _ui.ShowBanner(Loc.Get("magnet"), new Color(1f, 0.25f, 0.88f));
                    break;
                case PickupKind.SlowMo:
                    SlowMoTimer = 6.0f;
                    _ui.ShowBanner(Loc.Get("slowmo"), new Color(0.35f, 1f, 0.55f));
                    break;
            }
        }

        private void TriggerWipeout()
        {
            State = GameState.GameOver;
            _audio.SetEngineState(false, 0f);
            _audio.PlayCrash();
            _car.TriggerCrashSparks();
            _chaseCam.AddShake(0.55f, 0.72f);

            Time.timeScale = 0.28f;
            _crashSlowMoTimer = 0.45f;

            int distInt = Mathf.FloorToInt(DistanceMeters);
            if (Mode == GameMode.Endless && distInt > SaveData.BestDistance)
            {
                SaveData.BestDistance = distInt;
                NewRecord = true;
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
            EarnedStars = 1;
            if (RunCoins >= def.coinsForTwoStars) EarnedStars = 2;
            if (RunCoins >= def.coinsForThreeStars) EarnedStars = 3;

            int bonusCoins = 15 + CurrentLevelNumber * 5;
            int totalEarned = RunCoins + bonusCoins;
            SaveData.TotalCoins += totalEarned;
            SaveData.SetLevelStars(CurrentLevelNumber, EarnedStars);
            if (CurrentLevelNumber < LevelsData.Levels.Length)
                SaveData.HighestUnlockedLevel = CurrentLevelNumber + 1;

            _ui.ShowLevelComplete(CurrentLevelNumber, EarnedStars, totalEarned);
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
        }
    }
}
