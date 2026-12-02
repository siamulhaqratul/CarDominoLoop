using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

namespace CarDominoLoop
{
    public class CarDominoGameManager : RTManager
    {
        // =========================== CONSTANTS ===========================

        private const string PALETTE_RESOURCE_PATH = "CarColorPalette";

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [Header("Car Domino Loop References")]
        [SerializeField] private CarColorPaletteSO _colorPalette;
        [SerializeField] private ConveyorTrackView _trackView;
        [SerializeField] private ParkingLotView _parkingLotView;
        [SerializeField] private LinkRodView _linkRodView;
        [SerializeField] private VenetianDioramaView _dioramaView;
        [SerializeField] private CarDominoEffectsView _effectsView;
        [SerializeField] private CarDominoAudioController _audioController;
        [SerializeField] private CarDominoUIManager _uiManager;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private readonly CarDominoSimulation _simulation = new CarDominoSimulation();
        private readonly HashSet<int> _clearedLevels = new HashSet<int>();
        private readonly Dictionary<int, CarUnit> _activeCarViews = new Dictionary<int, CarUnit>();
        private readonly Stack<CarUnit> _carPool = new Stack<CarUnit>();
        private readonly HashSet<int> _seenIdsThisFrame = new HashSet<int>();

        private MaterialFactory _materials;
        private Transform _carsRoot;
        private Vector3 _baseCameraPos;
        private float _shakeTimer;
        private bool _modalScheduled;

        // =========================== PROPERTIES ==========================

        public CarDominoSimulation Simulation => _simulation;

        // ======================= UNITY CALLBACKS =========================

        public override void Awake()
        {
            Time.timeScale = 1f;
            Input.multiTouchEnabled = false;

            base.Awake();

            _materials = new MaterialFactory();
            if (_colorPalette == null)
            {
                _colorPalette = Resources.Load<CarColorPaletteSO>(PALETTE_RESOURCE_PATH);
            }

            if (_colorPalette == null)
            {
                _colorPalette = ScriptableObject.CreateInstance<CarColorPaletteSO>();
                _colorPalette.PopulateDefaultGddPalette();
            }

            EnsureSceneComponents();
            SubscribeSimulationEvents();
            SubscribeUiEvents();

            if (mainCamera != null)
            {
                ConfigureTopDownCamera();
                _baseCameraPos = mainCamera.transform.position;
            }
        }

        public override void Start()
        {
            base.Start();
            ChangeGameState(RTGameState.INITIALIZED);

            int startLevelIndex = gameplayData != null ? GetModedLevelNumber() : 0;
            LoadLevelByIndex(startLevelIndex);
            ChangeGameState(RTGameState.PLAYING);
        }

        private void Update()
        {
            float rawDt = Time.deltaTime;
            HandlePointerInput();

            _simulation.Step(rawDt);

            if (_dioramaView != null)
            {
                _dioramaView.UpdateWaves(rawDt);
            }

            if (_trackView != null)
            {
                _trackView.UpdateVisuals(rawDt, _simulation.SpeedMultiplier, _simulation.TrackCars.Count, _simulation.MaxTrackCapacity);
            }

            if (_parkingLotView != null)
            {
                _parkingLotView.UpdateColumnHighlights(_simulation.Columns, Time.time);
            }

            if (_effectsView != null)
            {
                _effectsView.UpdateEffects(rawDt);
                UpdateTutorialHand();
            }

            SyncCarViews();
            UpdateCameraShake(rawDt);
        }

        private void OnDestroy()
        {
            UnsubscribeSimulationEvents();
            UnsubscribeUiEvents();
            _materials?.Dispose();
        }

        // ========================= PUBLIC METHODS ========================

        public void LoadLevelByIndex(int index)
        {
            if (rtLevelSOHolder == null || rtLevelSOHolder.levels == null || rtLevelSOHolder.levels.Count == 0)
            {
                Debug.LogError("[CarDominoGameManager] RTLevelSOHolder has no levels configured.");
                return;
            }

            int total = rtLevelSOHolder.levels.Count;
            int wrapped = ((index % total) + total) % total;

            if (gameplayData != null)
            {
                gameplayData.SetLevelAmountTo(wrapped);
                SaveGame();
            }

            CarDominoLevelSO levelSO = rtLevelSOHolder.levels[wrapped] as CarDominoLevelSO;
            if (levelSO == null)
            {
                Debug.LogError($"[CarDominoGameManager] Level at index {wrapped} is not a CarDominoLevelSO.");
                return;
            }

            _modalScheduled = false;
            _shakeTimer = 0f;
            ReturnAllCarsToPool();
            _effectsView.ClearAll();

            _simulation.LoadLevel(levelSO);

            DominoWorldLayout layout = _simulation.Layout;
            _trackView.BuildTrack(_simulation.Track, layout, _materials);
            _parkingLotView.BuildLot(layout, _simulation.Columns.Count, _simulation.QueueLanes.Count, _colorPalette, _materials);
            _dioramaView.BuildEnvironment(layout, _simulation.QueueLanes.Count, _materials);

            _uiManager.BindLevelInfo(wrapped, total, levelSO.LevelTitle, _clearedLevels);
            _uiManager.UpdateToggleStates(_simulation.SpeedMultiplier, _audioController.IsSoundEnabled(), _audioController.IsHapticsEnabled());

            SyncCarViews();
        }

        // ========================= PRIVATE METHODS =======================

        private void EnsureSceneComponents()
        {
            if (_carsRoot == null)
            {
                GameObject carsObj = new GameObject("CarsContainer");
                carsObj.transform.SetParent(transform, false);
                _carsRoot = carsObj.transform;
            }

            if (_trackView == null) _trackView = GetOrCreateChildComponent<ConveyorTrackView>("ConveyorTrackView");
            if (_parkingLotView == null) _parkingLotView = GetOrCreateChildComponent<ParkingLotView>("ParkingLotView");
            if (_linkRodView == null) _linkRodView = GetOrCreateChildComponent<LinkRodView>("LinkRodView");
            if (_dioramaView == null) _dioramaView = GetOrCreateChildComponent<VenetianDioramaView>("VenetianDioramaView");
            if (_effectsView == null) _effectsView = GetOrCreateChildComponent<CarDominoEffectsView>("CarDominoEffectsView");
            if (_audioController == null) _audioController = FindOrCreateComponent<CarDominoAudioController>("CarDominoAudioController");
            if (_uiManager == null) _uiManager = FindOrCreateComponent<CarDominoUIManager>("CarDominoUIManager");

            _linkRodView.Initialize(_colorPalette, _materials);
            _effectsView.Initialize(_colorPalette, _materials);
        }

        private T GetOrCreateChildComponent<T>(string objName) where T : Component
        {
            T existing = FindObjectOfType<T>();
            if (existing != null)
            {
                return existing;
            }

            GameObject go = new GameObject(objName);
            go.transform.SetParent(transform, false);
            return go.AddComponent<T>();
        }

        private T FindOrCreateComponent<T>(string objName) where T : Component
        {
            T existing = FindObjectOfType<T>();
            if (existing != null)
            {
                return existing;
            }

            GameObject go = new GameObject(objName);
            return go.AddComponent<T>();
        }

        private void ConfigureTopDownCamera()
        {
            mainCamera.orthographic = false;
            mainCamera.fieldOfView = 42f;
            mainCamera.transform.position = new Vector3(0f, 22.8f, -6.2f);
            mainCamera.transform.LookAt(new Vector3(0f, 0f, -0.55f), Vector3.up);
            mainCamera.backgroundColor = new Color(0.11f, 0.13f, 0.25f);
            mainCamera.clearFlags = CameraClearFlags.SolidColor;
        }

        private void HandlePointerInput()
        {
            if (_simulation.Status != GamePlayStatus.Playing || mainCamera == null)
            {
                return;
            }

            bool pressed = false;
            Vector2 screenPos = Vector2.zero;
            int pointerId = -1;

            if (Input.touchCount > 0)
            {
                Touch touch = Input.GetTouch(0);
                if (touch.phase == TouchPhase.Began)
                {
                    pressed = true;
                    screenPos = touch.position;
                    pointerId = touch.fingerId;
                }
            }
            else if (Input.GetMouseButtonDown(0))
            {
                pressed = true;
                screenPos = Input.mousePosition;
            }

            if (!pressed)
            {
                return;
            }

            if (EventSystem.current != null && (pointerId >= 0
                ? EventSystem.current.IsPointerOverGameObject(pointerId)
                : EventSystem.current.IsPointerOverGameObject()))
            {
                return;
            }

            Ray ray = mainCamera.ScreenPointToRay(screenPos);
            Plane groundPlane = new Plane(Vector3.up, Vector3.zero);
            if (!groundPlane.Raycast(ray, out float enter))
            {
                return;
            }

            Vector3 hitPoint = ray.GetPoint(enter);
            DominoWorldLayout layout = _simulation.Layout;

            if (hitPoint.z <= layout.QueueTopZ + layout.QueueCarLength * 0.9f)
            {
                int laneIdx = _simulation.GetNearestLaunchableOrTappedLane(hitPoint.x);
                if (laneIdx != -1)
                {
                    _simulation.LaunchFromLane(laneIdx);
                }
            }
        }

        private void SyncCarViews()
        {
            _seenIdsThisFrame.Clear();
            DominoWorldLayout layout = _simulation.Layout;
            float time = Time.time;

            // 1. Parking Columns (car faces DOWN = Vector3.back)
            for (int c = 0; c < _simulation.Columns.Count; c++)
            {
                SimColumn col = _simulation.Columns[c];
                for (int r = 0; r < col.Cars.Count; r++)
                {
                    SimParkedCar car = col.Cars[r];
                    _seenIdsThisFrame.Add(car.Id);
                    CarUnit unit = GetOrSpawnCarView(car.Id);
                    unit.transform.position = new Vector3(col.X, 0f, car.Z);
                    unit.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
                    bool isFrontLine = r == col.Cars.Count - 1;
                    unit.ConfigureState(
                        car.Id,
                        car.Color,
                        car.IsMystery,
                        isFrontLine,
                        false,
                        layout.CarWidth * car.Scale,
                        layout.CarLength * car.Scale,
                        car.RevealFlash,
                        time);
                }
            }

            // 2. Exiting Cars (zooming downward off-screen)
            for (int i = 0; i < _simulation.ExitingCars.Count; i++)
            {
                SimExitingCar ec = _simulation.ExitingCars[i];
                _seenIdsThisFrame.Add(ec.Id);
                CarUnit unit = GetOrSpawnCarView(ec.Id);
                unit.transform.position = ec.Position;
                unit.transform.rotation = Quaternion.LookRotation(Vector3.back, Vector3.up);
                unit.ConfigureState(
                    ec.Id,
                    ec.Color,
                    false,
                    true,
                    false,
                    layout.CarWidth,
                    layout.CarLength,
                    0f,
                    time);
            }

            // 3. Bottom Launch Queue Lanes (car faces UP = Vector3.forward)
            for (int l = 0; l < _simulation.QueueLanes.Count; l++)
            {
                SimQueueLane lane = _simulation.QueueLanes[l];
                bool canLaunch = _simulation.Status == GamePlayStatus.Playing
                    && _simulation.CanLaunchGroup(l, out _, out _);

                for (int r = lane.Cars.Count - 1; r >= 0; r--)
                {
                    SimQueueCar car = lane.Cars[r];
                    _seenIdsThisFrame.Add(car.Id);
                    CarUnit unit = GetOrSpawnCarView(car.Id);
                    float shakeX = car.ShakeTimer > 0f ? Mathf.Sin(car.ShakeTimer * 55f) * 0.12f : 0f;
                    unit.transform.position = new Vector3(lane.X + shakeX, 0f, car.Z);
                    unit.transform.rotation = Quaternion.LookRotation(Vector3.forward, Vector3.up);
                    unit.ConfigureState(
                        car.Id,
                        car.Color,
                        car.IsMystery,
                        r == 0,
                        r == 0 && canLaunch,
                        layout.QueueCarWidth,
                        layout.QueueCarLength,
                        0f,
                        time);
                }
            }

            // 4. Track Cars (in transit)
            for (int i = 0; i < _simulation.TrackCars.Count; i++)
            {
                SimTrackCar tc = _simulation.TrackCars[i];
                if (tc.Phase == CarTransitPhase.Launching && tc.T < 0f)
                {
                    continue;
                }

                _seenIdsThisFrame.Add(tc.Id);
                CarUnit unit = GetOrSpawnCarView(tc.Id);
                unit.transform.position = tc.Position + new Vector3(0f, 0.08f, 0f);
                Vector3 fwd = tc.Forward.sqrMagnitude > 0.001f ? tc.Forward : Vector3.forward;
                unit.transform.rotation = Quaternion.LookRotation(fwd, Vector3.up);
                unit.ConfigureState(
                    tc.Id,
                    tc.Color,
                    tc.IsMystery,
                    true,
                    false,
                    layout.CarWidth * 1.02f,
                    layout.CarLength * 1.02f,
                    tc.RevealFlash,
                    time);
            }

            // Recycle unused CarUnits
            List<int> toRecycle = null;
            foreach (int id in _activeCarViews.Keys)
            {
                if (!_seenIdsThisFrame.Contains(id))
                {
                    if (toRecycle == null) toRecycle = new List<int>();
                    toRecycle.Add(id);
                }
            }

            if (toRecycle != null)
            {
                for (int i = 0; i < toRecycle.Count; i++)
                {
                    int id = toRecycle[i];
                    CarUnit unit = _activeCarViews[id];
                    _activeCarViews.Remove(id);
                    unit.gameObject.SetActive(false);
                    _carPool.Push(unit);
                }
            }

            // Sync elastic link rods
            _linkRodView.SyncLinks(_simulation.QueueLanes);
        }

        private CarUnit GetOrSpawnCarView(int carId)
        {
            if (_activeCarViews.TryGetValue(carId, out CarUnit existing))
            {
                return existing;
            }

            CarUnit unit;
            if (_carPool.Count > 0)
            {
                unit = _carPool.Pop();
                unit.gameObject.SetActive(true);
            }
            else
            {
                GameObject go = new GameObject($"CarUnit_{carId}");
                go.transform.SetParent(_carsRoot, false);
                unit = go.AddComponent<CarUnit>();
                unit.BuildVisuals(_colorPalette, _materials);
            }

            _activeCarViews[carId] = unit;
            return unit;
        }

        private void ReturnAllCarsToPool()
        {
            foreach (CarUnit unit in _activeCarViews.Values)
            {
                unit.gameObject.SetActive(false);
                _carPool.Push(unit);
            }

            _activeCarViews.Clear();
        }

        private void UpdateTutorialHand()
        {
            int levelIdx = gameplayData != null ? gameplayData.currentLevelNumber : 0;
            bool show = levelIdx == 0
                && !_simulation.TutorialDone
                && _simulation.Status == GamePlayStatus.Playing
                && _simulation.QueueLanes.Count > 0;

            if (!show)
            {
                _effectsView.UpdateTutorialHand(false, Vector3.zero, Time.time);
                return;
            }

            SimQueueLane lane = _simulation.QueueLanes.Count > 1 && _simulation.QueueLanes[1].Cars.Count > 0
                ? _simulation.QueueLanes[1]
                : _simulation.QueueLanes[0];

            if (lane.Cars.Count == 0)
            {
                _effectsView.UpdateTutorialHand(false, Vector3.zero, Time.time);
                return;
            }

            Vector3 targetPos = new Vector3(lane.X, 0f, lane.Cars[0].Z);
            _effectsView.UpdateTutorialHand(true, targetPos, Time.time);
        }

        private void UpdateCameraShake(float rawDt)
        {
            if (mainCamera == null)
            {
                return;
            }

            if (_shakeTimer > 0f)
            {
                _shakeTimer = Mathf.Max(0f, _shakeTimer - rawDt * 1.4f);
                float mag = _shakeTimer * 0.35f;
                mainCamera.transform.position = _baseCameraPos + new Vector3(Random.Range(-mag, mag), 0f, Random.Range(-mag, mag));
            }
            else
            {
                mainCamera.transform.position = _baseCameraPos;
            }
        }

        private void SubscribeSimulationEvents()
        {
            _simulation.OnLaunched += HandleLaunched;
            _simulation.OnPoppedOut += HandlePoppedOut;
            _simulation.OnMysteryRevealed += HandleMysteryRevealed;
            _simulation.OnCarEnteredColumn += HandleCarEnteredColumn;
            _simulation.OnColumnCleared += HandleColumnCleared;
            _simulation.OnLaunchBlocked += HandleLaunchBlocked;
            _simulation.OnLaunchRipple += HandleLaunchRipple;
            _simulation.OnExhaustPuff += HandleExhaustPuff;
            _simulation.OnProgressUpdated += HandleProgressUpdated;
            _simulation.OnGameWon += HandleGameWon;
            _simulation.OnGameLost += HandleGameLost;
        }

        private void UnsubscribeSimulationEvents()
        {
            _simulation.OnLaunched -= HandleLaunched;
            _simulation.OnPoppedOut -= HandlePoppedOut;
            _simulation.OnMysteryRevealed -= HandleMysteryRevealed;
            _simulation.OnCarEnteredColumn -= HandleCarEnteredColumn;
            _simulation.OnColumnCleared -= HandleColumnCleared;
            _simulation.OnLaunchBlocked -= HandleLaunchBlocked;
            _simulation.OnLaunchRipple -= HandleLaunchRipple;
            _simulation.OnExhaustPuff -= HandleExhaustPuff;
            _simulation.OnProgressUpdated -= HandleProgressUpdated;
            _simulation.OnGameWon -= HandleGameWon;
            _simulation.OnGameLost -= HandleGameLost;
        }

        private void SubscribeUiEvents()
        {
            _uiManager.OnRestartClicked += HandleUiRestart;
            _uiManager.OnSpeedToggleClicked += HandleUiSpeedToggle;
            _uiManager.OnSoundToggleClicked += HandleUiSoundToggle;
            _uiManager.OnHapticsToggleClicked += HandleUiHapticsToggle;
            _uiManager.OnNextLevelClicked += HandleUiNextLevel;
            _uiManager.OnSelectLevelClicked += HandleUiSelectLevel;
        }

        private void UnsubscribeUiEvents()
        {
            if (_uiManager == null) return;
            _uiManager.OnRestartClicked -= HandleUiRestart;
            _uiManager.OnSpeedToggleClicked -= HandleUiSpeedToggle;
            _uiManager.OnSoundToggleClicked -= HandleUiSoundToggle;
            _uiManager.OnHapticsToggleClicked -= HandleUiHapticsToggle;
            _uiManager.OnNextLevelClicked -= HandleUiNextLevel;
            _uiManager.OnSelectLevelClicked -= HandleUiSelectLevel;
        }

        private void HandleLaunched(bool isLinked)
        {
            _audioController.PlayTapLaunch(isLinked);
            _trackView.TriggerBadgeBounce(0.85f);
        }

        private void HandlePoppedOut(SimTrackCar tc)
        {
            _audioController.PlayPopOut();
            _trackView.TriggerBadgeBounce(0.7f);
        }

        private void HandleMysteryRevealed(SimTrackCar tc)
        {
            _audioController.PlayMysteryReveal();
            Color topCol = _colorPalette.GetSwatch(tc.Color).TopHighlight;
            _effectsView.SpawnConfetti(tc.Position, 12, tc.Color);
            _effectsView.SpawnRipple(tc.Position, 0.5f, 1.8f, topCol);
        }

        private void HandleCarEnteredColumn(int comboCount)
        {
            _audioController.PlayCarEnter(comboCount);
        }

        private void HandleColumnCleared(int colIdx, CarColorType color, int comboCount, Vector3 centerPos)
        {
            _audioController.PlayLaneClear(comboCount);
            _shakeTimer = 0.24f;
            _effectsView.SpawnConfetti(centerPos, 22, color);

            string[] praises = { "NICE!", "SUPER!", "COMBO!", "AMAZING!", "PERFECT!" };
            string msg = comboCount >= 3
                ? $"CHAIN x{comboCount}!"
                : praises[Mathf.Min(comboCount, praises.Length - 1)];

            _effectsView.SpawnFloatingText(centerPos, msg, _colorPalette.GetSwatch(color).TopHighlight);
        }

        private void HandleLaunchBlocked(bool isTrackFull)
        {
            _audioController.PlayBlockedTap();
            _shakeTimer = 0.16f;
            if (isTrackFull)
            {
                _trackView.TriggerBadgeBounce(1f);
            }
        }

        private void HandleLaunchRipple(Vector3 pos, Vector3 unused)
        {
            _effectsView.SpawnRipple(pos, 0.45f, 1.45f, Color.white);
        }

        private void HandleExhaustPuff(Vector3 pos, Vector3 fwd)
        {
            _effectsView.SpawnExhaustPuff(pos, fwd);
        }

        private void HandleProgressUpdated(float normalized)
        {
            _uiManager.SetProgress(normalized);
        }

        private void HandleGameWon()
        {
            int currentIdx = gameplayData != null ? GetModedLevelNumber() : 0;
            _clearedLevels.Add(currentIdx);
            _audioController.PlayWin();
            _effectsView.SpawnConfetti(new Vector3(-2.4f, 0.5f, 2.2f), 26);
            _effectsView.SpawnConfetti(new Vector3(2.4f, 0.5f, 2.2f), 26);

            if (!_modalScheduled)
            {
                _modalScheduled = true;
                StartCoroutine(ShowWinModalDelayed(currentIdx));
            }
        }

        private void HandleGameLost()
        {
            _audioController.PlayLose();
            _uiManager.ShowLoseModal();
        }

        private IEnumerator ShowWinModalDelayed(int levelIndex)
        {
            yield return new WaitForSecondsRealtime(0.52f);
            if (_simulation.Status == GamePlayStatus.Won)
            {
                _uiManager.ShowWinModal(levelIndex, rtLevelSOHolder.levels.Count);
            }
        }

        private void HandleUiRestart()
        {
            int currentIdx = gameplayData != null ? GetModedLevelNumber() : 0;
            LoadLevelByIndex(currentIdx);
        }

        private void HandleUiSpeedToggle()
        {
            _simulation.SpeedMultiplier = _simulation.SpeedMultiplier > 1.05f ? 1f : 1.5f;
            _uiManager.UpdateToggleStates(_simulation.SpeedMultiplier, _audioController.IsSoundEnabled(), _audioController.IsHapticsEnabled());
        }

        private void HandleUiSoundToggle()
        {
            _audioController.SetSoundEnabled(!_audioController.IsSoundEnabled());
            _uiManager.UpdateToggleStates(_simulation.SpeedMultiplier, _audioController.IsSoundEnabled(), _audioController.IsHapticsEnabled());
        }

        private void HandleUiHapticsToggle()
        {
            _audioController.SetHapticsEnabled(!_audioController.IsHapticsEnabled());
            _uiManager.UpdateToggleStates(_simulation.SpeedMultiplier, _audioController.IsSoundEnabled(), _audioController.IsHapticsEnabled());
        }

        private void HandleUiNextLevel()
        {
            int currentIdx = gameplayData != null ? GetModedLevelNumber() : 0;
            LoadLevelByIndex(currentIdx + 1);
        }

        private void HandleUiSelectLevel(int index)
        {
            LoadLevelByIndex(index);
        }
    }
}
