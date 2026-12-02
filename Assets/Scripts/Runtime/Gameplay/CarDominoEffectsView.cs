using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CarDominoLoop
{
    public class CarDominoEffectsView : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        private const float GRAVITY = 10.5f;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private CarColorPaletteSO _palette;
        private MaterialFactory _materials;

        private readonly List<PuffItem> _puffs = new List<PuffItem>();
        private readonly List<ConfettiItem> _confetti = new List<ConfettiItem>();
        private readonly List<RippleItem> _ripples = new List<RippleItem>();
        private readonly List<FloatingTextItem> _floatingTexts = new List<FloatingTextItem>();

        private Transform _tutorialHandRoot;
        private Transform _tutorialRing;
        private Transform _tutorialPointer;

        // ========================= PUBLIC METHODS ========================

        public void Initialize(CarColorPaletteSO palette, MaterialFactory materials)
        {
            _palette = palette;
            _materials = materials;
            EnsureTutorialVisual();
        }

        public void ClearAll()
        {
            for (int i = 0; i < _puffs.Count; i++)
            {
                if (_puffs[i].Obj != null) Destroy(_puffs[i].Obj);
            }
            for (int i = 0; i < _confetti.Count; i++)
            {
                if (_confetti[i].Obj != null) Destroy(_confetti[i].Obj);
            }
            for (int i = 0; i < _ripples.Count; i++)
            {
                if (_ripples[i].Obj != null) Destroy(_ripples[i].Obj);
            }
            for (int i = 0; i < _floatingTexts.Count; i++)
            {
                if (_floatingTexts[i].Obj != null) Destroy(_floatingTexts[i].Obj);
            }

            _puffs.Clear();
            _confetti.Clear();
            _ripples.Clear();
            _floatingTexts.Clear();
        }

        public void SpawnExhaustPuff(Vector3 carPos, Vector3 forward)
        {
            Vector3 backPos = carPos - forward * 0.45f + Vector3.up * 0.18f;
            backPos += new Vector3(Random.Range(-0.12f, 0.12f), 0f, Random.Range(-0.12f, 0.12f));

            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            go.name = "ExhaustPuff";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.position = backPos;

            float r = Random.Range(0.14f, 0.24f);
            go.transform.localScale = Vector3.one * r;

            Material mat = new Material(_materials.GetTransparentUnlitMaterial("PuffBase", new Color(1f, 1f, 1f, 0.65f)));
            Renderer rend = go.GetComponent<Renderer>();
            rend.sharedMaterial = mat;

            Vector3 vel = (-forward * 0.5f) + new Vector3(Random.Range(-0.35f, 0.35f), 0.25f, Random.Range(-0.35f, 0.35f));
            _puffs.Add(new PuffItem
            {
                Obj = go,
                Renderer = rend,
                Material = mat,
                Velocity = vel,
                Radius = r,
                Life = 0.42f,
                MaxLife = 0.42f
            });
        }

        public void SpawnConfetti(Vector3 origin, int count, CarColorType? focusColor = null)
        {
            CarColorType[] allColors =
            {
                CarColorType.Pink, CarColorType.Orange, CarColorType.Blue, CarColorType.Green,
                CarColorType.Red, CarColorType.Purple, CarColorType.Yellow, CarColorType.Cyan
            };

            for (int i = 0; i < count; i++)
            {
                CarColorType chosen = (focusColor.HasValue && i % 2 == 0)
                    ? focusColor.Value
                    : allColors[Random.Range(0, allColors.Length)];

                Color col = _palette.GetSwatch(chosen).TopHighlight;
                GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cube);
                go.name = "Confetti";
                Destroy(go.GetComponent<Collider>());
                go.transform.SetParent(transform, false);
                go.transform.position = origin + Vector3.up * 0.45f;
                go.transform.localScale = new Vector3(Random.Range(0.14f, 0.24f), 0.03f, Random.Range(0.10f, 0.18f));
                go.transform.rotation = Random.rotation;

                Material mat = new Material(_materials.GetTransparentUnlitMaterial($"Confetti_{chosen}", col));
                mat.SetColor("_BaseColor", col);
                Renderer rend = go.GetComponent<Renderer>();
                rend.sharedMaterial = mat;

                float angle = Random.Range(0f, Mathf.PI * 2f);
                float horizSpeed = Random.Range(1.4f, 4.2f);
                Vector3 vel = new Vector3(Mathf.Cos(angle) * horizSpeed, Random.Range(3.2f, 6.0f), Mathf.Sin(angle) * horizSpeed);

                _confetti.Add(new ConfettiItem
                {
                    Obj = go,
                    Material = mat,
                    Color = col,
                    Velocity = vel,
                    AngularVel = Random.insideUnitSphere * 360f,
                    Life = Random.Range(0.85f, 1.35f)
                });
            }
        }

        public void SpawnRipple(Vector3 pos, float startScale, float maxScale, Color color)
        {
            GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "RippleRing";
            Destroy(go.GetComponent<Collider>());
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(pos.x, 0.15f, pos.z);
            go.transform.localScale = new Vector3(startScale, 0.015f, startScale);

            Material mat = new Material(_materials.GetTransparentUnlitMaterial("RippleBase", color));
            mat.SetColor("_BaseColor", color);
            go.GetComponent<Renderer>().sharedMaterial = mat;

            _ripples.Add(new RippleItem
            {
                Obj = go,
                Material = mat,
                Color = color,
                CurrentScale = startScale,
                MaxScale = maxScale,
                Alpha = 0.85f
            });
        }

        public void SpawnFloatingText(Vector3 pos, string text, Color color)
        {
            GameObject go = new GameObject("FloatingComboText");
            go.transform.SetParent(transform, false);
            go.transform.position = pos + Vector3.up * 1.1f;
            go.transform.rotation = Quaternion.Euler(70f, 0f, 0f);

            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            tmp.text = text;
            tmp.fontSize = 6.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.color = color;
            tmp.outlineWidth = 0.25f;
            tmp.outlineColor = new Color32(30, 37, 77, 255);
            tmp.rectTransform.sizeDelta = new Vector2(6f, 2f);

            _floatingTexts.Add(new FloatingTextItem
            {
                Obj = go,
                Text = tmp,
                Color = color,
                Life = 1.05f
            });
        }

        public void UpdateEffects(float dt)
        {
            for (int i = _puffs.Count - 1; i >= 0; i--)
            {
                PuffItem p = _puffs[i];
                p.Obj.transform.position += p.Velocity * dt;
                p.Radius += dt * 0.22f;
                p.Obj.transform.localScale = Vector3.one * p.Radius;
                p.Life -= dt;

                float alpha = Mathf.Max(0f, (p.Life / p.MaxLife) * 0.65f);
                p.Material.SetColor("_BaseColor", new Color(1f, 1f, 1f, alpha));

                if (p.Life <= 0f)
                {
                    Destroy(p.Material);
                    Destroy(p.Obj);
                    _puffs.RemoveAt(i);
                }
            }

            for (int i = _confetti.Count - 1; i >= 0; i--)
            {
                ConfettiItem c = _confetti[i];
                c.Velocity.y -= GRAVITY * dt;
                c.Obj.transform.position += c.Velocity * dt;
                c.Obj.transform.Rotate(c.AngularVel * dt);
                c.Life -= dt;

                Color col = c.Color;
                col.a = Mathf.Clamp01(c.Life * 2f);
                c.Material.SetColor("_BaseColor", col);

                if (c.Life <= 0f)
                {
                    Destroy(c.Material);
                    Destroy(c.Obj);
                    _confetti.RemoveAt(i);
                }
            }

            for (int i = _ripples.Count - 1; i >= 0; i--)
            {
                RippleItem r = _ripples[i];
                r.CurrentScale += (r.MaxScale - r.CurrentScale) * Mathf.Min(1f, dt * 11f);
                r.Obj.transform.localScale = new Vector3(r.CurrentScale, 0.015f, r.CurrentScale);
                r.Alpha -= dt * 2.5f;

                Color col = r.Color;
                col.a = Mathf.Max(0f, r.Alpha);
                r.Material.SetColor("_BaseColor", col);

                if (r.Alpha <= 0f)
                {
                    Destroy(r.Material);
                    Destroy(r.Obj);
                    _ripples.RemoveAt(i);
                }
            }

            for (int i = _floatingTexts.Count - 1; i >= 0; i--)
            {
                FloatingTextItem ft = _floatingTexts[i];
                ft.Obj.transform.position += new Vector3(0f, 0.7f * dt, 0.9f * dt);
                ft.Life -= dt;

                Color col = ft.Color;
                col.a = Mathf.Clamp01(ft.Life * 1.6f);
                ft.Text.color = col;

                if (ft.Life <= 0f)
                {
                    Destroy(ft.Obj);
                    _floatingTexts.RemoveAt(i);
                }
            }
        }

        public void UpdateTutorialHand(bool visible, Vector3 targetWorldPos, float time)
        {
            if (_tutorialHandRoot == null)
            {
                return;
            }

            _tutorialHandRoot.gameObject.SetActive(visible);
            if (!visible)
            {
                return;
            }

            float bob = Mathf.Sin(time * 5.2f) * 0.16f;
            _tutorialHandRoot.position = new Vector3(targetWorldPos.x, 0.95f + bob, targetWorldPos.z);

            float ringProgress = (time * 1.4f) % 1f;
            float ringScale = Mathf.Lerp(0.8f, 1.85f, ringProgress);
            _tutorialRing.localScale = new Vector3(ringScale, 0.02f, ringScale);
            _tutorialPointer.localPosition = new Vector3(0.18f, 0.32f, -0.22f);
        }

        // ========================= PRIVATE METHODS =======================

        private void EnsureTutorialVisual()
        {
            if (_tutorialHandRoot != null)
            {
                return;
            }

            _tutorialHandRoot = new GameObject("TutorialHand").transform;
            _tutorialHandRoot.SetParent(transform, false);

            GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            ring.name = "PulseRing";
            Destroy(ring.GetComponent<Collider>());
            ring.transform.SetParent(_tutorialHandRoot, false);
            ring.transform.localPosition = new Vector3(0f, -0.75f, 0f);
            ring.transform.localScale = new Vector3(1.1f, 0.02f, 1.1f);
            ring.GetComponent<Renderer>().sharedMaterial = _materials.GetTransparentUnlitMaterial("TutRing", new Color(1f, 1f, 1f, 0.55f));
            _tutorialRing = ring.transform;

            GameObject pointer = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            pointer.name = "PointerFinger";
            Destroy(pointer.GetComponent<Collider>());
            pointer.transform.SetParent(_tutorialHandRoot, false);
            pointer.transform.localScale = new Vector3(0.45f, 0.45f, 0.65f);
            pointer.GetComponent<Renderer>().sharedMaterial = _materials.GetLitMaterial("TutHand", new Color(1f, 0.87f, 0.68f), 0.3f);
            _tutorialPointer = pointer.transform;

            _tutorialHandRoot.gameObject.SetActive(false);
        }

        private class PuffItem
        {
            public GameObject Obj;
            public Renderer Renderer;
            public Material Material;
            public Vector3 Velocity;
            public float Radius;
            public float Life;
            public float MaxLife;
        }

        private class ConfettiItem
        {
            public GameObject Obj;
            public Material Material;
            public Color Color;
            public Vector3 Velocity;
            public Vector3 AngularVel;
            public float Life;
        }

        private class RippleItem
        {
            public GameObject Obj;
            public Material Material;
            public Color Color;
            public float CurrentScale;
            public float MaxScale;
            public float Alpha;
        }

        private class FloatingTextItem
        {
            public GameObject Obj;
            public TextMeshPro Text;
            public Color Color;
            public float Life;
        }
    }
}
