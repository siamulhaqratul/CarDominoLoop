using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CarDominoLoop.Tests
{
    public class CarDominoSimulationTests
    {
        // ========================= PUBLIC METHODS ========================

        [Test]
        public void All30ImportedLevels_AreValidMultiplesOfFive()
        {
            string jsonPath = "Assets/Data/levels.json";
            Assert.IsTrue(File.Exists(jsonPath), "levels.json must exist.");

            List<ParsedLevelJsonEntry> entries = LevelJsonParser.ParseLevels(File.ReadAllText(jsonPath));
            Assert.AreEqual(30, entries.Count, "Expected exactly 30 levels.");

            RTLevelSOHolder holder = AssetDatabase.LoadAssetAtPath<RTLevelSOHolder>("Assets/Resources/RTLevelSOHolder.asset");
            Assert.IsNotNull(holder, "RTLevelSOHolder.asset must exist.");
            Assert.AreEqual(30, holder.levels.Count, "RTLevelSOHolder should hold 30 levels.");

            for (int i = 0; i < holder.levels.Count; i++)
            {
                CarDominoLevelSO lvl = holder.levels[i] as CarDominoLevelSO;
                Assert.IsNotNull(lvl, $"Level at index {i} must be CarDominoLevelSO.");
                Assert.IsTrue(lvl.ValidateLevel(out string report), report);
            }
        }

        [Test]
        public void AntiSplitRule_NeverSplitsSameColorAcrossTwoEmptyColumns()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new CarColorType[0],
                    new CarColorType[0]
                },
                queue: new[]
                {
                    new[] { CarColorType.Red, CarColorType.Red },
                    new[] { CarColorType.Red, CarColorType.Red },
                    new[] { CarColorType.Red }
                });

            CarDominoSimulation sim = new CarDominoSimulation();
            sim.LoadLevel(level);

            Assert.IsTrue(sim.LaunchFromLane(0));
            Assert.IsTrue(sim.LaunchFromLane(1));

            // Advance until first car locks onto column 0
            for (int step = 0; step < 300; step++)
            {
                sim.Step(0.02f);
            }

            // Both cars must settle into the SAME column (index 0), never split into column 1
            Assert.AreEqual(2, sim.Columns[0].Cars.Count);
            Assert.AreEqual(0, sim.Columns[1].Cars.Count);
        }

        [Test]
        public void TopInBottomOut_PopsBottomCarAndClearsMatchingFive()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new[] { CarColorType.Pink, CarColorType.Pink, CarColorType.Pink, CarColorType.Pink, CarColorType.Blue },
                    new[] { CarColorType.Blue, CarColorType.Blue, CarColorType.Blue, CarColorType.Blue }
                },
                queue: new[]
                {
                    new[] { CarColorType.Pink }
                });

            CarDominoSimulation sim = new CarDominoSimulation();
            bool popped = false;
            int clears = 0;
            bool won = false;
            sim.OnPoppedOut += _ => popped = true;
            sim.OnColumnCleared += (_, _, _, _) => clears++;
            sim.OnGameWon += () => won = true;

            sim.LoadLevel(level);
            Assert.IsTrue(sim.LaunchFromLane(0));

            for (int step = 0; step < 600; step++)
            {
                sim.Step(0.02f);
            }

            Assert.IsTrue(popped, "Bottom Blue car should pop out when 5th Pink enters.");
            Assert.AreEqual(2, clears, "Both Pink and Blue lanes should clear 5-of-a-kind.");
            Assert.IsTrue(won, "Level should be won once all lanes are cleared.");
            Assert.AreEqual(GamePlayStatus.Won, sim.Status);
        }

        [Test]
        public void MysteryCar_RevealsUponCompletingLoopMerge()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new[] { CarColorType.Red, CarColorType.Red, CarColorType.Red, CarColorType.Red }
                },
                queue: new[]
                {
                    new[] { CarColorType.Red }
                },
                mysteryQueue: new[] { new CarGridCoordinate(0, 0) });

            CarDominoSimulation sim = new CarDominoSimulation();
            bool revealed = false;
            sim.OnMysteryRevealed += tc =>
            {
                revealed = true;
                Assert.IsFalse(tc.IsMystery);
            };

            sim.LoadLevel(level);
            Assert.IsTrue(sim.QueueLanes[0].Cars[0].IsMystery);
            Assert.IsTrue(sim.LaunchFromLane(0));

            for (int step = 0; step < 60; step++)
            {
                sim.Step(0.02f);
            }

            Assert.IsTrue(revealed, "Mystery car should reveal true color upon entering the loop.");
        }

        [Test]
        public void TrafficJam_TriggersLoseAfterDelayWhenTrackFullWithNoMatch()
        {
            // Column already holds Green, track receives 5 Reds when column is full? No: column 0 has 4 Blue + 1 Red at bottom?
            // If column 0 has 1 Green (non-full) and column 1 has 1 Yellow, and track has 5 Reds while no Red matches?
            // Wait: if columns are non-empty with other colors (no empty columns), Red cannot enter!
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new[] { CarColorType.Blue },
                    new[] { CarColorType.Green },
                    new[] { CarColorType.Yellow }
                },
                queue: new[]
                {
                    new[] { CarColorType.Red },
                    new[] { CarColorType.Red },
                    new[] { CarColorType.Red },
                    new[] { CarColorType.Red },
                    new[] { CarColorType.Red }
                });

            CarDominoSimulation sim = new CarDominoSimulation();
            bool lost = false;
            sim.OnGameLost += () => lost = true;
            sim.LoadLevel(level);

            for (int l = 0; l < 5; l++)
            {
                Assert.IsTrue(sim.LaunchFromLane(l));
            }

            for (int step = 0; step < 250; step++)
            {
                sim.Step(0.02f);
            }

            Assert.IsTrue(lost, "5 circling cars with no valid matching/empty lane should trigger Traffic Jam lose.");
            Assert.AreEqual(GamePlayStatus.Lost, sim.Status);
        }

        [Test]
        public void LinkedCars_BlockWhenBehindOtherCarAndLaunchTogetherWhenClear()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new[] { CarColorType.Blue, CarColorType.Blue, CarColorType.Blue, CarColorType.Blue },
                    new[] { CarColorType.Pink, CarColorType.Pink, CarColorType.Pink, CarColorType.Pink },
                    new[] { CarColorType.Green, CarColorType.Green, CarColorType.Green, CarColorType.Green }
                },
                queue: new[]
                {
                    new[] { CarColorType.Green, CarColorType.Pink },
                    new[] { CarColorType.Blue }
                },
                links: new[]
                {
                    new CarLinkPair(0, 1, 1, 0)
                });

            CarDominoSimulation sim = new CarDominoSimulation();
            bool blockedFired = false;
            sim.OnLaunchBlocked += _ => blockedFired = true;
            sim.LoadLevel(level);

            // Lane 1 is linked to Lane 0 row 1 (behind Green at row 0), so Lane 1 must be blocked
            Assert.IsFalse(sim.LaunchFromLane(1));
            Assert.IsTrue(blockedFired);

            // Launch Green at Lane 0 row 0 first
            Assert.IsTrue(sim.LaunchFromLane(0));
            // Wait until track has room (< 4 cars)
            for (int step = 0; step < 30; step++)
            {
                sim.Step(0.02f);
            }

            // Now both linked partners (Lane 0 row 0 Pink and Lane 1 row 0 Blue) are at front and launch together
            Assert.IsTrue(sim.LaunchFromLane(1));
            Assert.AreEqual(0, sim.QueueLanes[0].Cars.Count);
            Assert.AreEqual(0, sim.QueueLanes[1].Cars.Count);
        }

        [Test]
        public void AutoFastForward_Engages15xOnlyWhenQueueEmptyAndTrackOccupied()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new[] { CarColorType.Blue, CarColorType.Blue, CarColorType.Blue, CarColorType.Blue },
                    new[] { CarColorType.Pink, CarColorType.Pink, CarColorType.Pink, CarColorType.Pink },
                    new[] { CarColorType.Green, CarColorType.Green, CarColorType.Green, CarColorType.Green }
                },
                queue: new[]
                {
                    new[] { CarColorType.Blue, CarColorType.Pink },
                    new[] { CarColorType.Green }
                });

            CarDominoSimulation sim = new CarDominoSimulation();
            sim.LoadLevel(level);
            sim.Step(0.02f);
            Assert.AreEqual(1f, sim.SpeedMultiplier, 0.001f);

            // Launch from lane 0: lane 0 still has Pink and lane 1 has Green
            Assert.IsTrue(sim.LaunchFromLane(0));
            sim.Step(0.02f);
            Assert.AreEqual(1f, sim.SpeedMultiplier, 0.001f);

            // Drain remaining queued cars cleanly across steps
            for (int step = 0; step < 30; step++)
            {
                sim.Step(0.02f);
            }
            Assert.IsTrue(sim.LaunchFromLane(0));
            for (int step = 0; step < 30; step++)
            {
                sim.Step(0.02f);
            }
            Assert.IsTrue(sim.LaunchFromLane(1));

            // Queue is now empty and track has at least one active car -> 1.5x engaged
            sim.Step(0.02f);
            Assert.Greater(sim.TrackCars.Count, 0);
            Assert.AreEqual(1.5f, sim.SpeedMultiplier, 0.001f);
        }

        [Test]
        public void ShutterColumn_PrioritizesKeyColorAndUnlocksOnSettle()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new CarColorType[0],
                    new[] { CarColorType.Blue, CarColorType.Blue, CarColorType.Blue, CarColorType.Blue },
                    new[] { CarColorType.Green, CarColorType.Green, CarColorType.Green, CarColorType.Green }
                },
                queue: new[]
                {
                    new[] { CarColorType.Pink },
                    new[] { CarColorType.Blue },
                    new[] { CarColorType.Green }
                },
                shutters: new[]
                {
                    new CarShutterEntry(1, CarColorType.Pink)
                },
                levelNumber: 21);

            CarDominoSimulation sim = new CarDominoSimulation();
            bool unlockedFired = false;
            int unlockedCol = -1;
            CarColorType unlockedColor = default;
            sim.OnShutterUnlocked += (c, col, _) =>
            {
                unlockedFired = true;
                unlockedCol = c;
                unlockedColor = col;
            };

            sim.LoadLevel(level);
            Assert.IsTrue(sim.Columns[1].HasShutter);
            Assert.AreEqual(CarColorType.Pink, sim.Columns[1].ShutterColor);

            // Even with an empty open column 0, Pink must prioritize shuttered column 1
            Assert.AreEqual(1, sim.FindTargetColumnForColor(CarColorType.Pink));
            Assert.IsTrue(sim.LaunchFromLane(0));

            for (int step = 0; step < 250; step++)
            {
                sim.Step(0.02f);
            }

            Assert.IsTrue(unlockedFired, "Landing matching Pink car must unlock shuttered column 1.");
            Assert.AreEqual(1, unlockedCol);
            Assert.AreEqual(CarColorType.Pink, unlockedColor);
            Assert.IsFalse(sim.Columns[1].HasShutter);
        }

        [TestCase(6, false, false, false)]
        [TestCase(7, false, false, true)]
        [TestCase(13, false, false, true)]
        [TestCase(14, true, false, true)]
        [TestCase(21, true, false, true)]
        [TestCase(22, true, true, true)]
        public void Boosters_UnlockAtConfiguredLevels(int levelNumber, bool addSlot, bool eject, bool airLift)
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new[] { CarColorType.Blue, CarColorType.Blue, CarColorType.Blue, CarColorType.Blue }
                },
                queue: new[]
                {
                    new[] { CarColorType.Blue }
                },
                levelNumber: levelNumber);

            CarDominoSimulation sim = new CarDominoSimulation();
            sim.LoadLevel(level);

            Assert.AreEqual(addSlot, sim.IsBoosterUnlocked(BoosterType.AddSlot));
            Assert.AreEqual(eject, sim.IsBoosterUnlocked(BoosterType.EjectCol));
            Assert.AreEqual(airLift, sim.IsBoosterUnlocked(BoosterType.AnyQueue));
            Assert.AreEqual(addSlot || eject || airLift, sim.IsAnyBoosterUnlocked());
        }

        [Test]
        public void Booster_AirLift_LaunchesBuriedCarAndDetachesLinkPartner()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new[] { CarColorType.Blue, CarColorType.Blue, CarColorType.Blue, CarColorType.Blue },
                    new[] { CarColorType.Pink, CarColorType.Pink, CarColorType.Pink, CarColorType.Pink }
                },
                queue: new[]
                {
                    new[] { CarColorType.Pink, CarColorType.Blue },
                    new[] { CarColorType.Green }
                },
                links: new[]
                {
                    new CarLinkPair(0, 1, 1, 0)
                },
                levelNumber: 7);

            CarDominoSimulation sim = new CarDominoSimulation();
            sim.LoadLevel(level);

            Assert.IsTrue(sim.IsBoosterUnlocked(BoosterType.AnyQueue));
            int beforeCharges = sim.GetBoosterCharges(BoosterType.AnyQueue);
            Assert.Greater(beforeCharges, 0);

            Assert.IsTrue(sim.ActivateBooster(BoosterType.AnyQueue));
            Assert.AreEqual(BoosterType.AnyQueue, sim.ActiveBooster);

            // Air-lift buried Blue car at (lane 0, row 1) and verify linked partner at (lane 1, row 0) detaches
            Assert.IsTrue(sim.ExecuteAirLiftQueueCar(0, 1));
            Assert.AreEqual(BoosterType.None, sim.ActiveBooster);
            Assert.AreEqual(beforeCharges - 1, sim.GetBoosterCharges(BoosterType.AnyQueue));
            Assert.AreEqual(1, sim.TrackCars.Count);
            Assert.AreEqual(CarColorType.Blue, sim.TrackCars[0].Color);
            Assert.AreEqual(-1, sim.QueueLanes[1].Cars[0].LinkGroupId);
        }

        [Test]
        public void Booster_AddSlot_ExpandsMaxCapacityAndRescuesFullTrack()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new[] { CarColorType.Green, CarColorType.Green, CarColorType.Green, CarColorType.Green },
                    new[] { CarColorType.Green, CarColorType.Green, CarColorType.Green, CarColorType.Green }
                },
                queue: new[]
                {
                    new[] { CarColorType.Blue },
                    new[] { CarColorType.Blue },
                    new[] { CarColorType.Blue },
                    new[] { CarColorType.Blue },
                    new[] { CarColorType.Blue },
                    new[] { CarColorType.Pink }
                },
                levelNumber: 14);

            CarDominoSimulation sim = new CarDominoSimulation();
            sim.LoadLevel(level);

            Assert.IsTrue(sim.IsBoosterUnlocked(BoosterType.AddSlot));
            Assert.AreEqual(5, sim.MaxTrackCapacity);

            for (int l = 0; l < 5; l++)
            {
                Assert.IsTrue(sim.LaunchFromLane(l));
            }
            // Track is full (5/5), launching 6th car fails
            Assert.IsFalse(sim.LaunchFromLane(5));

            Assert.IsTrue(sim.ActivateBooster(BoosterType.AddSlot));
            Assert.AreEqual(6, sim.MaxTrackCapacity);
            Assert.IsTrue(sim.LaunchFromLane(5));
        }

        [Test]
        public void Booster_EjectCol_PopsFrontCarFromOpenLaneAndRejectsShutteredLane()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new[] { CarColorType.Blue, CarColorType.Blue, CarColorType.Blue, CarColorType.Pink },
                    new[] { CarColorType.Green, CarColorType.Green, CarColorType.Green, CarColorType.Green }
                },
                queue: new[]
                {
                    new[] { CarColorType.Blue }
                },
                shutters: new[]
                {
                    new CarShutterEntry(1, CarColorType.Blue)
                },
                levelNumber: 22);

            CarDominoSimulation sim = new CarDominoSimulation();
            sim.LoadLevel(level);

            Assert.IsTrue(sim.IsBoosterUnlocked(BoosterType.EjectCol));
            Assert.IsTrue(sim.ActivateBooster(BoosterType.EjectCol));
            Assert.AreEqual(BoosterType.EjectCol, sim.ActiveBooster);

            // Shuttered column 1 cannot be ejected
            Assert.IsFalse(sim.ExecuteEjectColumnFront(1));
            Assert.AreEqual(BoosterType.EjectCol, sim.ActiveBooster);

            // Open column 0 pops front (index 3 -> Pink)
            Assert.IsTrue(sim.ExecuteEjectColumnFront(0));
            Assert.AreEqual(BoosterType.None, sim.ActiveBooster);
            Assert.AreEqual(3, sim.Columns[0].Cars.Count);
            Assert.AreEqual(1, sim.TrackCars.Count);
            Assert.AreEqual(CarColorType.Pink, sim.TrackCars[0].Color);
        }

        [Test]
        public void ResponsiveCamera_FramesPlayfieldInsideSafeMarginsAcrossAllAspectRatios()
        {
            float[] aspects = { 9f / 21f, 9f / 16f, 3f / 4f, 4f / 3f, 16f / 9f, 21f / 9f };
            const float halfW = 5.16f;
            const float minZ = -8.25f;
            const float maxZ = 6.74f;
            const float maxY = 0.65f;

            GameObject camGo = new GameObject("TestCam");
            Camera cam = camGo.AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = 42f;

            try
            {
                for (int i = 0; i < aspects.Length; i++)
                {
                    float aspect = aspects[i];
                    float topMargin = aspect > 1f ? 0.11f : 0.10f;
                    float bottomMargin = aspect > 1f ? 0.21f : 0.18f;
                    float leftMargin = aspect > 1.5f ? 0.04f : 0f;
                    float rightMargin = aspect > 1.5f ? 0.04f : 0f;

                    CarDominoGameManager.SolveResponsiveCameraPose(
                        aspect,
                        42f,
                        leftMargin,
                        rightMargin,
                        bottomMargin,
                        topMargin,
                        halfW,
                        minZ,
                        maxZ,
                        maxY,
                        out Vector3 camPos,
                        out Vector3 lookTarget);

                    cam.aspect = aspect;
                    cam.transform.position = camPos;
                    cam.transform.LookAt(lookTarget, Vector3.up);

                    for (int ix = 0; ix < 2; ix++)
                    {
                        float x = ix == 0 ? -halfW : halfW;
                        for (int iy = 0; iy < 2; iy++)
                        {
                            float y = iy == 0 ? 0f : maxY;
                            for (int iz = 0; iz < 2; iz++)
                            {
                                float z = iz == 0 ? minZ : maxZ;
                                Vector3 vp = cam.WorldToViewportPoint(new Vector3(x, y, z));
                                Assert.Greater(vp.z, 1f, $"Aspect {aspect}: corner behind camera");
                                Assert.GreaterOrEqual(vp.x, leftMargin, $"Aspect {aspect}: corner clipped left ({vp.x})");
                                Assert.LessOrEqual(vp.x, 1f - rightMargin, $"Aspect {aspect}: corner clipped right ({vp.x})");
                                Assert.GreaterOrEqual(vp.y, bottomMargin, $"Aspect {aspect}: corner clipped bottom ({vp.y})");
                                Assert.LessOrEqual(vp.y, 1f - topMargin, $"Aspect {aspect}: corner clipped top ({vp.y})");
                            }
                        }
                    }
                }
            }
            finally
            {
                Object.DestroyImmediate(camGo);
            }
        }

        [Test]
        public void LinkedCars_TapBlockedBackCar_ShakesGroupInsteadOfLaunchingFrontCar()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new[] { CarColorType.Blue, CarColorType.Blue, CarColorType.Blue, CarColorType.Blue },
                    new[] { CarColorType.Pink, CarColorType.Pink, CarColorType.Pink, CarColorType.Pink }
                },
                queue: new[]
                {
                    new[] { CarColorType.Red, CarColorType.Blue },
                    new[] { CarColorType.Pink }
                },
                links: new[]
                {
                    new CarLinkPair(0, 1, 1, 0)
                });

            CarDominoSimulation sim = new CarDominoSimulation();
            bool blockedFired = false;
            sim.OnLaunchBlocked += _ => blockedFired = true;
            sim.LoadLevel(level);

            // Tapping blocked back-row car (lane 0, row 1) must NOT launch unrelated front car (lane 0, row 0)
            Assert.IsFalse(sim.TryLaunchCar(0, 1));
            Assert.IsTrue(blockedFired);
            Assert.AreEqual(2, sim.QueueLanes[0].Cars.Count);
            Assert.AreEqual(1, sim.QueueLanes[1].Cars.Count);
            Assert.AreEqual(0, sim.TrackCars.Count);
            Assert.Greater(sim.QueueLanes[0].Cars[1].ShakeTimer, 0f);
            Assert.Greater(sim.QueueLanes[1].Cars[0].ShakeTimer, 0f);
        }

        [Test]
        public void LinkedCars_TransitivePairs_MergeIntoSingleThreeCarGroup()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new[] { CarColorType.Blue, CarColorType.Blue, CarColorType.Blue, CarColorType.Blue },
                    new[] { CarColorType.Pink, CarColorType.Pink, CarColorType.Pink, CarColorType.Pink },
                    new[] { CarColorType.Green, CarColorType.Green, CarColorType.Green, CarColorType.Green }
                },
                queue: new[]
                {
                    new[] { CarColorType.Blue },
                    new[] { CarColorType.Pink },
                    new[] { CarColorType.Green }
                },
                links: new[]
                {
                    new CarLinkPair(0, 0, 1, 0),
                    new CarLinkPair(1, 0, 2, 0)
                });

            CarDominoSimulation sim = new CarDominoSimulation();
            sim.LoadLevel(level);

            int gid = sim.QueueLanes[0].Cars[0].LinkGroupId;
            Assert.Greater(gid, 0);
            Assert.AreEqual(gid, sim.QueueLanes[1].Cars[0].LinkGroupId);
            Assert.AreEqual(gid, sim.QueueLanes[2].Cars[0].LinkGroupId);

            Assert.IsTrue(sim.TryLaunchCar(1, 0));
            Assert.AreEqual(3, sim.TrackCars.Count);
            Assert.AreEqual(0, sim.QueueLanes[0].Cars.Count);
            Assert.AreEqual(0, sim.QueueLanes[1].Cars.Count);
            Assert.AreEqual(0, sim.QueueLanes[2].Cars.Count);
        }

        [Test]
        public void LinkedCars_DelayedPartner_RemainsVisibleAndHoldsTrailingQueue()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new[] { CarColorType.Blue, CarColorType.Blue, CarColorType.Blue, CarColorType.Blue },
                    new[] { CarColorType.Pink, CarColorType.Pink, CarColorType.Pink, CarColorType.Pink }
                },
                queue: new[]
                {
                    new[] { CarColorType.Blue },
                    new[] { CarColorType.Pink, CarColorType.Green }
                },
                links: new[]
                {
                    new CarLinkPair(0, 0, 1, 0)
                });

            CarDominoSimulation sim = new CarDominoSimulation();
            sim.LoadLevel(level);
            float partnerStartZ = sim.QueueLanes[0].Cars[0].Z;
            float trailingStartZ = sim.QueueLanes[1].Cars[1].Z;

            Assert.IsTrue(sim.TryLaunchCar(0, 0));
            Assert.AreEqual(2, sim.TrackCars.Count);

            // Traffic on the bottom road flows right, so the right-hand partner (lane 1) leaves first
            SimTrackCar leader = sim.TrackCars[0].SourceLane == 1 ? sim.TrackCars[0] : sim.TrackCars[1];
            SimTrackCar delayed = leader == sim.TrackCars[0] ? sim.TrackCars[1] : sim.TrackCars[0];
            Assert.AreEqual(0f, leader.LaunchDelay);
            Assert.AreEqual(0, delayed.SourceLane);
            Assert.Greater(delayed.LaunchDelay, 0f);
            Assert.Greater(delayed.LaunchLinkGroupId, 0);

            // Advance slightly while the delayed partner waits -> it stays visible in place and lane 1's trailing car stays held
            sim.Step(0.02f);
            Assert.Greater(sim.QueueLanes[1].Cars[0].HoldTimer, 0f);
            Assert.AreEqual(trailingStartZ, sim.QueueLanes[1].Cars[0].Z, 0.0001f);
            Assert.AreEqual(partnerStartZ, delayed.Position.z, 0.0001f);
        }

        [Test]
        public void DeepQueueLayout_SixRowsScaleWithoutOverlapAndFitBounds()
        {
            RTLevelSOHolder holder = AssetDatabase.LoadAssetAtPath<RTLevelSOHolder>("Assets/Resources/RTLevelSOHolder.asset");
            Assert.IsNotNull(holder);
            Assert.AreEqual(30, holder.levels.Count);

            CarDominoLevelSO lvl15 = holder.levels[14] as CarDominoLevelSO;
            CarDominoLevelSO lvl20 = holder.levels[19] as CarDominoLevelSO;
            CarDominoLevelSO lvl30 = holder.levels[29] as CarDominoLevelSO;
            Assert.IsNotNull(lvl15);
            Assert.IsNotNull(lvl20);
            Assert.IsNotNull(lvl30);
            Assert.AreEqual("THE GAUNTLET", lvl15.LevelTitle);
            Assert.AreEqual("PRESSURE COOKER", lvl20.LevelTitle);
            Assert.AreEqual("ULTIMATE FINALE", lvl30.LevelTitle);

            CarDominoSimulation sim = new CarDominoSimulation();
            sim.LoadLevel(lvl20);

            DominoWorldLayout layout = sim.Layout;
            Assert.AreEqual(6, layout.MaxQueueDepth);
            Assert.Greater(layout.QueueRowStep, layout.QueueCarLength, "3D Option A spacing must prevent bumper overlap.");
            float deepestZ = sim.QueueLanes[0].Cars[5].Z;
            Assert.Greater(deepestZ, -10.5f, "6-row queue must compress tightly without excessive Z extension.");
            Assert.AreEqual(40, sim.TotalInitialCars);

            sim.LoadLevel(lvl30);
            Assert.AreEqual(50, sim.TotalInitialCars);
        }

        [Test]
        public void FullColumnBusyPopSpot_CarWaitsAndEntersWithoutExtraLoop()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new[] { CarColorType.Red, CarColorType.Red, CarColorType.Red, CarColorType.Red, CarColorType.Blue },
                    new[] { CarColorType.Green, CarColorType.Green, CarColorType.Green, CarColorType.Green },
                    new[] { CarColorType.Blue, CarColorType.Blue, CarColorType.Blue, CarColorType.Blue }
                },
                queue: new[]
                {
                    new[] { CarColorType.Red },
                    new[] { CarColorType.Green }
                });

            CarDominoSimulation sim = new CarDominoSimulation();
            int cleared = 0;
            sim.OnColumnCleared += (_, _, _, _) => cleared++;
            sim.LoadLevel(level);

            // Launch Green first so it loops onto the bottom-left straight right as Red reaches Column 0
            Assert.IsTrue(sim.LaunchFromLane(1));
            for (int step = 0; step < 85; step++)
            {
                sim.Step(0.02f);
            }

            Assert.IsTrue(sim.LaunchFromLane(0));

            // 1st pass to Column 0 takes ~1.9s at 1.5x speed; a missed loop would add ~3.2s
            for (int step = 0; step < 140 && cleared == 0; step++)
            {
                sim.Step(0.02f);
            }

            Assert.GreaterOrEqual(cleared, 1, "Red car should wait briefly if pop spot is busy and enter Column 0 on its first pass.");
        }

        [Test]
        public void ShutterTargetedByFirstCar_SecondMatchingCarWaitsAndDoesNotSplit()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new CarColorType[0],
                    new CarColorType[0]
                },
                queue: new[]
                {
                    new[] { CarColorType.Pink },
                    new[] { CarColorType.Pink },
                    new[] { CarColorType.Yellow }
                },
                shutters: new[]
                {
                    new CarShutterEntry(1, CarColorType.Pink)
                });

            CarDominoSimulation sim = new CarDominoSimulation();
            sim.LoadLevel(level);

            Assert.IsTrue(sim.LaunchFromLane(0));
            for (int step = 0; step < 5; step++)
            {
                sim.Step(0.02f);
            }

            Assert.IsTrue(sim.LaunchFromLane(1));

            for (int step = 0; step < 300; step++)
            {
                sim.Step(0.02f);
            }

            Assert.IsFalse(sim.Columns[1].HasShutter);
            Assert.AreEqual(2, sim.Columns[1].Cars.Count, "Both Pink cars should settle in the unlocked shutter column.");
            Assert.AreEqual(0, sim.Columns[0].Cars.Count, "Second Pink car must not split into the empty column while shutter is targeted.");
        }

        [Test]
        public void FastForwardOvershootAtColumnZero_StillDetectsAndEnters()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new[] { CarColorType.Red, CarColorType.Red, CarColorType.Red, CarColorType.Red },
                    new[] { CarColorType.Green, CarColorType.Green, CarColorType.Green, CarColorType.Green },
                    new[] { CarColorType.Blue, CarColorType.Blue, CarColorType.Blue, CarColorType.Blue },
                    new[] { CarColorType.Yellow, CarColorType.Yellow, CarColorType.Yellow, CarColorType.Yellow },
                    new[] { CarColorType.Pink, CarColorType.Pink, CarColorType.Pink, CarColorType.Pink }
                },
                queue: new[]
                {
                    new[] { CarColorType.Red }
                });

            CarDominoSimulation sim = new CarDominoSimulation();
            int cleared = 0;
            sim.OnColumnCleared += (_, _, _, _) => cleared++;
            sim.LoadLevel(level);

            Assert.IsTrue(sim.LaunchFromLane(0));

            // Large 0.05s steps at 1.5x fast-forward advance S by ~0.44 per step (> 0.35f)
            for (int step = 0; step < 60 && cleared == 0; step++)
            {
                sim.Step(0.05f);
            }

            Assert.AreEqual(1, cleared, "Column 0 at TopEndS must still be detected on first pass during 1.5x fast-forward.");
        }

        [Test]
        public void TrackSpacing_ScalesWithMaxTrackCapacity()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new[] { CarColorType.Red, CarColorType.Red, CarColorType.Red, CarColorType.Red }
                },
                queue: new[]
                {
                    new[] { CarColorType.Blue }
                },
                levelNumber: 14);

            CarDominoSimulation sim = new CarDominoSimulation();
            sim.LoadLevel(level);

            float cap5Offset = sim.CapacityTrackOffset;
            Assert.Greater(cap5Offset, sim.Layout.MinTrackGap);

            Assert.IsTrue(sim.ActivateBooster(BoosterType.AddSlot));
            float cap6Offset = sim.CapacityTrackOffset;
            Assert.Less(cap6Offset, cap5Offset, "Car-to-car track offset should tighten when max track capacity expands to 6.");

            Assert.IsTrue(sim.ActivateBooster(BoosterType.AddSlot));
            float cap7Offset = sim.CapacityTrackOffset;
            Assert.Less(cap7Offset, cap6Offset, "Car-to-car track offset should tighten further when max track capacity expands to 7.");
        }

        [Test]
        public void TopRightFullColumn_WaitsForMovingBottomTrafficAndEntersFirstPass()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new[] { CarColorType.Green, CarColorType.Green, CarColorType.Green, CarColorType.Green },
                    new[] { CarColorType.Blue, CarColorType.Blue, CarColorType.Blue, CarColorType.Blue },
                    new[] { CarColorType.Yellow, CarColorType.Yellow, CarColorType.Yellow, CarColorType.Yellow },
                    new[] { CarColorType.Pink, CarColorType.Pink, CarColorType.Pink, CarColorType.Pink },
                    new[] { CarColorType.Red, CarColorType.Red, CarColorType.Red, CarColorType.Red, CarColorType.Green }
                },
                queue: new[]
                {
                    new[] { CarColorType.Red },
                    new[] { CarColorType.Pink },
                    new[] { CarColorType.Blue },
                    new[] { CarColorType.Yellow }
                });

            CarDominoSimulation sim = new CarDominoSimulation();
            int cleared = 0;
            sim.OnColumnCleared += (_, _, _, _) => cleared++;
            sim.LoadLevel(level);

            // Stream 2 non-matching cars along the bottom-right corner before Red reaches top-right Column 4
            Assert.IsTrue(sim.LaunchFromLane(1));
            for (int s = 0; s < 15; s++) sim.Step(0.02f);
            Assert.IsTrue(sim.LaunchFromLane(2));
            for (int s = 0; s < 15; s++) sim.Step(0.02f);

            // Launch Red; it reaches Column 4 while Pink/Blue traffic crosses bottom-right popTargetS (> 0.8s)
            Assert.IsTrue(sim.LaunchFromLane(0));
            for (int s = 0; s < 220 && cleared == 0; s++)
            {
                sim.Step(0.02f);
            }

            Assert.GreaterOrEqual(cleared, 1, "Red should wait cleanly at top-right Column 4 for moving bottom traffic and clear on first pass.");
        }

        [Test]
        public void TwoMatchingNonEmptyColumns_CarEntersTopRightColumnFirst()
        {
            CarDominoLevelSO level = CreateMemoryLevel(
                columns: new[]
                {
                    new[] { CarColorType.Red, CarColorType.Blue },
                    new[] { CarColorType.Green, CarColorType.Green, CarColorType.Green, CarColorType.Green },
                    new[] { CarColorType.Yellow, CarColorType.Yellow, CarColorType.Yellow, CarColorType.Yellow },
                    new[] { CarColorType.Pink, CarColorType.Pink, CarColorType.Pink, CarColorType.Pink },
                    new[] { CarColorType.Red, CarColorType.Red, CarColorType.Red, CarColorType.Red }
                },
                queue: new[]
                {
                    new[] { CarColorType.Red }
                });

            CarDominoSimulation sim = new CarDominoSimulation();
            int clearedCol = -1;
            sim.OnColumnCleared += (colIdx, _, _, _) => clearedCol = colIdx;
            sim.LoadLevel(level);

            Assert.IsTrue(sim.LaunchFromLane(0));
            for (int s = 0; s < 180 && clearedCol == -1; s++)
            {
                sim.Step(0.02f);
            }

            Assert.AreEqual(4, clearedCol, "Car driving right-to-left should enter matching top-right Column 4 first.");
        }

        // ========================= PRIVATE METHODS =======================

        private static CarDominoLevelSO CreateMemoryLevel(
            CarColorType[][] columns,
            CarColorType[][] queue,
            CarLinkPair[] links = null,
            CarGridCoordinate[] mysteryCols = null,
            CarGridCoordinate[] mysteryQueue = null,
            CarShutterEntry[] shutters = null,
            int levelNumber = 1)
        {
            CarDominoLevelSO so = ScriptableObject.CreateInstance<CarDominoLevelSO>();
            List<CarLaneDefinition> colDefs = new List<CarLaneDefinition>();
            for (int i = 0; i < columns.Length; i++)
            {
                CarLaneDefinition def = new CarLaneDefinition();
                def.SetCars(new List<CarColorType>(columns[i]));
                colDefs.Add(def);
            }

            List<CarLaneDefinition> qDefs = new List<CarLaneDefinition>();
            for (int i = 0; i < queue.Length; i++)
            {
                CarLaneDefinition def = new CarLaneDefinition();
                def.SetCars(new List<CarColorType>(queue[i]));
                qDefs.Add(def);
            }

            so.SetImportedData(
                levelNumber,
                "TEST",
                5,
                colDefs,
                qDefs,
                links != null ? new List<CarLinkPair>(links) : new List<CarLinkPair>(),
                mysteryCols != null ? new List<CarGridCoordinate>(mysteryCols) : new List<CarGridCoordinate>(),
                mysteryQueue != null ? new List<CarGridCoordinate>(mysteryQueue) : new List<CarGridCoordinate>(),
                shutters != null ? new List<CarShutterEntry>(shutters) : new List<CarShutterEntry>());

            return so;
        }
    }
}
