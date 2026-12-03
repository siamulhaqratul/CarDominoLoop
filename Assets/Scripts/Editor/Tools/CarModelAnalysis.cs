using UnityEngine;

namespace CarDominoLoop.Editor
{
    public class CarModelAnalysis
    {
        // =========================== PROPERTIES ==========================

        public bool IsValid { get; set; }
        public string Error { get; set; }
        public int IslandCount { get; set; }
        public Vector3 ModelSize { get; set; }
        public float WheelRadius { get; set; }
        public float AxleHeight { get; set; }
        public Vector3[] WheelCenters { get; set; }
        public Vector3 EyesPosition { get; set; }
        public Vector3 EyesNormal { get; set; }
        public float EyesWidth { get; set; }
        public Vector3 RoofCenter { get; set; }
        public string RegionSummary { get; set; }
        public Mesh BodyMesh { get; set; }
        public Mesh[] WheelMeshes { get; set; }
    }
}
