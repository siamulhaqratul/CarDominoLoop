using System.Collections.Generic;
using UnityEngine;

namespace CarDominoLoop
{
    public class LinkRodView : MonoBehaviour
    {
        // =================== PRIVATE/PROTECTED FIELDS ====================

        private CarColorPaletteSO _palette;
        private MaterialFactory _materials;
        private readonly List<RodInstance> _pool = new List<RodInstance>();

        // ========================= PUBLIC METHODS ========================

        public void Initialize(CarColorPaletteSO palette, MaterialFactory materials)
        {
            _palette = palette;
            _materials = materials;
        }

        public void SyncLinks(IReadOnlyList<SimQueueLane> queueLanes)
        {
            Dictionary<int, List<EndpointInfo>> groups = new Dictionary<int, List<EndpointInfo>>();
            for (int l = 0; l < queueLanes.Count; l++)
            {
                SimQueueLane lane = queueLanes[l];
                for (int r = 0; r < lane.Cars.Count; r++)
                {
                    SimQueueCar car = lane.Cars[r];
                    if (car.LinkGroupId != -1)
                    {
                        if (!groups.TryGetValue(car.LinkGroupId, out List<EndpointInfo> list))
                        {
                            list = new List<EndpointInfo>(2);
                            groups[car.LinkGroupId] = list;
                        }

                        float shakeX = car.ShakeTimer > 0f ? Mathf.Sin(car.ShakeTimer * 55f) * 0.12f : 0f;
                        list.Add(new EndpointInfo
                        {
                            Position = new Vector3(lane.X + shakeX, 0.56f, car.Z),
                            Color = car.Color,
                            IsMystery = car.IsMystery
                        });
                    }
                }
            }

            int activeIdx = 0;
            foreach (List<EndpointInfo> endpoints in groups.Values)
            {
                if (endpoints.Count < 2)
                {
                    continue;
                }

                RodInstance rod = GetOrCreateRod(activeIdx++);
                rod.Root.SetActive(true);

                EndpointInfo a = endpoints[0];
                EndpointInfo b = endpoints[1];
                bool useMysteryDisguise = a.IsMystery || b.IsMystery;
                CarColorType rodColorKey = useMysteryDisguise ? CarColorType.Mystery : a.Color;
                CarColorSwatch swatch = _palette.GetSwatch(rodColorKey);

                Material mainMat = _materials.GetLitMaterial($"Link_Main_{rodColorKey}", swatch.MainBody, 0.6f);
                Material darkMat = _materials.GetLitMaterial($"Link_Dark_{rodColorKey}", swatch.DarkChassis, 0.4f);

                Vector3 mid = (a.Position + b.Position) * 0.5f;
                Vector3 delta = b.Position - a.Position;
                float dist = delta.magnitude;
                Quaternion rot = dist > 0.001f ? Quaternion.LookRotation(delta.normalized, Vector3.up) : Quaternion.identity;

                rod.OuterRod.position = mid;
                rod.OuterRod.rotation = rot;
                rod.OuterRod.localScale = new Vector3(0.24f, 0.10f, dist);

                rod.InnerRod.position = mid + Vector3.up * 0.02f;
                rod.InnerRod.rotation = rot;
                rod.InnerRod.localScale = new Vector3(0.14f, 0.10f, dist);
                rod.InnerRodRenderer.sharedMaterial = mainMat;

                rod.PinARim.position = a.Position;
                rod.PinACore.position = a.Position + Vector3.up * 0.025f;
                rod.PinACoreRenderer.sharedMaterial = darkMat;

                rod.PinBRim.position = b.Position;
                rod.PinBCore.position = b.Position + Vector3.up * 0.025f;
                rod.PinBCoreRenderer.sharedMaterial = darkMat;
            }

            for (int i = activeIdx; i < _pool.Count; i++)
            {
                _pool[i].Root.SetActive(false);
            }
        }

        // ========================= PRIVATE METHODS =======================

        private RodInstance GetOrCreateRod(int index)
        {
            while (_pool.Count <= index)
            {
                _pool.Add(CreateRodInstance(_pool.Count));
            }

            return _pool[index];
        }

        private RodInstance CreateRodInstance(int index)
        {
            Material creamMat = _materials.GetLitMaterial("Link_Cream", new Color(0.969f, 0.906f, 0.859f), 0.35f);
            GameObject root = new GameObject($"LinkRod_{index}");
            root.transform.SetParent(transform, false);

            GameObject outer = CreatePrimitive(PrimitiveType.Cube, "OuterRod", root.transform, creamMat);
            GameObject inner = CreatePrimitive(PrimitiveType.Cube, "InnerRod", root.transform, creamMat);
            GameObject pinARim = CreatePrimitive(PrimitiveType.Cylinder, "PinARim", root.transform, creamMat);
            pinARim.transform.localScale = new Vector3(0.30f, 0.07f, 0.30f);
            GameObject pinACore = CreatePrimitive(PrimitiveType.Cylinder, "PinACore", root.transform, creamMat);
            pinACore.transform.localScale = new Vector3(0.16f, 0.08f, 0.16f);

            GameObject pinBRim = CreatePrimitive(PrimitiveType.Cylinder, "PinBRim", root.transform, creamMat);
            pinBRim.transform.localScale = new Vector3(0.30f, 0.07f, 0.30f);
            GameObject pinBCore = CreatePrimitive(PrimitiveType.Cylinder, "PinBCore", root.transform, creamMat);
            pinBCore.transform.localScale = new Vector3(0.16f, 0.08f, 0.16f);

            return new RodInstance
            {
                Root = root,
                OuterRod = outer.transform,
                InnerRod = inner.transform,
                InnerRodRenderer = inner.GetComponent<Renderer>(),
                PinARim = pinARim.transform,
                PinACore = pinACore.transform,
                PinACoreRenderer = pinACore.GetComponent<Renderer>(),
                PinBRim = pinBRim.transform,
                PinBCore = pinBCore.transform,
                PinBCoreRenderer = pinBCore.GetComponent<Renderer>()
            };
        }

        private static GameObject CreatePrimitive(PrimitiveType type, string objName, Transform parent, Material mat)
        {
            GameObject go = GameObject.CreatePrimitive(type);
            go.name = objName;
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(parent, false);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            return go;
        }

        private struct EndpointInfo
        {
            public Vector3 Position;
            public CarColorType Color;
            public bool IsMystery;
        }

        private class RodInstance
        {
            public GameObject Root;
            public Transform OuterRod;
            public Transform InnerRod;
            public Renderer InnerRodRenderer;
            public Transform PinARim;
            public Transform PinACore;
            public Renderer PinACoreRenderer;
            public Transform PinBRim;
            public Transform PinBCore;
            public Renderer PinBCoreRenderer;
        }
    }
}
