using System.Collections.Generic;
using UnityEngine;

namespace CarDominoLoop
{
    public class LinkRodView : MonoBehaviour
    {
        private const float ROOF_PIN_Y = 0.395f;
        private const float VERTICAL_HITCH_Y = 0.26f;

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

        public void SyncLinks(
            IReadOnlyList<SimQueueLane> queueLanes,
            IReadOnlyList<SimTrackCar> trackCars = null,
            float queueCarLength = 1.37f)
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
                            BasePos = new Vector3(lane.X + shakeX, 0f, car.Z),
                            Forward = Vector3.forward,
                            Color = car.Color,
                            IsMystery = car.IsMystery,
                            IsLaunching = false,
                            LaunchT = 0f
                        });
                    }
                }
            }

            if (trackCars != null)
            {
                for (int i = 0; i < trackCars.Count; i++)
                {
                    SimTrackCar tc = trackCars[i];
                    if (tc.Phase != CarTransitPhase.Launching || tc.LaunchLinkGroupId == -1 || tc.T >= 0.84f)
                    {
                        continue;
                    }

                    int launchKey = -tc.LaunchLinkGroupId;
                    if (!groups.TryGetValue(launchKey, out List<EndpointInfo> list))
                    {
                        list = new List<EndpointInfo>(2);
                        groups[launchKey] = list;
                    }

                    Vector3 fwd = tc.Forward.sqrMagnitude > 0.001f ? tc.Forward.normalized : Vector3.forward;
                    list.Add(new EndpointInfo
                    {
                        BasePos = tc.Position + new Vector3(0f, 0.08f, 0f),
                        Forward = fwd,
                        Color = tc.Color,
                        IsMystery = tc.IsMystery,
                        IsLaunching = true,
                        LaunchT = tc.T
                    });
                }
            }

            int activeIdx = 0;
            foreach (List<EndpointInfo> endpoints in groups.Values)
            {
                if (endpoints.Count < 2)
                {
                    continue;
                }

                for (int k = 0; k < endpoints.Count - 1; k++)
                {
                    EndpointInfo a = endpoints[k];
                    EndpointInfo b = endpoints[k + 1];

                    ComputeAttachPoints(a, b, queueCarLength, out Vector3 posA, out Vector3 posB);

                    float maxLaunchT = Mathf.Max(a.IsLaunching ? a.LaunchT : 0f, b.IsLaunching ? b.LaunchT : 0f);
                    float widthScale = (a.IsLaunching || b.IsLaunching)
                        ? Mathf.Clamp01(1f - Mathf.InverseLerp(0.55f, 0.84f, maxLaunchT))
                        : 1f;
                    if (widthScale <= 0.04f)
                    {
                        continue;
                    }

                    RodInstance rod = GetOrCreateRod(activeIdx++);
                    rod.Root.SetActive(true);

                    bool useMysteryDisguise = a.IsMystery || b.IsMystery;
                    CarColorType colorA = useMysteryDisguise ? CarColorType.Mystery : a.Color;
                    CarColorType colorB = useMysteryDisguise ? CarColorType.Mystery : b.Color;

                    CarColorSwatch swatchA = _palette.GetSwatch(colorA);
                    CarColorSwatch swatchB = _palette.GetSwatch(colorB);

                    Material mainMatA = _materials.GetLitMaterial($"Link_Main_{colorA}", swatchA.MainBody, 0.6f);
                    Material darkMatA = _materials.GetLitMaterial($"Link_Dark_{colorA}", swatchA.DarkChassis, 0.4f);
                    Material mainMatB = _materials.GetLitMaterial($"Link_Main_{colorB}", swatchB.MainBody, 0.6f);
                    Material darkMatB = _materials.GetLitMaterial($"Link_Dark_{colorB}", swatchB.DarkChassis, 0.4f);

                    Vector3 mid = (posA + posB) * 0.5f;
                    Vector3 delta = posB - posA;
                    float dist = delta.magnitude;
                    float halfDist = dist * 0.5f;
                    Quaternion rot = dist > 0.001f ? Quaternion.LookRotation(delta.normalized, Vector3.up) : Quaternion.identity;

                    rod.OuterRod.position = mid;
                    rod.OuterRod.rotation = rot;
                    rod.OuterRod.localScale = new Vector3(0.20f * widthScale, 0.08f * widthScale, dist);

                    rod.InnerRodA.position = (posA + mid) * 0.5f + Vector3.up * (0.018f * widthScale);
                    rod.InnerRodA.rotation = rot;
                    rod.InnerRodA.localScale = new Vector3(0.115f * widthScale, 0.08f * widthScale, halfDist);
                    rod.InnerRodARenderer.sharedMaterial = mainMatA;

                    rod.InnerRodB.position = (mid + posB) * 0.5f + Vector3.up * (0.018f * widthScale);
                    rod.InnerRodB.rotation = rot;
                    rod.InnerRodB.localScale = new Vector3(0.115f * widthScale, 0.08f * widthScale, halfDist);
                    rod.InnerRodBRenderer.sharedMaterial = mainMatB;

                    Vector3 pinScaleRim = new Vector3(0.24f * widthScale, 0.055f * widthScale, 0.24f * widthScale);
                    Vector3 pinScaleCore = new Vector3(0.13f * widthScale, 0.065f * widthScale, 0.13f * widthScale);

                    rod.PinARim.position = posA;
                    rod.PinARim.localScale = pinScaleRim;
                    rod.PinACore.position = posA + Vector3.up * (0.02f * widthScale);
                    rod.PinACore.localScale = pinScaleCore;
                    rod.PinACoreRenderer.sharedMaterial = darkMatA;

                    rod.PinBRim.position = posB;
                    rod.PinBRim.localScale = pinScaleRim;
                    rod.PinBCore.position = posB + Vector3.up * (0.02f * widthScale);
                    rod.PinBCore.localScale = pinScaleCore;
                    rod.PinBCoreRenderer.sharedMaterial = darkMatB;
                }
            }

            for (int i = activeIdx; i < _pool.Count; i++)
            {
                _pool[i].Root.SetActive(false);
            }
        }

        // ========================= PRIVATE METHODS =======================

        private static void ComputeAttachPoints(
            EndpointInfo a,
            EndpointInfo b,
            float queueCarLength,
            out Vector3 posA,
            out Vector3 posB)
        {
            if (!a.IsLaunching && !b.IsLaunching && Mathf.Abs(a.BasePos.x - b.BasePos.x) < 0.15f)
            {
                float hitchZ = queueCarLength * 0.34f;
                if (a.BasePos.z >= b.BasePos.z)
                {
                    posA = new Vector3(a.BasePos.x, VERTICAL_HITCH_Y, a.BasePos.z - hitchZ);
                    posB = new Vector3(b.BasePos.x, VERTICAL_HITCH_Y, b.BasePos.z + hitchZ);
                }
                else
                {
                    posA = new Vector3(a.BasePos.x, VERTICAL_HITCH_Y, a.BasePos.z + hitchZ);
                    posB = new Vector3(b.BasePos.x, VERTICAL_HITCH_Y, b.BasePos.z - hitchZ);
                }

                return;
            }

            float rearOffset = queueCarLength * 0.22f;
            posA = a.BasePos + Vector3.up * ROOF_PIN_Y - a.Forward * rearOffset;
            posB = b.BasePos + Vector3.up * ROOF_PIN_Y - b.Forward * rearOffset;
        }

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
            GameObject innerA = CreatePrimitive(PrimitiveType.Cube, "InnerRodA", root.transform, creamMat);
            GameObject innerB = CreatePrimitive(PrimitiveType.Cube, "InnerRodB", root.transform, creamMat);
            GameObject pinARim = CreatePrimitive(PrimitiveType.Cylinder, "PinARim", root.transform, creamMat);
            pinARim.transform.localScale = new Vector3(0.24f, 0.055f, 0.24f);
            GameObject pinACore = CreatePrimitive(PrimitiveType.Cylinder, "PinACore", root.transform, creamMat);
            pinACore.transform.localScale = new Vector3(0.13f, 0.065f, 0.13f);

            GameObject pinBRim = CreatePrimitive(PrimitiveType.Cylinder, "PinBRim", root.transform, creamMat);
            pinBRim.transform.localScale = new Vector3(0.24f, 0.055f, 0.24f);
            GameObject pinBCore = CreatePrimitive(PrimitiveType.Cylinder, "PinBCore", root.transform, creamMat);
            pinBCore.transform.localScale = new Vector3(0.13f, 0.065f, 0.13f);

            return new RodInstance
            {
                Root = root,
                OuterRod = outer.transform,
                InnerRodA = innerA.transform,
                InnerRodARenderer = innerA.GetComponent<Renderer>(),
                InnerRodB = innerB.transform,
                InnerRodBRenderer = innerB.GetComponent<Renderer>(),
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
            public Vector3 BasePos;
            public Vector3 Forward;
            public CarColorType Color;
            public bool IsMystery;
            public bool IsLaunching;
            public float LaunchT;
        }

        private class RodInstance
        {
            public GameObject Root;
            public Transform OuterRod;
            public Transform InnerRodA;
            public Renderer InnerRodARenderer;
            public Transform InnerRodB;
            public Renderer InnerRodBRenderer;
            public Transform PinARim;
            public Transform PinACore;
            public Renderer PinACoreRenderer;
            public Transform PinBRim;
            public Transform PinBCore;
            public Renderer PinBCoreRenderer;
        }
    }
}
