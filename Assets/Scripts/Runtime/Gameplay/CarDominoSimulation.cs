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

        private const int MAX_COLUMN_CAPACITY = 5;
        private const float BASE_TRACK_SPEED = 5.84f;
        private const float LAUNCH_RATE = 4.2f;
        private const float POP_RATE = 4.5f;
        private const float ENTER_RATE = 4.8f;
        private const float LAUNCH_YIELD_T = 0.85f;
        private const float POP_YIELD_T = 0.82f;
        private const float TRAFFIC_JAM_DURATION = 2.2f;
        private const float COMBO_WINDOW = 1.6f;
        private const float PUFF_INTERVAL = 0.075f;
        private const float AUTO_FAST_FORWARD_MULT = 1.5f;
        private const int AIR_LIFT_UNLOCK_LEVEL = 7;
        private const int ADD_SLOT_UNLOCK_LEVEL = 14;
        private const int EJECT_UNLOCK_LEVEL = 22;
        private const int MAX_EXPANDED_TRACK = 7;
        private const int STARTING_BOOSTER_CHARGES = 2;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private readonly List<SimColumn> _columns = new List<SimColumn>();
        private readonly List<SimQueueLane> _queueLanes = new List<SimQueueLane>();
        private readonly List<SimTrackCar> _trackCars = new List<SimTrackCar>();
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
        public int TotalInitialCars => _totalInitialCars;
        public int ClearedCarsCount => _clearedCarsCount;
        public int ComboCount => _comboCount;
        public float ProgressNormalized => _totalInitialCars > 0 ? Mathf.Clamp01((float)_clearedCarsCount / _totalInitialCars) : 0f;
        public float SpeedMultiplier => _speedMultiplier;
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
            switch (booster)
            {
                case BoosterType.AnyQueue:
                    return _levelNumber >= AIR_LIFT_UNLOCK_LEVEL;
                case BoosterType.AddSlot:
                    return _levelNumber >= ADD_SLOT_UNLOCK_LEVEL;
                case BoosterType.EjectCol:
                    return _levelNumber >= EJECT_UNLOCK_LEVEL;
                default:
                    return false;
            }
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
            }

            _airLiftCharges--;
            _activeBooster = BoosterType.None;
            _tutorialDone = true;

            Vector3 startPos = new Vector3(lane.X, 0f, car.Z);
            _track.Sample(0f, out Vector3 entryPos, out _);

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
                Position = startPos,
                Forward = Vector3.forward,
                S = 0f,
                PrevS = 0f,
                Speed = BASE_TRACK_SPEED,
                TargetCol = -1,
                PuffTimer = 0f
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
            _track.Sample(targetS, out Vector3 endPt, out _);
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
            members = new List<QueueMemberRef>();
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
            members.Sort((a, b) =>
            {
                int rowCmp = a.RowIndex.CompareTo(b.RowIndex);
                return rowCmp != 0 ? rowCmp : a.LaneIndex.CompareTo(b.LaneIndex);
            });

            bool isLinked = members.Count > 1;
            int launchGroupId = isLinked ? members[0].Car.LinkGroupId : -1;
            _track.Sample(0f, out Vector3 entryPos, out _);

            List<QueueMemberRef> removalOrder = new List<QueueMemberRef>(members);
            removalOrder.Sort((a, b) =>
            {
                int laneCmp = b.LaneIndex.CompareTo(a.LaneIndex);
                return laneCmp != 0 ? laneCmp : b.RowIndex.CompareTo(a.RowIndex);
            });

            Dictionary<int, float> memberDelayByCarId = new Dictionary<int, float>(members.Count);
            for (int idx = 0; idx < members.Count; idx++)
            {
                memberDelayByCarId[members[idx].Car.Id] = idx * 0.14f;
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
                    if (r >= m.RowIndex && hold > 0f)
                    {
                        lObj.Cars[r].HoldTimer = Mathf.Max(lObj.Cars[r].HoldTimer, hold);
                    }
                }
            }

            for (int idx = 0; idx < members.Count; idx++)
            {
                QueueMemberRef m = members[idx];
                float startX = _queueLanes[m.LaneIndex].X;
                float startZ = m.Car.Z;
                Vector3 startPos = new Vector3(startX, 0f, startZ);
                float launchDelay = idx * 0.14f;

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
                    StartPos = startPos,
                    EndPos = entryPos,
                    Position = startPos,
                    Forward = Vector3.forward,
                    S = 0f,
                    PrevS = 0f,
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
            // 1. Unlock matching shuttered column first
            for (int i = 0; i < _columns.Count; i++)
            {
                SimColumn col = _columns[i];
                if (col.HasShutter && col.ShutterColor.Value == color && !col.IsTargeted)
                {
                    return i;
                }
            }

            // 2. Match open columns with same top or incoming color (anti-split)
            bool hasMatchingLane = false;
            for (int i = 0; i < _columns.Count; i++)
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
                        return i;
                    }
                }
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
                    car.Z += (car.TargetZ - car.Z) * lerpFactor;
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

                    tc.T += dt * LAUNCH_RATE;

                    if (tc.T >= LAUNCH_YIELD_T && !IsTrackSpotClear(0f, minGap * 0.96f, tc, totalLen))
                    {
                        tc.T = LAUNCH_YIELD_T;
                    }

                    float u = Mathf.Min(1f, tc.T);
                    float ease = 1f - Mathf.Pow(1f - u, 3f);
                    tc.Position = Vector3.Lerp(tc.StartPos, tc.EndPos, ease);
                    tc.Forward = Vector3.Slerp(Vector3.forward, Vector3.right, ease).normalized;

                    if (u >= 1f)
                    {
                        tc.Phase = CarTransitPhase.Looping;
                        tc.S = 0f;
                        tc.PrevS = 0f;
                        RevealMysteryCar(tc);
                    }
                }
                else if (tc.Phase == CarTransitPhase.Popping)
                {
                    tc.T += dt * POP_RATE;
                    if (tc.T >= POP_YIELD_T && !IsTrackSpotClear(tc.TargetS, minGap * 0.94f, tc, totalLen))
                    {
                        tc.T = POP_YIELD_T;
                    }

                    float u = Mathf.Min(1f, tc.T);
                    float ease = 1f - Mathf.Pow(1f - u, 2f);
                    tc.Position = Vector3.Lerp(tc.StartPos, tc.EndPos, ease);
                    tc.Forward = Vector3.Slerp(Vector3.back, Vector3.right, ease).normalized;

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

                    float speedFactor = 1f;
                    if (forwardGap < minGap)
                    {
                        speedFactor = Mathf.Max(0.12f, (forwardGap - minGap * 0.68f) / (minGap * 0.32f));
                    }
                    else if (backwardGap < minGap * 0.92f && forwardGap > minGap * 1.35f)
                    {
                        speedFactor = 1.22f;
                    }

                    tc.PrevS = tc.S;
                    tc.S = (tc.S + tc.Speed * speedFactor * dt) % totalLen;
                    _track.Sample(tc.S, out Vector3 samplePos, out Vector3 sampleFwd);
                    tc.Position = samplePos;
                    tc.Forward = sampleFwd;

                    if (tc.S >= _track.TopStartS - 0.35f && tc.S <= _track.TopEndS + 0.35f)
                    {
                        int colIdx = FindTargetColumnForColor(tc.Color);
                        if (colIdx != -1)
                        {
                            SimColumn col = _columns[colIdx];
                            float triggerS = _track.GetTopSForX(col.X);
                            bool passed = (tc.PrevS <= triggerS && tc.S >= triggerS) || Mathf.Abs(tc.Position.x - col.X) < 0.35f;
                            if (passed)
                            {
                                col.IsTargeted = true;
                                col.TargetedColor = tc.Color;
                                tc.Phase = CarTransitPhase.Entering;
                                tc.TargetCol = colIdx;
                                tc.T = 0f;
                                tc.StartPos = tc.Position;
                                tc.EndPos = new Vector3(col.X, 0f, _layout.ColTopZ);
                            }
                        }
                    }
                }
                else if (tc.Phase == CarTransitPhase.Entering)
                {
                    tc.T += dt * ENTER_RATE;
                    float u = Mathf.Min(1f, tc.T);
                    float ease = 1f - Mathf.Pow(1f - u, 2f);
                    tc.Position = Vector3.Lerp(tc.StartPos, tc.EndPos, ease);
                    tc.Forward = Vector3.back;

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
                MinTrackGap = Mathf.Max(carL * 1.24f, 1.38f),
                BadgePosition = new Vector3(roadCX + roadW * 0.5f - 0.1f, 0.35f, roadCZ - roadH * 0.5f - 0.15f)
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
                Z = _layout.ColTopZ + _layout.RowStep * 0.45f,
                TargetZ = _layout.ColTopZ,
                Scale = 1.16f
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

        private bool IsTrackSpotClear(float targetS, float requiredGap, SimTrackCar excludeCar, float totalLen)
        {
            for (int i = 0; i < _trackCars.Count; i++)
            {
                SimTrackCar other = _trackCars[i];
                if (other == excludeCar || other.Phase != CarTransitPhase.Looping)
                {
                    continue;
                }

                float rawDiff = Mathf.Abs(other.S - targetS);
                float circDist = Mathf.Min(rawDiff, totalLen - rawDiff);
                if (circDist < requiredGap)
                {
                    return false;
                }
            }

            return true;
        }

        private float GetForwardGap(SimTrackCar car, float totalLen)
        {
            float minForward = totalLen;
            for (int i = 0; i < _trackCars.Count; i++)
            {
                SimTrackCar other = _trackCars[i];
                if (other == car || other.Phase != CarTransitPhase.Looping)
                {
                    continue;
                }

                float d = (other.S - car.S + totalLen) % totalLen;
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
