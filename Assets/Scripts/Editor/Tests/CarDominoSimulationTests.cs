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

        // ========================= PRIVATE METHODS =======================

        private static CarDominoLevelSO CreateMemoryLevel(
            CarColorType[][] columns,
            CarColorType[][] queue,
            CarLinkPair[] links = null,
            CarGridCoordinate[] mysteryCols = null,
            CarGridCoordinate[] mysteryQueue = null)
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
                1,
                "TEST",
                5,
                colDefs,
                qDefs,
                links != null ? new List<CarLinkPair>(links) : new List<CarLinkPair>(),
                mysteryCols != null ? new List<CarGridCoordinate>(mysteryCols) : new List<CarGridCoordinate>(),
                mysteryQueue != null ? new List<CarGridCoordinate>(mysteryQueue) : new List<CarGridCoordinate>());

            return so;
        }
    }
}
