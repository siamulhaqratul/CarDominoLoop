using System.Collections.Generic;
using System.Text;
using NUnit.Framework;
using UnityEditor;
using UnityEngine;

namespace CarDominoLoop.Tests
{
    public class CarOverlapTests
    {
        // =========================== CONSTANTS ===========================

        private const string HOLDER_PATH = "Assets/Resources/RTLevelSOHolder.asset";
        private const float STEP_SECONDS = 0.02f;
        private const int MAX_STEPS = 4000;
        private const int TAP_INTERVAL_STEPS = 12;
        private const int RANDOM_SEED = 1234;
        private const float FOOTPRINT_SHRINK = 0.92f;
        private const float ALLOWED_PENETRATION = 0.04f;

        // ========================= PUBLIC METHODS ========================

        [Test]
        public void CarsNeverOverlap_WhilePlayingEveryLevel()
        {
            RTLevelSOHolder holder = AssetDatabase.LoadAssetAtPath<RTLevelSOHolder>(HOLDER_PATH);
            Assert.IsNotNull(holder, "RTLevelSOHolder.asset must exist.");

            Dictionary<string, OverlapStat> stats = new Dictionary<string, OverlapStat>();
            for (int levelIndex = 0; levelIndex < holder.levels.Count; levelIndex++)
            {
                CarDominoLevelSO level = holder.levels[levelIndex] as CarDominoLevelSO;
                RunLevel(level, levelIndex + 1, stats);
            }

            StringBuilder report = new StringBuilder();
            foreach (KeyValuePair<string, OverlapStat> entry in stats)
            {
                report.AppendLine($"{entry.Key}: frames={entry.Value.Frames} maxDepth={entry.Value.MaxDepth:F3} first=L{entry.Value.FirstLevel} worst: {entry.Value.FirstDetail}");
            }

            Debug.Log($"[CarOverlapTests] Overlap report:\n{(report.Length > 0 ? report.ToString() : "none")}");
            Assert.AreEqual(0, stats.Count, $"Cars overlapped:\n{report}");
        }

        // ========================= PRIVATE METHODS =======================

        private static void RunLevel(CarDominoLevelSO level, int levelNumber, Dictionary<string, OverlapStat> stats)
        {
            CarDominoSimulation sim = new CarDominoSimulation();
            sim.LoadLevel(level);
            System.Random random = new System.Random(RANDOM_SEED + levelNumber);
            List<Footprint> footprints = new List<Footprint>();

            for (int step = 0; step < MAX_STEPS && sim.Status == GamePlayStatus.Playing; step++)
            {
                if (step % TAP_INTERVAL_STEPS == 0 && sim.QueueLanes.Count > 0)
                {
                    sim.LaunchFromLane(random.Next(sim.QueueLanes.Count));
                }

                sim.Step(STEP_SECONDS);
                CollectFootprints(sim, footprints);
                CheckPairs(footprints, levelNumber, stats);
            }
        }

        private static void CollectFootprints(CarDominoSimulation sim, List<Footprint> footprints)
        {
            footprints.Clear();
            DominoWorldLayout layout = sim.Layout;

            foreach (SimQueueLane lane in sim.QueueLanes)
            {
                foreach (SimQueueCar car in lane.Cars)
                {
                    footprints.Add(new Footprint("Queue", car.Id, new Vector2(lane.X, car.Z), Vector2.up, layout.QueueCarWidth, layout.QueueCarLength));
                }
            }

            foreach (SimColumn column in sim.Columns)
            {
                foreach (SimParkedCar car in column.Cars)
                {
                    footprints.Add(new Footprint("Column", car.Id, new Vector2(column.X, car.Z), Vector2.up, layout.CarWidth * car.Scale, layout.CarLength * car.Scale));
                }
            }

            foreach (SimTrackCar car in sim.TrackCars)
            {
                Vector2 forward = new Vector2(car.Forward.x, car.Forward.z);
                if (forward.sqrMagnitude < 1e-4f)
                {
                    forward = Vector2.up;
                }

                if (car.IsAirLifted && car.Phase == CarTransitPhase.Launching)
                {
                    continue;
                }

                float sizeBlend = 1f;
                if (car.Phase == CarTransitPhase.Launching)
                {
                    sizeBlend = 1f - Mathf.Pow(1f - Mathf.Clamp01(car.T), 3f);
                }

                float width = Mathf.Lerp(layout.QueueCarWidth, layout.CarWidth, sizeBlend);
                float length = Mathf.Lerp(layout.QueueCarLength, layout.CarLength, sizeBlend);
                footprints.Add(new Footprint(car.Phase.ToString(), car.Id, new Vector2(car.Position.x, car.Position.z), forward.normalized, width, length,
                    $"T={car.T:F2} S={car.S:F2} tS={car.TargetS:F2} lane={car.SourceLane} grp={car.LaunchLinkGroupId} delay={car.LaunchDelay:F2}"));
            }
        }

        private static void CheckPairs(List<Footprint> footprints, int levelNumber, Dictionary<string, OverlapStat> stats)
        {
            for (int i = 0; i < footprints.Count; i++)
            {
                for (int j = i + 1; j < footprints.Count; j++)
                {
                    Footprint a = footprints[i];
                    Footprint b = footprints[j];
                    if (a.Id == b.Id)
                    {
                        continue;
                    }

                    float depth = Penetration(a, b);
                    if (depth <= ALLOWED_PENETRATION)
                    {
                        continue;
                    }

                    string key = string.CompareOrdinal(a.Kind, b.Kind) <= 0 ? $"{a.Kind} vs {b.Kind}" : $"{b.Kind} vs {a.Kind}";
                    if (!stats.TryGetValue(key, out OverlapStat stat))
                    {
                        stat = new OverlapStat { FirstLevel = levelNumber, FirstDetail = $"A[{a.Info}] B[{b.Info}] depth={depth:F2}" };
                        stats[key] = stat;
                    }

                    stat.Frames++;
                    if (depth > stat.MaxDepth)
                    {
                        stat.MaxDepth = depth;
                        stat.FirstDetail = $"L{levelNumber} A[{a.Info}] B[{b.Info}]";
                    }
                }
            }
        }

        private static float Penetration(Footprint a, Footprint b)
        {
            Vector2[] axes = { a.Forward, a.Right, b.Forward, b.Right };
            float minOverlap = float.MaxValue;
            foreach (Vector2 axis in axes)
            {
                a.Project(axis, out float aMin, out float aMax);
                b.Project(axis, out float bMin, out float bMax);
                float overlap = Mathf.Min(aMax, bMax) - Mathf.Max(aMin, bMin);
                if (overlap <= 0f)
                {
                    return 0f;
                }

                minOverlap = Mathf.Min(minOverlap, overlap);
            }

            return minOverlap;
        }

        private class OverlapStat
        {
            public int Frames;
            public float MaxDepth;
            public int FirstLevel;
            public string FirstDetail;
        }

        private readonly struct Footprint
        {
            public readonly string Kind;
            public readonly int Id;
            public readonly Vector2 Center;
            public readonly Vector2 Forward;
            public readonly Vector2 Right;
            public readonly float HalfWidth;
            public readonly float HalfLength;
            public readonly string Info;

            public Footprint(string kind, int id, Vector2 center, Vector2 forward, float width, float length, string info = "")
            {
                Info = $"{kind}#{id} pos=({center.x:F2},{center.y:F2}) {info}";
                Kind = kind;
                Id = id;
                Center = center;
                Forward = forward;
                Right = new Vector2(forward.y, -forward.x);
                HalfWidth = width * 0.5f * FOOTPRINT_SHRINK;
                HalfLength = length * 0.5f * FOOTPRINT_SHRINK;
            }

            public void Project(Vector2 axis, out float min, out float max)
            {
                float center = Vector2.Dot(Center, axis);
                float extent = Mathf.Abs(Vector2.Dot(Forward, axis)) * HalfLength + Mathf.Abs(Vector2.Dot(Right, axis)) * HalfWidth;
                min = center - extent;
                max = center + extent;
            }
        }
    }
}
