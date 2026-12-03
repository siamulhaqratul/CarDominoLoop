using System;
using System.Collections.Generic;
using UnityEngine;

namespace CarDominoLoop
{
    public enum CarTransitPhase
    {
        Launching = 0,
        Popping = 1,
        Looping = 2,
        Entering = 3
    }

    public enum GamePlayStatus
    {
        Playing = 0,
        Won = 1,
        Lost = 2
    }

    public enum BoosterType
    {
        None = 0,
        AnyQueue = 1,
        AddSlot = 2,
        EjectCol = 3
    }

    public struct DominoWorldLayout
    {
        public float RoadCenterX;
        public float RoadCenterZ;
        public float RoadWidth;
        public float RoadHeight;
        public float RoadRadius;
        public float RoadThickness;
        public float LotLeft;
        public float LotTopZ;
        public float LotWidth;
        public float LotHeight;
        public float ColSpacing;
        public float CarWidth;
        public float CarLength;
        public float RowStep;
        public float ColTopZ;
        public float QueueTopZ;
        public float QueueSpacing;
        public float QueueCarWidth;
        public float QueueCarLength;
        public float QueueRowStep;
        public int MaxQueueDepth;
        public float MinTrackGap;
        public Vector3 BadgePosition;
    }

    public class SimParkedCar
    {
        public int Id;
        public CarColorType Color;
        public bool IsMystery;
        public float RevealFlash;
        public float Z;
        public float TargetZ;
        public float Scale = 1f;
    }

    public class SimColumn
    {
        public float X;
        public float HighlightAlpha;
        public CarColorType HighlightColor;
        public bool IsTargeted;
        public CarColorType TargetedColor;
        public CarColorType? ShutterColor;
        public float ShutterProgress;
        public readonly List<SimParkedCar> Cars = new List<SimParkedCar>();

        public bool HasShutter => ShutterColor.HasValue;
    }

    public class SimQueueCar
    {
        public int Id;
        public CarColorType Color;
        public bool IsMystery;
        public float Z;
        public float TargetZ;
        public float ShakeTimer;
        public float HoldTimer;
        public int LinkGroupId = -1;
    }

    public class SimQueueLane
    {
        public float X;
        public readonly List<SimQueueCar> Cars = new List<SimQueueCar>();
    }

    public class SimTrackCar
    {
        public int Id;
        public CarColorType Color;
        public bool IsMystery;
        public float RevealFlash;
        public CarTransitPhase Phase;
        public float T;
        public Vector3 StartPos;
        public Vector3 EndPos;
        public Vector3 StartForward = Vector3.forward;
        public Vector3 EndForward = Vector3.right;
        public Vector3 Position;
        public Vector3 Forward;
        public float S;
        public float PrevS;
        public float TargetS;
        public float Speed;
        public int TargetCol = -1;
        public float PuffTimer;
        public float LaunchDelay;
        public int LaunchLinkGroupId = -1;
        public int SourceLane = -1;
        public bool IsAirLifted;
        public float ColumnWaitTimer;
        public int BlockedColumnIdx = -1;
    }

    public class SimExitingCar
    {
        public int Id;
        public CarColorType Color;
        public Vector3 Position;
        public float VelocityZ;
        public float Alpha = 1f;
    }

    public struct QueueMemberRef
    {
        public int LaneIndex;
        public int RowIndex;
        public SimQueueCar Car;
    }

    public class CarDominoSimulation
    {
        // =========================== CONSTANTS ===========================

        public const float BASE_TRACK_SPEED = 5.84f;
        private const int MAX_COLUMN_CAPACITY = 5;
        private const float TRACK_CAPACITY_SPACING_FILL = 0.85f;
        private const float LAUNCH_RATE = 3.8f;
        private const float POP_RATE = 4.5f;
        private const float ENTER_RATE = 4.2f;
        private const float MERGE_TURN_LEAD = 0.70f;
        private const float ENTER_TURN_LEAD = 0.45f;
        private const float TRAFFIC_JAM_DURATION = 2.2f;
        private const float CONTINUE_GRACE_SECONDS = 4f;
        private const float LINK_LAUNCH_STAGGER = 0.27f;
        private const float LAUNCH_LANE_RELEASE_T = 0.2f;
        private const float LANE_HOLD_SECONDS = 0.05f;
        private const float MERGE_START_T = 0.0001f;
        private const float SETTLE_SCALE = 1.05f;
        private const float MERGE_AHEAD_FACTOR = 1.05f;
        private const float COLUMN_SHIFT_SPEED = 8f;
        private const float FOLLOW_STOP_GAP_FACTOR = 1.28f;
        private const float ENTERING_OCCUPY_T = 0.6f;
        private const float MIN_TRACK_GAP_FACTOR = 1.38f;
        private const float MIN_TRACK_GAP = 1.6f;
        private const float MAX_COLUMN_WAIT_SECONDS = 1.5f;
        private const float COMBO_WINDOW = 1.6f;
        private const float PUFF_INTERVAL = 0.075f;
        private const float AUTO_FAST_FORWARD_MULT = 1.5f;
        private const int MAX_EXPANDED_TRACK = 7;
        private const int STARTING_BOOSTER_CHARGES = 2;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private readonly List<SimColumn> _columns = new List<SimColumn>();
        private readonly List<SimQueueLane> _queueLanes = new List<SimQueueLane>();
        private readonly List<SimTrackCar> _trackCars = new List<SimTrackCar>();
        private readonly List<QueueMemberRef> _launchMembersBuffer = new List<QueueMemberRef>();
        private readonly List<SimExitingCar> _exitingCars = new List<SimExitingCar>();

        private RoundedLoopTrack _track;
        private DominoWorldLayout _layout;
        private GamePlayStatus _status = GamePlayStatus.Playing;
        private int _levelNumber = 1;
        private int _maxTrackCapacity = 5;
        private int _nextCarId = 1;
        private int _totalInitialCars = 1;
        private int _clearedCarsCount;
        private int _comboCount;
        private float _comboTimer;
        private float _jamTimer;
        private float _speedMultiplier = 1f;
        private bool _tutorialDone;
        private BoosterType _activeBooster = BoosterType.None;
        private int _airLiftCharges = STARTING_BOOSTER_CHARGES;
        private int _addSlotCharges = STARTING_BOOSTER_CHARGES;
        private int _ejectCharges = STARTING_BOOSTER_CHARGES;

        // =========================== PROPERTIES ==========================

        public IReadOnlyList<SimColumn> Columns => _columns;
        public IReadOnlyList<SimQueueLane> QueueLanes => _queueLanes;
        public IReadOnlyList<SimTrackCar> TrackCars => _trackCars;
        public IReadOnlyList<SimExitingCar> ExitingCars => _exitingCars;
        public RoundedLoopTrack Track => _track;
        public DominoWorldLayout Layout => _layout;
        public GamePlayStatus Status => _status;
        public int LevelNumber => _levelNumber;
        public int MaxTrackCapacity => _maxTrackCapacity;
        public float CapacityTrackOffset => _track != null
            ? Mathf.Max(_layout.MinTrackGap, (_track.TotalLength / Mathf.Max(1, _maxTrackCapacity)) * TRACK_CAPACITY_SPACING_FILL)
            : _layout.MinTrackGap;
        public int TotalInitialCars => _totalInitialCars;
        public int ClearedCarsCount => _clearedCarsCount;
        public int ColumnCapacity => MAX_COLUMN_CAPACITY;
        public int ComboCount => _comboCount;
        public float ProgressNormalized => _totalInitialCars > 0 ? Mathf.Clamp01((float)_clearedCarsCount / _totalInitialCars) : 0f;
        public float SpeedMultiplier => _speedMultiplier;
        public bool IsTrackPaused => false;
        public float JamTimer => _jamTimer;
        public bool TutorialDone => _tutorialDone;
        public BoosterType ActiveBooster => _activeBooster;
        public int AirLiftCharges => _airLiftCharges;
        public int AddSlotCharges => _addSlotCharges;
        public int EjectCharges => _ejectCharges;

        // ============================ EVENTS =============================

        public event Action<bool> OnLaunched;
        public event Action<SimTrackCar> OnPoppedOut;
        public event Action<SimTrackCar> OnMysteryRevealed;
        public event Action<int> OnCarEnteredColumn;
        public event Action<int, CarColorType, int, Vector3> OnColumnCleared;
        public event Action<int, CarColorType, Vector3> OnShutterUnlocked;
        public event Action<bool> OnLaunchBlocked;
        public event Action<Vector3, Vector3> OnLaunchRipple;
        public event Action<Vector3, Vector3> OnExhaustPuff;
        public event Action<float> OnProgressUpdated;
        public event Action OnBadgeChanged;
        public event Action OnBoosterStateChanged;
        public event Action<int> OnSlotExpanded;
        public event Action<Vector3, CarColorType> OnAirLifted;
        public event Action<Vector3, CarColorType> OnColumnEjected;
        public event Action OnGameWon;
        public event Action OnGameLost;

        // ========================= PUBLIC METHODS ========================

        public void LoadLevel(CarDominoLevelSO levelData)
        {
            _columns.Clear();
            _queueLanes.Clear();
            _trackCars.Clear();
            _exitingCars.Clear();

            _status = GamePlayStatus.Playing;
            _levelNumber = Mathf.Max(1, levelData.LevelNumber);
            _maxTrackCapacity = levelData.MaxTrackCapacity;
            _nextCarId = 1;
            _clearedCarsCount = 0;
            _comboCount = 0;
            _comboTimer = 0f;
            _jamTimer = 0f;
            _speedMultiplier = 1f;
            _tutorialDone = false;
            _activeBooster = BoosterType.None;
            _airLiftCharges = STARTING_BOOSTER_CHARGES;
            _addSlotCharges = STARTING_BOOSTER_CHARGES;
            _ejectCharges = STARTING_BOOSTER_CHARGES;

            int maxQueueDepth = 1;
            for (int laneIdx = 0; laneIdx < levelData.QueueLanes.Count; laneIdx++)
            {
                maxQueueDepth = Mathf.Max(maxQueueDepth, levelData.QueueLanes[laneIdx].Cars.Count);
            }

            ComputeLayout(levelData.Columns.Count, levelData.QueueLanes.Count, maxQueueDepth);

            Dictionary<int, CarColorType> shutterMap = new Dictionary<int, CarColorType>();
            if (levelData.Shutters != null)
            {
                for (int i = 0; i < levelData.Shutters.Count; i++)
                {
                    shutterMap[levelData.Shutters[i].ColumnIndex] = levelData.Shutters[i].UnlockColor;
                }
            }

            HashSet<long> mysteryColSet = new HashSet<long>();
            for (int i = 0; i < levelData.MysteryColumns.Count; i++)
            {
                CarGridCoordinate c = levelData.MysteryColumns[i];
                mysteryColSet.Add(PackCoord(c.LaneIndex, c.RowIndex));
            }

            int totalCars = 0;
            for (int colIdx = 0; colIdx < levelData.Columns.Count; colIdx++)
            {
                IReadOnlyList<CarColorType> colColors = levelData.Columns[colIdx].Cars;
                totalCars += colColors.Count;
                bool hasShutter = shutterMap.TryGetValue(colIdx, out CarColorType shutterCol);
                SimColumn col = new SimColumn
                {
                    X = _layout.LotLeft + _layout.ColSpacing * (colIdx + 0.5f),
                    ShutterColor = hasShutter ? shutterCol : (CarColorType?)null,
                    ShutterProgress = hasShutter ? 1f : 0f
                };

                for (int rowIdx = 0; rowIdx < colColors.Count; rowIdx++)
                {
                    float z = _layout.ColTopZ - rowIdx * _layout.RowStep;
                    col.Cars.Add(new SimParkedCar
                    {
                        Id = _nextCarId++,
                        Color = colColors[rowIdx],
                        IsMystery = mysteryColSet.Contains(PackCoord(colIdx, rowIdx)),
                        Z = z,
                        TargetZ = z,
                        Scale = 1f
                    });
                }

                _columns.Add(col);
            }

            HashSet<long> mysteryQueueSet = new HashSet<long>();
            for (int i = 0; i < levelData.MysteryQueue.Count; i++)
            {
                CarGridCoordinate q = levelData.MysteryQueue[i];
                mysteryQueueSet.Add(PackCoord(q.LaneIndex, q.RowIndex));
            }

            float totalQueueWidth = _layout.QueueSpacing * levelData.QueueLanes.Count;
            float queueStartX = -totalQueueWidth * 0.5f;

            for (int laneIdx = 0; laneIdx < levelData.QueueLanes.Count; laneIdx++)
            {
                IReadOnlyList<CarColorType> laneColors = levelData.QueueLanes[laneIdx].Cars;
                totalCars += laneColors.Count;
                SimQueueLane lane = new SimQueueLane
                {
                    X = queueStartX + _layout.QueueSpacing * (laneIdx + 0.5f)
                };

                for (int rowIdx = 0; rowIdx < laneColors.Count; rowIdx++)
                {
                    float z = _layout.QueueTopZ - rowIdx * _layout.QueueRowStep;
                    lane.Cars.Add(new SimQueueCar
                    {
                        Id = _nextCarId++,
                        Color = laneColors[rowIdx],
                        IsMystery = mysteryQueueSet.Contains(PackCoord(laneIdx, rowIdx)),
                        Z = z,
                        TargetZ = z,
                        LinkGroupId = -1
                    });
                }

                _queueLanes.Add(lane);
            }

            int nextGroupId = 1;
            for (int pairIdx = 0; pairIdx < levelData.Links.Count; pairIdx++)
            {
                CarLinkPair pair = levelData.Links[pairIdx];
                MergeLinkGroup(pair.LaneA, pair.RowA, pair.LaneB, pair.RowB, ref nextGroupId);
            }

            _totalInitialCars = Mathf.Max(1, totalCars);
            OnProgressUpdated?.Invoke(0f);
            OnBadgeChanged?.Invoke();
            OnBoosterStateChanged?.Invoke();
        }

        public bool IsBoosterUnlocked(BoosterType booster)
        {
            return _levelNumber >= BoosterConfigSO.GetUnlockLevel(booster);
        }

        public bool IsAnyBoosterUnlocked()
        {
            return IsBoosterUnlocked(BoosterType.AnyQueue)
                || IsBoosterUnlocked(BoosterType.AddSlot)
                || IsBoosterUnlocked(BoosterType.EjectCol);
        }

        public int GetBoosterCharges(BoosterType booster)
        {
            switch (booster)
            {
                case BoosterType.AnyQueue:
                    return _airLiftCharges;
                case BoosterType.AddSlot:
                    return _addSlotCharges;
                case BoosterType.EjectCol:
                    return _ejectCharges;
                default:
                    return 0;
            }
        }

        public bool ContinueAfterJam(BoosterType bonusBooster)
        {
            if (_status != GamePlayStatus.Lost)
            {
                return false;
            }

            AddBoosterCharge(bonusBooster);
            _status = GamePlayStatus.Playing;
            _jamTimer = -CONTINUE_GRACE_SECONDS;
            _activeBooster = BoosterType.None;
            OnBadgeChanged?.Invoke();
            OnBoosterStateChanged?.Invoke();
            return true;
        }

        public void CancelActiveBooster()
        {
            if (_activeBooster != BoosterType.None)
            {
                _activeBooster = BoosterType.None;
                OnBoosterStateChanged?.Invoke();
            }
        }

        public bool ActivateBooster(BoosterType mode)
        {
            if (_status != GamePlayStatus.Playing || !IsBoosterUnlocked(mode))
            {
                OnLaunchBlocked?.Invoke(false);
                return false;
            }

            if (_activeBooster == mode)
            {
                _activeBooster = BoosterType.None;
                OnBoosterStateChanged?.Invoke();
                return true;
            }

            if (mode == BoosterType.AddSlot)
            {
                if (_addSlotCharges <= 0 || _maxTrackCapacity >= MAX_EXPANDED_TRACK)
                {
                    OnLaunchBlocked?.Invoke(false);
                    return false;
                }

                _addSlotCharges--;
                _maxTrackCapacity++;
                _jamTimer = 0f;
                _activeBooster = BoosterType.None;
                OnSlotExpanded?.Invoke(_maxTrackCapacity);
                OnBadgeChanged?.Invoke();
                OnBoosterStateChanged?.Invoke();
                return true;
            }

            if (mode == BoosterType.AnyQueue)
            {
                if (_airLiftCharges <= 0 || IsQueueEmpty() || _trackCars.Count >= _maxTrackCapacity)
                {
                    OnLaunchBlocked?.Invoke(_trackCars.Count >= _maxTrackCapacity);
                    return false;
                }

                _activeBooster = BoosterType.AnyQueue;
                OnBoosterStateChanged?.Invoke();
                return true;
            }

            if (mode == BoosterType.EjectCol)
            {
                if (_ejectCharges <= 0 || !HasOpenNonEmptyColumn() || _trackCars.Count >= _maxTrackCapacity)
                {
                    OnLaunchBlocked?.Invoke(_trackCars.Count >= _maxTrackCapacity);
                    return false;
                }

                _activeBooster = BoosterType.EjectCol;
                OnBoosterStateChanged?.Invoke();
                return true;
            }

            return false;
        }

        public bool ExecuteAirLiftQueueCar(int laneIdx, int rowIdx)
        {
            if (_status != GamePlayStatus.Playing || laneIdx < 0 || laneIdx >= _queueLanes.Count)
            {
                return false;
            }

            SimQueueLane lane = _queueLanes[laneIdx];
            if (rowIdx < 0 || rowIdx >= lane.Cars.Count)
            {
                return false;
            }

            if (_trackCars.Count >= _maxTrackCapacity || _airLiftCharges <= 0)
            {
                _activeBooster = BoosterType.None;
                OnBoosterStateChanged?.Invoke();
                OnLaunchBlocked?.Invoke(_trackCars.Count >= _maxTrackCapacity);
                return false;
            }

            SimQueueCar car = lane.Cars[rowIdx];
            lane.Cars.RemoveAt(rowIdx);

            if (car.LinkGroupId != -1)
            {
                int remaining = 0;
                SimQueueCar lonePartner = null;
                for (int l = 0; l < _queueLanes.Count; l++)
                {
                    List<SimQueueCar> cars = _queueLanes[l].Cars;
                    for (int r = 0; r < cars.Count; r++)
                    {
                        if (cars[r].LinkGroupId == car.LinkGroupId)
                        {
                            remaining++;
                            lonePartner = cars[r];
                        }
                    }
                }

                if (remaining == 1 && lonePartner != null)
                {
                    lonePartner.LinkGroupId = -1;
                }
            }

            for (int r = 0; r < lane.Cars.Count; r++)
            {
                lane.Cars[r].TargetZ = _layout.QueueTopZ - r * _layout.QueueRowStep;
                if (r >= rowIdx)
                {
                    lane.Cars[r].HoldTimer = Mathf.Max(lane.Cars[r].HoldTimer, LANE_HOLD_SECONDS);
                }
            }

            _airLiftCharges--;
            _activeBooster = BoosterType.None;
            _tutorialDone = true;

            Vector3 startPos = new Vector3(lane.X, 0f, car.Z);
            float mergeS = (_track.GetBottomSForX(lane.X) + MERGE_TURN_LEAD) % _track.TotalLength;
            _track.Sample(mergeS, out Vector3 entryPos, out Vector3 entryFwd);

            _trackCars.Add(new SimTrackCar
            {
                Id = car.Id,
                Color = car.Color,
                IsMystery = car.IsMystery,
                RevealFlash = 0f,
                Phase = CarTransitPhase.Launching,
                T = 0f,
                StartPos = startPos,
                EndPos = entryPos,
                StartForward = Vector3.forward,
                EndForward = entryFwd,
                TargetS = mergeS,
                Position = startPos,
                Forward = Vector3.forward,
                S = mergeS,
                PrevS = mergeS,
                Speed = BASE_TRACK_SPEED,
                TargetCol = -1,
                PuffTimer = 0f,
                SourceLane = laneIdx,
                IsAirLifted = true
            });

            OnAirLifted?.Invoke(startPos, car.Color);
            OnBadgeChanged?.Invoke();
            OnBoosterStateChanged?.Invoke();
            return true;
        }

        public bool ExecuteEjectColumnFront(int colIdx)
        {
            if (_status != GamePlayStatus.Playing || colIdx < 0 || colIdx >= _columns.Count)
            {
                return false;
            }

            SimColumn col = _columns[colIdx];
            if (col.Cars.Count == 0 || col.HasShutter)
            {
                return false;
            }

            if (_trackCars.Count >= _maxTrackCapacity || _ejectCharges <= 0)
            {
                _activeBooster = BoosterType.None;
                OnBoosterStateChanged?.Invoke();
                OnLaunchBlocked?.Invoke(_trackCars.Count >= _maxTrackCapacity);
                return false;
            }

            int lastIdx = col.Cars.Count - 1;
            SimParkedCar popped = col.Cars[lastIdx];
            col.Cars.RemoveAt(lastIdx);

            for (int r = 0; r < col.Cars.Count; r++)
            {
                col.Cars[r].TargetZ = _layout.ColTopZ - r * _layout.RowStep;
            }

            _ejectCharges--;
            _activeBooster = BoosterType.None;

            float targetS = _track.GetBottomSForX(col.X);
            _track.Sample(targetS, out Vector3 endPt, out Vector3 endFwd);
            Vector3 startPos = new Vector3(col.X, 0f, popped.Z);

            _trackCars.Add(new SimTrackCar
            {
                Id = popped.Id,
                Color = popped.Color,
                IsMystery = popped.IsMystery,
                RevealFlash = 0f,
                Phase = CarTransitPhase.Popping,
                T = 0f,
                StartPos = startPos,
                EndPos = endPt,
                StartForward = Vector3.back,
                EndForward = endFwd,
                TargetS = targetS,
                Position = startPos,
                Forward = Vector3.back,
                S = targetS,
                PrevS = targetS,
                Speed = BASE_TRACK_SPEED,
                TargetCol = -1,
                PuffTimer = 0f
            });

            OnColumnEjected?.Invoke(startPos, popped.Color);
            OnBadgeChanged?.Invoke();
            OnBoosterStateChanged?.Invoke();
            return true;
        }

        public bool CanLaunchGroup(int laneIndex, out string blockReason, out List<QueueMemberRef> members)
        {
            // Reused buffer: callers must consume the list before the next CanLaunchGroup call
            members = _launchMembersBuffer;
            members.Clear();
            blockReason = string.Empty;

            if (laneIndex < 0 || laneIndex >= _queueLanes.Count)
            {
                blockReason = "invalid";
                return false;
            }

            SimQueueLane lane = _queueLanes[laneIndex];
            if (lane.Cars.Count == 0)
            {
                blockReason = "empty";
                return false;
            }

            SimQueueCar leadCar = lane.Cars[0];
            if (leadCar.LinkGroupId != -1)
            {
                FindLinkGroupMembers(leadCar.LinkGroupId, members);
            }
            else
            {
                members.Add(new QueueMemberRef
                {
                    LaneIndex = laneIndex,
                    RowIndex = 0,
                    Car = leadCar
                });
            }

            for (int i = 0; i < members.Count; i++)
            {
                QueueMemberRef member = members[i];
                SimQueueLane memberLane = _queueLanes[member.LaneIndex];
                for (int checkRow = 0; checkRow < member.RowIndex; checkRow++)
                {
                    SimQueueCar ahead = memberLane.Cars[checkRow];
                    if (ahead == null || ahead.LinkGroupId != leadCar.LinkGroupId)
                    {
                        blockReason = "blocked";
                        return false;
                    }
                }
            }

            if (_trackCars.Count + members.Count > _maxTrackCapacity)
            {
                blockReason = "full";
                return false;
            }

            return true;
        }

        public bool TryLaunchCar(int laneIndex, int rowIndex)
        {
            if (_status != GamePlayStatus.Playing || laneIndex < 0 || laneIndex >= _queueLanes.Count)
            {
                return false;
            }

            SimQueueLane lane = _queueLanes[laneIndex];
            if (rowIndex < 0 || rowIndex >= lane.Cars.Count)
            {
                return false;
            }

            if (rowIndex == 0)
            {
                return LaunchFromLane(laneIndex);
            }

            SimQueueCar tapped = lane.Cars[rowIndex];
            SimQueueCar front = lane.Cars[0];
            if (tapped.LinkGroupId != -1 && tapped.LinkGroupId == front.LinkGroupId)
            {
                return LaunchFromLane(laneIndex);
            }

            if (tapped.LinkGroupId != -1)
            {
                List<QueueMemberRef> groupMembers = new List<QueueMemberRef>();
                FindLinkGroupMembers(tapped.LinkGroupId, groupMembers);
                for (int i = 0; i < groupMembers.Count; i++)
                {
                    groupMembers[i].Car.ShakeTimer = 0.32f;
                }
            }
            else
            {
                tapped.ShakeTimer = 0.32f;
            }

            OnLaunchBlocked?.Invoke(false);
            return false;
        }

        public bool LaunchFromLane(int laneIndex)
        {
            if (_status != GamePlayStatus.Playing)
            {
                return false;
            }

            if (laneIndex < 0 || laneIndex >= _queueLanes.Count || _queueLanes[laneIndex].Cars.Count == 0)
            {
                return false;
            }

            if (!CanLaunchGroup(laneIndex, out string reason, out List<QueueMemberRef> members))
            {
                for (int i = 0; i < members.Count; i++)
                {
                    members[i].Car.ShakeTimer = 0.32f;
                }

                OnLaunchBlocked?.Invoke(reason == "full");
                return false;
            }

            _tutorialDone = true;
            members = new List<QueueMemberRef>(members);
            members.Sort((a, b) =>
            {
                int rowCmp = a.RowIndex.CompareTo(b.RowIndex);
                return rowCmp != 0 ? rowCmp : b.LaneIndex.CompareTo(a.LaneIndex);
            });

            bool isLinked = members.Count > 1;
            int launchGroupId = isLinked ? members[0].Car.LinkGroupId : -1;

            List<QueueMemberRef> removalOrder = new List<QueueMemberRef>(members);
            removalOrder.Sort((a, b) =>
            {
                int laneCmp = b.LaneIndex.CompareTo(a.LaneIndex);
                return laneCmp != 0 ? laneCmp : b.RowIndex.CompareTo(a.RowIndex);
            });

            Dictionary<int, float> memberDelayByCarId = new Dictionary<int, float>(members.Count);
            for (int idx = 0; idx < members.Count; idx++)
            {
                memberDelayByCarId[members[idx].Car.Id] = idx * LINK_LAUNCH_STAGGER;
            }

            for (int i = 0; i < removalOrder.Count; i++)
            {
                QueueMemberRef m = removalOrder[i];
                SimQueueLane lObj = _queueLanes[m.LaneIndex];
                float hold = memberDelayByCarId.TryGetValue(m.Car.Id, out float d) ? d : 0f;
                lObj.Cars.RemoveAt(m.RowIndex);
                for (int r = 0; r < lObj.Cars.Count; r++)
                {
                    lObj.Cars[r].TargetZ = _layout.QueueTopZ - r * _layout.QueueRowStep;
                    if (r >= m.RowIndex)
                    {
                        lObj.Cars[r].HoldTimer = Mathf.Max(lObj.Cars[r].HoldTimer, Mathf.Max(hold, LANE_HOLD_SECONDS));
                    }
                }
            }

            for (int idx = 0; idx < members.Count; idx++)
            {
                QueueMemberRef m = members[idx];
                float startX = _queueLanes[m.LaneIndex].X;
                float startZ = m.Car.Z;
                Vector3 startPos = new Vector3(startX, 0f, startZ);
                float mergeS = (_track.GetBottomSForX(startX) + MERGE_TURN_LEAD) % _track.TotalLength;
                _track.Sample(mergeS, out Vector3 entryPos, out Vector3 entryFwd);
                float launchDelay = idx * LINK_LAUNCH_STAGGER;

                if (launchDelay <= 0f)
                {
                    OnLaunchRipple?.Invoke(startPos, Vector3.one);
                }

                _trackCars.Add(new SimTrackCar
                {
                    Id = m.Car.Id,
                    Color = m.Car.Color,
                    IsMystery = m.Car.IsMystery,
                    RevealFlash = 0f,
                    Phase = CarTransitPhase.Launching,
                    T = 0f,
                    LaunchDelay = launchDelay,
                    LaunchLinkGroupId = launchGroupId,
                    SourceLane = m.LaneIndex,
                    StartPos = startPos,
                    EndPos = entryPos,
                    StartForward = Vector3.forward,
                    EndForward = entryFwd,
                    TargetS = mergeS,
                    Position = startPos,
                    Forward = Vector3.forward,
                    S = mergeS,
                    PrevS = mergeS,
                    Speed = BASE_TRACK_SPEED,
                    TargetCol = -1,
                    PuffTimer = 0f
                });
            }

            OnLaunched?.Invoke(isLinked);
            OnBadgeChanged?.Invoke();
            return true;
        }

        public int FindTargetColumnForColor(CarColorType color)
        {
            return FindTargetColumnForColor(color, -1f);
        }

        private int FindTargetColumnForColor(CarColorType color, float carPrevS)
        {
            bool hasMatchingLane = false;
            int bestShutter = -1;
            int fallbackShutter = -1;

            // 1. Unlock matching shuttered column first (preferring first reachable ahead on top straight)
            for (int i = _columns.Count - 1; i >= 0; i--)
            {
                SimColumn col = _columns[i];
                if (col.HasShutter && col.ShutterColor.Value == color)
                {
                    hasMatchingLane = true;
                    if (!col.IsTargeted)
                    {
                        if (fallbackShutter == -1)
                        {
                            fallbackShutter = i;
                        }

                        if (carPrevS < 0f || _track.GetTopSForX(col.X) + 0.35f >= carPrevS)
                        {
                            bestShutter = i;
                            break;
                        }
                    }
                }
            }

            if (bestShutter != -1)
            {
                return bestShutter;
            }

            if (fallbackShutter != -1)
            {
                return fallbackShutter;
            }

            // 2. Match open columns with same top or incoming color (anti-split, preferring first reachable ahead)
            int bestMatch = -1;
            int fallbackMatch = -1;
            for (int i = _columns.Count - 1; i >= 0; i--)
            {
                SimColumn col = _columns[i];
                if (col.HasShutter)
                {
                    continue;
                }

                bool matchesTop = col.Cars.Count > 0 && col.Cars[0].Color == color;
                bool matchesIncoming = col.IsTargeted && col.TargetedColor == color;
                if (matchesTop || matchesIncoming)
                {
                    hasMatchingLane = true;
                    if (!col.IsTargeted)
                    {
                        if (fallbackMatch == -1)
                        {
                            fallbackMatch = i;
                        }

                        if (carPrevS < 0f || _track.GetTopSForX(col.X) + 0.35f >= carPrevS)
                        {
                            bestMatch = i;
                            break;
                        }
                    }
                }
            }

            if (bestMatch != -1)
            {
                return bestMatch;
            }

            if (fallbackMatch != -1)
            {
                return fallbackMatch;
            }

            if (hasMatchingLane)
            {
                return -1;
            }

            // 3. Otherwise claim an empty open column
            for (int i = 0; i < _columns.Count; i++)
            {
                SimColumn col = _columns[i];
                if (!col.HasShutter && !col.IsTargeted && col.Cars.Count == 0)
                {
                    return i;
                }
            }

            return -1;
        }

        private int FindBusyMatchingColumnForColor(CarColorType color, float carPrevS)
        {
            int best = -1;
            int fallback = -1;
            for (int i = _columns.Count - 1; i >= 0; i--)
            {
                SimColumn col = _columns[i];
                if (!col.IsTargeted || col.TargetedColor != color)
                {
                    continue;
                }

                if (!col.HasShutter || col.ShutterColor.Value == color)
                {
                    if (fallback == -1)
                    {
                        fallback = i;
                    }

                    if (_track.GetTopSForX(col.X) + 0.35f >= carPrevS)
                    {
                        best = i;
                        break;
                    }
                }
            }

            return best != -1 ? best : fallback;
        }

        public void Step(float rawDt)
        {
            if (_track == null)
            {
                return;
            }

            bool queueEmpty = IsQueueEmpty();
            _speedMultiplier = (_status == GamePlayStatus.Playing && queueEmpty && _trackCars.Count > 0)
                ? AUTO_FAST_FORWARD_MULT
                : 1f;

            float clampedDt = Mathf.Min(rawDt, 0.05f);
            float dt = clampedDt * _speedMultiplier;

            if (_comboTimer > 0f)
            {
                _comboTimer -= rawDt;
                if (_comboTimer <= 0f)
                {
                    _comboCount = 0;
                }
            }

            float lerpFactor = Mathf.Min(1f, dt * 14f);
            for (int c = 0; c < _columns.Count; c++)
            {
                SimColumn col = _columns[c];
                if (col.HighlightAlpha > 0f)
                {
                    col.HighlightAlpha = Mathf.Max(0f, col.HighlightAlpha - rawDt * 2.6f);
                }

                float targetShutter = col.HasShutter ? 1f : 0f;
                if (Mathf.Abs(col.ShutterProgress - targetShutter) > 0.001f)
                {
                    col.ShutterProgress += (targetShutter - col.ShutterProgress) * Mathf.Min(1f, rawDt * 9f);
                    if (Mathf.Abs(col.ShutterProgress - targetShutter) < 0.01f)
                    {
                        col.ShutterProgress = targetShutter;
                    }
                }

                for (int r = 0; r < col.Cars.Count; r++)
                {
                    SimParkedCar car = col.Cars[r];
                    car.Z = Mathf.MoveTowards(car.Z, car.TargetZ, COLUMN_SHIFT_SPEED * dt);
                    car.Scale += (1f - car.Scale) * Mathf.Min(1f, dt * 12f);
                    if (car.RevealFlash > 0f)
                    {
                        car.RevealFlash = Mathf.Max(0f, car.RevealFlash - rawDt * 2.4f);
                    }
                }
            }

            for (int l = 0; l < _queueLanes.Count; l++)
            {
                SimQueueLane lane = _queueLanes[l];
                for (int r = 0; r < lane.Cars.Count; r++)
                {
                    SimQueueCar car = lane.Cars[r];
                    if (car.HoldTimer > 0f)
                    {
                        car.HoldTimer = Mathf.Max(0f, car.HoldTimer - dt);
                    }
                    else
                    {
                        car.Z += (car.TargetZ - car.Z) * lerpFactor;
                    }

                    if (car.ShakeTimer > 0f)
                    {
                        car.ShakeTimer = Mathf.Max(0f, car.ShakeTimer - rawDt);
                    }
                }
            }

            float totalLen = _track.TotalLength;
            float minGap = _layout.MinTrackGap;

            for (int i = _trackCars.Count - 1; i >= 0; i--)
            {
                SimTrackCar tc = _trackCars[i];
                if (tc.RevealFlash > 0f)
                {
                    tc.RevealFlash = Mathf.Max(0f, tc.RevealFlash - rawDt * 2.4f);
                }

                tc.PuffTimer -= dt;
                if (tc.PuffTimer <= 0f && tc.LaunchDelay <= 0f && tc.T >= 0f)
                {
                    OnExhaustPuff?.Invoke(tc.Position, tc.Forward);
                    tc.PuffTimer = PUFF_INTERVAL;
                }

                if (tc.Phase == CarTransitPhase.Launching)
                {
                    if (tc.LaunchDelay > 0f)
                    {
                        tc.LaunchDelay = Mathf.Max(0f, tc.LaunchDelay - dt);
                        if (tc.LaunchDelay > 0f)
                        {
                            continue;
                        }

                        OnLaunchRipple?.Invoke(tc.StartPos, Vector3.one);
                    }

                    if (tc.T <= 0f && !CanStartLaunch(tc, totalLen, minGap))
                    {
                        HoldLane(tc.SourceLane);
                        continue;
                    }

                    tc.T += dt * LAUNCH_RATE;
                    if (tc.T < LAUNCH_LANE_RELEASE_T)
                    {
                        HoldLane(tc.SourceLane);
                    }

                    float u = Mathf.Min(1f, tc.T);
                    float curveT = 0.80f * u + 0.20f * u * u;
                    float leg = Mathf.Max(0.35f, Vector3.Distance(tc.StartPos, tc.EndPos) * 0.42f);
                    EvaluateCubicBezier(
                        tc.StartPos,
                        tc.StartPos + tc.StartForward * leg,
                        tc.EndPos - tc.EndForward * leg,
                        tc.EndPos,
                        curveT,
                        out Vector3 bezPos,
                        out Vector3 bezTan);
                    tc.Position = bezPos;
                    tc.Forward = bezTan;

                    if (u >= 1f)
                    {
                        tc.Phase = CarTransitPhase.Looping;
                        tc.S = tc.TargetS;
                        tc.PrevS = tc.TargetS;
                        RevealMysteryCar(tc);
                    }
                }
                else if (tc.Phase == CarTransitPhase.Popping)
                {
                    if (tc.T <= 0f && !IsMergeSpotClear(tc.TargetS, minGap, minGap + BASE_TRACK_SPEED / POP_RATE, tc, totalLen))
                    {
                        continue;
                    }

                    tc.T += dt * POP_RATE;

                    float u = Mathf.Min(1f, tc.T);
                    float curveT = 1.35f * u - 0.35f * u * u;
                    float leg = Mathf.Max(0.35f, Vector3.Distance(tc.StartPos, tc.EndPos) * 0.45f);
                    EvaluateCubicBezier(
                        tc.StartPos,
                        tc.StartPos + tc.StartForward * leg,
                        tc.EndPos - tc.EndForward * leg,
                        tc.EndPos,
                        curveT,
                        out Vector3 bezPos,
                        out Vector3 bezTan);
                    tc.Position = bezPos;
                    tc.Forward = bezTan;

                    if (u >= 1f)
                    {
                        tc.Phase = CarTransitPhase.Looping;
                        tc.S = tc.TargetS;
                        tc.PrevS = tc.TargetS;
                        RevealMysteryCar(tc);
                    }
                }
                else if (tc.Phase == CarTransitPhase.Looping)
                {
                    float forwardGap = GetForwardGap(tc, totalLen);
                    float backwardGap = GetBackwardGap(tc, totalLen);
                    float desiredGap = CapacityTrackOffset;

                    float speedFactor = 1f;
                    if (forwardGap < minGap)
                    {
                        float stopGap = Mathf.Min(minGap - 0.05f, _layout.CarLength * FOLLOW_STOP_GAP_FACTOR);
                        speedFactor = Mathf.Clamp01((forwardGap - stopGap) / Mathf.Max(0.01f, minGap - stopGap));
                    }
                    else if (forwardGap < desiredGap)
                    {
                        speedFactor = Mathf.Lerp(0.76f, 1f, Mathf.InverseLerp(minGap, desiredGap, forwardGap));
                    }
                    else if (backwardGap < desiredGap * 0.88f && forwardGap > desiredGap * 1.15f && forwardGap > minGap * 1.35f)
                    {
                        speedFactor = 1.20f;
                    }

                    tc.PrevS = tc.S;
                    tc.S = (tc.S + tc.Speed * speedFactor * dt) % totalLen;
                    _track.Sample(tc.S, out Vector3 samplePos, out Vector3 sampleFwd);
                    tc.Position = samplePos;
                    tc.Forward = sampleFwd;

                    bool inTopRange = tc.S >= tc.PrevS
                        ? (tc.S >= _track.TopStartS - 0.85f && tc.PrevS <= _track.TopEndS + 0.35f)
                        : (tc.PrevS <= _track.TopEndS + 0.35f || tc.S >= _track.TopStartS - 0.85f);

                    if (!inTopRange)
                    {
                        tc.ColumnWaitTimer = 0f;
                        tc.BlockedColumnIdx = -1;
                    }
                    else
                    {
                        int colIdx = FindTargetColumnForColor(tc.Color, tc.PrevS);
                        if (colIdx != -1)
                        {
                            SimColumn col = _columns[colIdx];
                            float colTopS = _track.GetTopSForX(col.X);
                            float triggerS = Mathf.Max(_track.TopStartS - 0.25f, colTopS - ENTER_TURN_LEAD);
                            bool crossedTrigger = tc.S >= tc.PrevS
                                ? (tc.PrevS <= triggerS && tc.S >= triggerS)
                                : (tc.PrevS <= triggerS || tc.S >= triggerS);
                            bool passed = crossedTrigger || (tc.S >= triggerS && tc.S <= colTopS + 0.35f);

                            if (passed)
                            {
                                if (CanBeginColumnEntry(col, tc, totalLen, minGap))
                                {
                                    BeginColumnPush(col);
                                    col.IsTargeted = true;
                                    col.TargetedColor = tc.Color;
                                    tc.Phase = CarTransitPhase.Entering;
                                    tc.TargetCol = colIdx;
                                    tc.T = 0f;
                                    tc.ColumnWaitTimer = 0f;
                                    tc.BlockedColumnIdx = -1;
                                    tc.StartPos = tc.Position;
                                    tc.EndPos = new Vector3(col.X, 0f, _layout.ColTopZ);
                                    tc.StartForward = tc.Forward;
                                    tc.EndForward = Vector3.back;
                                }
                                else if (tc.BlockedColumnIdx != colIdx)
                                {
                                    bool stalledBlocker = HasStalledPopBlocker(col, tc, totalLen, minGap);
                                    if (stalledBlocker)
                                    {
                                        tc.ColumnWaitTimer += dt;
                                    }
                                    else
                                    {
                                        tc.ColumnWaitTimer = 0f;
                                    }

                                    if (tc.ColumnWaitTimer < MAX_COLUMN_WAIT_SECONDS)
                                    {
                                        float maxHoldS = colTopS + 0.35f;
                                        if (tc.S > maxHoldS)
                                        {
                                            tc.S = tc.PrevS <= maxHoldS ? maxHoldS : tc.PrevS;
                                        }
                                        else
                                        {
                                            tc.S = Mathf.Lerp(tc.PrevS, tc.S, 0.35f);
                                        }

                                        _track.Sample(tc.S, out Vector3 holdPos, out Vector3 holdFwd);
                                        tc.Position = holdPos;
                                        tc.Forward = holdFwd;
                                    }
                                    else
                                    {
                                        tc.BlockedColumnIdx = colIdx;
                                        tc.ColumnWaitTimer = 0f;
                                    }
                                }
                            }
                        }
                        else
                        {
                            int busyColIdx = FindBusyMatchingColumnForColor(tc.Color, tc.PrevS);
                            if (busyColIdx != -1 && tc.BlockedColumnIdx != busyColIdx)
                            {
                                SimColumn busyCol = _columns[busyColIdx];
                                float colTopS = _track.GetTopSForX(busyCol.X);
                                float triggerS = Mathf.Max(_track.TopStartS - 0.25f, colTopS - ENTER_TURN_LEAD);
                                bool crossedTrigger = tc.S >= tc.PrevS
                                    ? (tc.PrevS <= triggerS && tc.S >= triggerS)
                                    : (tc.PrevS <= triggerS || tc.S >= triggerS);
                                bool passed = crossedTrigger || (tc.S >= triggerS && tc.S <= colTopS + 0.35f);

                                if (passed)
                                {
                                    tc.ColumnWaitTimer += dt;
                                    if (tc.ColumnWaitTimer < MAX_COLUMN_WAIT_SECONDS)
                                    {
                                        float maxHoldS = colTopS + 0.35f;
                                        if (tc.S > maxHoldS)
                                        {
                                            tc.S = tc.PrevS <= maxHoldS ? maxHoldS : tc.PrevS;
                                        }
                                        else
                                        {
                                            tc.S = Mathf.Lerp(tc.PrevS, tc.S, 0.35f);
                                        }

                                        _track.Sample(tc.S, out Vector3 holdPos, out Vector3 holdFwd);
                                        tc.Position = holdPos;
                                        tc.Forward = holdFwd;
                                    }
                                    else
                                    {
                                        tc.BlockedColumnIdx = busyColIdx;
                                        tc.ColumnWaitTimer = 0f;
                                    }
                                }
                            }
                        }
                    }
                }
                else if (tc.Phase == CarTransitPhase.Entering)
                {
                    tc.T += dt * ENTER_RATE;
                    float u = Mathf.Min(1f, tc.T);
                    float curveT = 1.25f * u - 0.25f * u * u;
                    float leg = Mathf.Max(0.35f, Vector3.Distance(tc.StartPos, tc.EndPos) * 0.46f);
                    EvaluateCubicBezier(
                        tc.StartPos,
                        tc.StartPos + tc.StartForward * leg,
                        tc.EndPos - tc.EndForward * leg,
                        tc.EndPos,
                        curveT,
                        out Vector3 bezPos,
                        out Vector3 bezTan);
                    tc.Position = bezPos;
                    tc.Forward = bezTan;

                    if (u >= 1f)
                    {
                        int colIdx = tc.TargetCol;
                        _trackCars.RemoveAt(i);
                        SettleCarInColumn(tc, colIdx);
                        CheckWinCondition();
                    }
                }
            }

            for (int i = _exitingCars.Count - 1; i >= 0; i--)
            {
                SimExitingCar ec = _exitingCars[i];
                ec.Position += new Vector3(0f, 0f, -ec.VelocityZ * dt);
                ec.Alpha -= dt * 1.9f;
                if (ec.Alpha <= 0f)
                {
                    _exitingCars.RemoveAt(i);
                }
            }

            EvaluateTrafficJam(rawDt);
        }

        public int GetNearestLaunchableOrTappedLane(float worldX)
        {
            int bestLane = -1;
            float bestDist = float.MaxValue;
            float maxHitHalfWidth = _layout.QueueSpacing * 0.54f;

            for (int l = 0; l < _queueLanes.Count; l++)
            {
                SimQueueLane lane = _queueLanes[l];
                if (lane.Cars.Count == 0)
                {
                    continue;
                }

                float dx = Mathf.Abs(worldX - lane.X);
                if (dx <= maxHitHalfWidth && dx < bestDist)
                {
                    bestDist = dx;
                    bestLane = l;
                }
            }

            return bestLane;
        }

        // ========================= PRIVATE METHODS =======================

        private void ComputeLayout(int numCols, int numQueueLanes, int maxQueueDepth)
        {
            const float roadW = 8.4f;
            const float roadH = 8.2f;
            const float roadCX = 0f;
            const float roadCZ = 1.15f;
            const float roadThickness = 1.08f;
            const float roadRadius = 1.52f;

            float lotPad = roadThickness * 0.62f;
            float lotW = roadW - lotPad * 2f;
            float lotH = roadH - lotPad * 2f;
            float lotLeft = roadCX - lotW * 0.5f;
            float lotTopZ = roadCZ + lotH * 0.5f;

            float colSpacing = lotW / Mathf.Max(1, numCols);
            float carW = Mathf.Min(colSpacing * 0.74f, 1.08f);
            float carL = Mathf.Min(lotH / 5.45f, carW * 1.18f);
            float rowStep = (lotH - 0.52f) / 5f;
            float colTopZ = lotTopZ - 0.26f - rowStep * 0.5f;

            float queueTopZ = roadCZ - roadH * 0.5f - 1.55f;
            float maxQueueW = 7.2f;
            float qSpacing = maxQueueW / Mathf.Max(1, numQueueLanes);
            float baseQueueCarW = Mathf.Min(qSpacing * 0.76f, 1.16f);
            float depthScale = maxQueueDepth <= 3
                ? 1f
                : (maxQueueDepth == 4 ? 0.90f : (maxQueueDepth == 5 ? 0.80f : Mathf.Max(0.64f, 4.32f / maxQueueDepth)));
            float queueCarW = baseQueueCarW * depthScale;
            float queueCarL = queueCarW * 1.18f;
            float queueRowStep = queueCarL * 1.04f;

            _layout = new DominoWorldLayout
            {
                RoadCenterX = roadCX,
                RoadCenterZ = roadCZ,
                RoadWidth = roadW,
                RoadHeight = roadH,
                RoadRadius = roadRadius,
                RoadThickness = roadThickness,
                LotLeft = lotLeft,
                LotTopZ = lotTopZ,
                LotWidth = lotW,
                LotHeight = lotH,
                ColSpacing = colSpacing,
                CarWidth = carW,
                CarLength = carL,
                RowStep = rowStep,
                ColTopZ = colTopZ,
                QueueTopZ = queueTopZ,
                QueueSpacing = qSpacing,
                QueueCarWidth = queueCarW,
                QueueCarLength = queueCarL,
                QueueRowStep = queueRowStep,
                MaxQueueDepth = maxQueueDepth,
                MinTrackGap = Mathf.Max(carL * MIN_TRACK_GAP_FACTOR, MIN_TRACK_GAP),
                BadgePosition = new Vector3(roadCX + roadW * 0.5f + 0.15f, 0.045f, roadCZ - roadH * 0.5f - roadThickness * 0.5f - 0.25f)
            };

            _track = new RoundedLoopTrack(roadCX, roadCZ, roadW, roadH, roadRadius);
        }

        private SimQueueCar GetQueueCar(int laneIdx, int rowIdx)
        {
            if (laneIdx >= 0 && laneIdx < _queueLanes.Count)
            {
                SimQueueLane lane = _queueLanes[laneIdx];
                if (rowIdx >= 0 && rowIdx < lane.Cars.Count)
                {
                    return lane.Cars[rowIdx];
                }
            }

            return null;
        }

        private void MergeLinkGroup(int laneA, int rowA, int laneB, int rowB, ref int nextGroupId)
        {
            SimQueueCar a = GetQueueCar(laneA, rowA);
            SimQueueCar b = GetQueueCar(laneB, rowB);
            if (a == null || b == null || ReferenceEquals(a, b))
            {
                return;
            }

            if (a.LinkGroupId == -1 && b.LinkGroupId == -1)
            {
                int id = nextGroupId++;
                a.LinkGroupId = id;
                b.LinkGroupId = id;
            }
            else if (a.LinkGroupId != -1 && b.LinkGroupId == -1)
            {
                b.LinkGroupId = a.LinkGroupId;
            }
            else if (a.LinkGroupId == -1 && b.LinkGroupId != -1)
            {
                a.LinkGroupId = b.LinkGroupId;
            }
            else if (a.LinkGroupId != b.LinkGroupId)
            {
                int keepId = a.LinkGroupId;
                int oldId = b.LinkGroupId;
                for (int l = 0; l < _queueLanes.Count; l++)
                {
                    List<SimQueueCar> cars = _queueLanes[l].Cars;
                    for (int r = 0; r < cars.Count; r++)
                    {
                        if (cars[r].LinkGroupId == oldId)
                        {
                            cars[r].LinkGroupId = keepId;
                        }
                    }
                }
            }
        }

        private void FindLinkGroupMembers(int groupId, List<QueueMemberRef> results)
        {
            for (int l = 0; l < _queueLanes.Count; l++)
            {
                SimQueueLane lane = _queueLanes[l];
                for (int r = 0; r < lane.Cars.Count; r++)
                {
                    if (lane.Cars[r].LinkGroupId == groupId)
                    {
                        results.Add(new QueueMemberRef
                        {
                            LaneIndex = l,
                            RowIndex = r,
                            Car = lane.Cars[r]
                        });
                    }
                }
            }
        }

        private void RevealMysteryCar(SimTrackCar tc)
        {
            if (!tc.IsMystery)
            {
                return;
            }

            tc.IsMystery = false;
            tc.RevealFlash = 1f;
            OnMysteryRevealed?.Invoke(tc);
        }

        private void SettleCarInColumn(SimTrackCar tc, int colIdx)
        {
            SimColumn col = _columns[colIdx];
            col.IsTargeted = false;
            col.HighlightAlpha = 1f;
            col.HighlightColor = tc.Color;

            if (col.HasShutter)
            {
                CarColorType unlockedColor = col.ShutterColor.Value;
                col.ShutterColor = null;
                OnShutterUnlocked?.Invoke(colIdx, unlockedColor, new Vector3(col.X, 0.35f, _layout.RoadCenterZ));
            }

            col.Cars.Insert(0, new SimParkedCar
            {
                Id = tc.Id,
                Color = tc.Color,
                IsMystery = false,
                Z = tc.Position.z,
                TargetZ = _layout.ColTopZ,
                Scale = SETTLE_SCALE
            });

            _comboCount++;
            _comboTimer = COMBO_WINDOW;
            OnCarEnteredColumn?.Invoke(_comboCount);

            if (col.Cars.Count > MAX_COLUMN_CAPACITY)
            {
                int lastIdx = col.Cars.Count - 1;
                SimParkedCar popped = col.Cars[lastIdx];
                col.Cars.RemoveAt(lastIdx);

                float targetS = _track.GetBottomSForX(col.X);
                _track.Sample(targetS, out Vector3 endPt, out _);

                SimTrackCar poppedTrack = new SimTrackCar
                {
                    Id = popped.Id,
                    Color = popped.Color,
                    IsMystery = popped.IsMystery,
                    RevealFlash = 0f,
                    Phase = CarTransitPhase.Popping,
                    T = 0f,
                    StartPos = new Vector3(col.X, 0f, popped.Z),
                    EndPos = endPt,
                    TargetS = targetS,
                    Position = new Vector3(col.X, 0f, popped.Z),
                    Forward = Vector3.back,
                    S = targetS,
                    PrevS = targetS,
                    Speed = BASE_TRACK_SPEED,
                    TargetCol = -1,
                    PuffTimer = 0f
                };

                _trackCars.Add(poppedTrack);
                OnPoppedOut?.Invoke(poppedTrack);
                OnBadgeChanged?.Invoke();
            }

            for (int r = 0; r < col.Cars.Count; r++)
            {
                col.Cars[r].TargetZ = _layout.ColTopZ - r * _layout.RowStep;
            }

            if (col.Cars.Count == MAX_COLUMN_CAPACITY && AllMatch(col.Cars))
            {
                ClearFullColumn(colIdx);
            }
            else
            {
                OnBadgeChanged?.Invoke();
            }
        }

        private void ClearFullColumn(int colIdx)
        {
            SimColumn col = _columns[colIdx];
            CarColorType clearColor = col.Cars[0].Color;

            for (int r = 0; r < col.Cars.Count; r++)
            {
                SimParkedCar car = col.Cars[r];
                _exitingCars.Add(new SimExitingCar
                {
                    Id = car.Id,
                    Color = car.Color,
                    Position = new Vector3(col.X, 0f, car.Z),
                    VelocityZ = 8.0f + (4 - r) * 1.3f,
                    Alpha = 1f
                });
            }

            _clearedCarsCount += col.Cars.Count;
            col.Cars.Clear();

            Vector3 clearCenter = new Vector3(col.X, 0.35f, _layout.RoadCenterZ);
            OnProgressUpdated?.Invoke(ProgressNormalized);
            OnColumnCleared?.Invoke(colIdx, clearColor, _comboCount, clearCenter);
            OnBadgeChanged?.Invoke();
        }

        private void CheckWinCondition()
        {
            if (_status != GamePlayStatus.Playing)
            {
                return;
            }

            for (int i = 0; i < _columns.Count; i++)
            {
                if (_columns[i].Cars.Count > 0)
                {
                    return;
                }
            }

            for (int i = 0; i < _queueLanes.Count; i++)
            {
                if (_queueLanes[i].Cars.Count > 0)
                {
                    return;
                }
            }

            if (_trackCars.Count > 0)
            {
                return;
            }

            _status = GamePlayStatus.Won;
            _activeBooster = BoosterType.None;
            OnBoosterStateChanged?.Invoke();
            OnGameWon?.Invoke();
        }

        private void EvaluateTrafficJam(float rawDt)
        {
            if (_status == GamePlayStatus.Playing && _trackCars.Count >= _maxTrackCapacity)
            {
                bool allLooping = true;
                bool anyMatch = false;
                for (int i = 0; i < _trackCars.Count; i++)
                {
                    SimTrackCar tc = _trackCars[i];
                    if (tc.Phase != CarTransitPhase.Looping)
                    {
                        allLooping = false;
                        break;
                    }

                    if (FindTargetColumnForColor(tc.Color) != -1)
                    {
                        anyMatch = true;
                    }
                }

                if (allLooping && !anyMatch)
                {
                    _jamTimer += rawDt;
                    if (_jamTimer > TRAFFIC_JAM_DURATION)
                    {
                        _status = GamePlayStatus.Lost;
                        _activeBooster = BoosterType.None;
                        OnBoosterStateChanged?.Invoke();
                        OnGameLost?.Invoke();
                    }

                    return;
                }
            }

            _jamTimer = 0f;
        }

        private void AddBoosterCharge(BoosterType booster)
        {
            switch (booster)
            {
                case BoosterType.AnyQueue:
                    _airLiftCharges++;
                    break;
                case BoosterType.AddSlot:
                    _addSlotCharges++;
                    break;
                case BoosterType.EjectCol:
                    _ejectCharges++;
                    break;
            }
        }

        private bool IsQueueEmpty()
        {
            for (int l = 0; l < _queueLanes.Count; l++)
            {
                if (_queueLanes[l].Cars.Count > 0)
                {
                    return false;
                }
            }

            return true;
        }

        private bool HasOpenNonEmptyColumn()
        {
            for (int i = 0; i < _columns.Count; i++)
            {
                if (!_columns[i].HasShutter && _columns[i].Cars.Count > 0)
                {
                    return true;
                }
            }

            return false;
        }

        private static bool TryGetOccupiedS(SimTrackCar car, out float occupiedS)
        {
            switch (car.Phase)
            {
                case CarTransitPhase.Looping:
                    occupiedS = car.S;
                    return true;
                case CarTransitPhase.Popping when car.T > 0f:
                    occupiedS = car.TargetS;
                    return true;
                case CarTransitPhase.Launching when car.T > 0f:
                    occupiedS = car.TargetS;
                    return true;
                case CarTransitPhase.Entering when car.T < ENTERING_OCCUPY_T:
                    occupiedS = car.S;
                    return true;
                default:
                    occupiedS = 0f;
                    return false;
            }
        }

        private bool IsMergeSpotClear(float targetS, float aheadGap, float behindGap, SimTrackCar excludeCar, float totalLen)
        {
            for (int i = 0; i < _trackCars.Count; i++)
            {
                SimTrackCar other = _trackCars[i];
                if (other == excludeCar || !TryGetOccupiedS(other, out float otherS))
                {
                    continue;
                }

                float ahead = (otherS - targetS + totalLen) % totalLen;
                float behind = (targetS - otherS + totalLen) % totalLen;
                if (ahead < aheadGap || behind < behindGap)
                {
                    return false;
                }
            }

            return true;
        }

        private bool CanStartLaunch(SimTrackCar car, float totalLen, float minGap)
        {
            for (int i = 0; i < _trackCars.Count; i++)
            {
                SimTrackCar other = _trackCars[i];
                if (other == car || other.Phase != CarTransitPhase.Launching || other.SourceLane != car.SourceLane)
                {
                    continue;
                }

                bool otherAheadAndWaiting = other.T <= 0f && other.StartPos.z > car.StartPos.z;
                bool otherInFlight = other.T > 0f && other.T < 1f;
                if (otherAheadAndWaiting || otherInFlight)
                {
                    return false;
                }
            }

            float aheadGap = minGap * MERGE_AHEAD_FACTOR;
            float behindGap = minGap + BASE_TRACK_SPEED / LAUNCH_RATE;
            return IsMergeSpotClear(car.TargetS, aheadGap, behindGap, car, totalLen);
        }

        private bool CanBeginColumnEntry(SimColumn col, SimTrackCar enteringCar, float totalLen, float minGap)
        {
            if (col.Cars.Count < MAX_COLUMN_CAPACITY)
            {
                return true;
            }

            float popTargetS = _track.GetBottomSForX(col.X);
            return IsMergeSpotClear(popTargetS, minGap * 0.95f, minGap * 1.60f, enteringCar, totalLen);
        }

        private bool HasStalledPopBlocker(SimColumn col, SimTrackCar enteringCar, float totalLen, float minGap)
        {
            float popTargetS = _track.GetBottomSForX(col.X);
            float aheadGap = minGap * 0.95f;
            float behindGap = minGap * 1.60f;

            for (int i = 0; i < _trackCars.Count; i++)
            {
                SimTrackCar other = _trackCars[i];
                if (other == enteringCar || !TryGetOccupiedS(other, out float otherS))
                {
                    continue;
                }

                float ahead = (otherS - popTargetS + totalLen) % totalLen;
                float behind = (popTargetS - otherS + totalLen) % totalLen;
                if (ahead < aheadGap || behind < behindGap)
                {
                    if (other.Phase == CarTransitPhase.Looping && GetForwardGap(other, totalLen) < minGap)
                    {
                        return true;
                    }
                }
            }

            return false;
        }

        private void BeginColumnPush(SimColumn col)
        {
            if (col.Cars.Count >= MAX_COLUMN_CAPACITY)
            {
                int lastIdx = col.Cars.Count - 1;
                SimParkedCar popped = col.Cars[lastIdx];
                col.Cars.RemoveAt(lastIdx);

                float targetS = _track.GetBottomSForX(col.X);
                _track.Sample(targetS, out Vector3 endPt, out Vector3 endFwd);
                Vector3 startPos = new Vector3(col.X, 0f, popped.Z);
                SimTrackCar poppedTrack = new SimTrackCar
                {
                    Id = popped.Id,
                    Color = popped.Color,
                    IsMystery = popped.IsMystery,
                    RevealFlash = 0f,
                    Phase = CarTransitPhase.Popping,
                    T = MERGE_START_T,
                    StartPos = startPos,
                    EndPos = endPt,
                    StartForward = Vector3.back,
                    EndForward = endFwd,
                    TargetS = targetS,
                    Position = startPos,
                    Forward = Vector3.back,
                    S = targetS,
                    PrevS = targetS,
                    Speed = BASE_TRACK_SPEED,
                    TargetCol = -1,
                    PuffTimer = 0f
                };

                _trackCars.Add(poppedTrack);
                OnPoppedOut?.Invoke(poppedTrack);
                OnBadgeChanged?.Invoke();
            }

            for (int r = 0; r < col.Cars.Count; r++)
            {
                col.Cars[r].TargetZ = _layout.ColTopZ - (r + 1) * _layout.RowStep;
            }
        }

        private void HoldLane(int laneIndex)
        {
            if (laneIndex < 0 || laneIndex >= _queueLanes.Count)
            {
                return;
            }

            List<SimQueueCar> cars = _queueLanes[laneIndex].Cars;
            for (int r = 0; r < cars.Count; r++)
            {
                cars[r].HoldTimer = Mathf.Max(cars[r].HoldTimer, LANE_HOLD_SECONDS);
            }
        }

        private float GetForwardGap(SimTrackCar car, float totalLen)
        {
            float minForward = totalLen;
            for (int i = 0; i < _trackCars.Count; i++)
            {
                SimTrackCar other = _trackCars[i];
                if (other == car || !TryGetOccupiedS(other, out float otherS))
                {
                    continue;
                }

                float d = (otherS - car.S + totalLen) % totalLen;
                if (d > 0.001f && d < minForward)
                {
                    minForward = d;
                }
            }

            return minForward;
        }

        private float GetBackwardGap(SimTrackCar car, float totalLen)
        {
            float minBack = totalLen;
            for (int i = 0; i < _trackCars.Count; i++)
            {
                SimTrackCar other = _trackCars[i];
                if (other == car || other.Phase != CarTransitPhase.Looping)
                {
                    continue;
                }

                float d = (car.S - other.S + totalLen) % totalLen;
                if (d > 0.001f && d < minBack)
                {
                    minBack = d;
                }
            }

            return minBack;
        }

        private bool HasActiveColumnEntry()
        {
            for (int i = 0; i < _trackCars.Count; i++)
            {
                SimTrackCar car = _trackCars[i];
                if (car.Phase == CarTransitPhase.Entering && car.T < ENTERING_OCCUPY_T)
                {
                    return true;
                }
            }

            return false;
        }

        private static void EvaluateCubicBezier(
            Vector3 p0,
            Vector3 p1,
            Vector3 p2,
            Vector3 p3,
            float t,
            out Vector3 pos,
            out Vector3 tangent)
        {
            float u = 1f - t;
            float uu = u * u;
            float tt = t * t;
            pos = uu * u * p0 + 3f * uu * t * p1 + 3f * u * tt * p2 + tt * t * p3;
            Vector3 d = 3f * uu * (p1 - p0) + 6f * u * t * (p2 - p1) + 3f * tt * (p3 - p2);
            tangent = d.sqrMagnitude > 0.0001f ? d.normalized : (p3 - p0).normalized;
        }

        private static bool AllMatch(List<SimParkedCar> cars)
        {
            CarColorType first = cars[0].Color;
            for (int i = 1; i < cars.Count; i++)
            {
                if (cars[i].Color != first)
                {
                    return false;
                }
            }

            return true;
        }

        private static long PackCoord(int a, int b)
        {
            return ((long)a << 32) | (uint)b;
        }
    }
}
