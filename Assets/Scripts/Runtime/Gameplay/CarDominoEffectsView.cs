using System.Collections.Generic;
using TMPro;
using UnityEngine;

namespace CarDominoLoop
{
    public class CarDominoEffectsView : MonoBehaviour
    {
        // =========================== CONSTANTS ===========================

        private const string VFX_LIBRARY_RESOURCE_PATH = "CarDominoVfxLibrary";
        private const int FLOATING_TEXT_POOL_SIZE = 6;
        private const float FLOATING_TEXT_LIFE = 1.05f;
        private const float EXHAUST_BACK_OFFSET = 0.5f;
        private const float EXHAUST_HEIGHT = 0.2f;
        private const string TUTORIAL_HAND_SPRITE_PATH = "Icons/icon_hand";
        private const float TUTORIAL_HAND_SCALE = 1.35f;

        // ================= SERIALIZED FIELDS (INSPECTOR) =================

        [SerializeField] private CarDominoVfxLibrarySO _library;

        // =================== PRIVATE/PROTECTED FIELDS ====================

        private MaterialFactory _materials;
        private Transform _poolRoot;
        private ParticleSystem _exhaustEmitter;

        private readonly Dictionary<CarDominoVfxType, VfxPool> _pools = new Dictionary<CarDominoVfxType, VfxPool>();
        private readonly List<FloatingTextItem> _floatingTexts = new List<FloatingTextItem>();
        private readonly Stack<FloatingTextItem> _floatingTextPool = new Stack<FloatingTextItem>();

        private Transform _tutorialHandRoot;
        private Transform _tutorialRing;
        private Transform _tutorialPointer;

        // ========================= PUBLIC METHODS ========================

        public void Initialize(CarColorPaletteSO palette, MaterialFactory materials)
        {
            _materials = materials;
            EnsureTutorialVisual();
            BuildPools();
        }

        public void ClearAll()
        {
            foreach (VfxPool pool in _pools.Values)
            {
                pool.StopAll();
            }

            if (_exhaustEmitter != null)
            {
                _exhaustEmitter.Clear(true);
            }

            for (int i = 0; i < _floatingTexts.Count; i++)
            {
                ReleaseFloatingText(_floatingTexts[i]);
            }

            _floatingTexts.Clear();
        }

        public void PlayEffect(CarDominoVfxType type, Vector3 position)
        {
            if (_pools.TryGetValue(type, out VfxPool pool))
            {
                pool.Play(position);
            }
        }

        public void SpawnExhaustPuff(Vector3 carPos, Vector3 forward)
        {
            if (_exhaustEmitter == null)
            {
                return;
            }

            Vector3 backPos = carPos - forward * EXHAUST_BACK_OFFSET + Vector3.up * EXHAUST_HEIGHT;
            backPos += new Vector3(Random.Range(-0.1f, 0.1f), 0f, Random.Range(-0.1f, 0.1f));

            ParticleSystem.EmitParams emit = new ParticleSystem.EmitParams
            {
                position = backPos,
                velocity = (-forward * 0.55f) + new Vector3(Random.Range(-0.3f, 0.3f), 0.35f, Random.Range(-0.3f, 0.3f)),
                applyShapeToPosition = false
            };
            _exhaustEmitter.Emit(emit, 1);
        }

        public void SpawnFloatingText(Vector3 pos, string text, Color color)
        {
            FloatingTextItem item = _floatingTextPool.Count > 0 ? _floatingTextPool.Pop() : CreateFloatingText();
            item.Obj.SetActive(true);
            item.Obj.transform.position = pos + Vector3.up * 1.1f;
            item.Text.text = text;
            item.Color = color;
            item.Text.color = color;
            item.Life = FLOATING_TEXT_LIFE;
            _floatingTexts.Add(item);
        }

        public void UpdateEffects(float dt)
        {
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
                    ReleaseFloatingText(ft);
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
            _tutorialPointer.localPosition = new Vector3(0.05f, 0.25f, -0.05f);
            Camera cam = Camera.main;
            if (cam != null)
            {
                _tutorialPointer.rotation = cam.transform.rotation;
            }
        }

        // ========================= PRIVATE METHODS =======================

        private void BuildPools()
        {
            if (_poolRoot != null)
            {
                return;
            }

            _poolRoot = new GameObject("VfxPools").transform;
            _poolRoot.SetParent(transform, false);

            if (_library == null)
            {
                _library = Resources.Load<CarDominoVfxLibrarySO>(VFX_LIBRARY_RESOURCE_PATH);
            }

            if (_library == null)
            {
                Debug.LogWarning("[CarDominoEffectsView] VFX library missing. Run RTTools/Car Domino Loop/Build Car VFX Library.");
                return;
            }

            foreach (CarDominoVfxEntry entry in _library.Entries)
            {
                if (entry == null || entry.Prefab == null)
                {
                    continue;
                }

                if (entry.Type == CarDominoVfxType.ExhaustPuff)
                {
                    _exhaustEmitter = Instantiate(entry.Prefab, _poolRoot, false);
                    _exhaustEmitter.name = "ExhaustEmitter";
                    continue;
                }

                _pools[entry.Type] = new VfxPool(entry, _poolRoot);
            }

            for (int i = 0; i < FLOATING_TEXT_POOL_SIZE; i++)
            {
                _floatingTextPool.Push(CreateFloatingText());
            }
        }

        private FloatingTextItem CreateFloatingText()
        {
            GameObject go = new GameObject("FloatingComboText");
            go.transform.SetParent(transform, false);
            go.transform.rotation = Quaternion.Euler(70f, 0f, 0f);

            TextMeshPro tmp = go.AddComponent<TextMeshPro>();
            tmp.fontSize = 6.5f;
            tmp.fontStyle = FontStyles.Bold;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.outlineWidth = 0.25f;
            tmp.outlineColor = new Color32(30, 37, 77, 255);
            tmp.rectTransform.sizeDelta = new Vector2(6f, 2f);
            go.SetActive(false);

            return new FloatingTextItem { Obj = go, Text = tmp };
        }

        private void ReleaseFloatingText(FloatingTextItem item)
        {
            item.Obj.SetActive(false);
            _floatingTextPool.Push(item);
        }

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

            GameObject pointer = new GameObject("PointerHand");
            pointer.transform.SetParent(_tutorialHandRoot, false);
            pointer.transform.localScale = Vector3.one * TUTORIAL_HAND_SCALE;
            SpriteRenderer handRenderer = pointer.AddComponent<SpriteRenderer>();
            handRenderer.sprite = Resources.Load<Sprite>(TUTORIAL_HAND_SPRITE_PATH);
            handRenderer.sortingOrder = 50;
            handRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            handRenderer.receiveShadows = false;
            _tutorialPointer = pointer.transform;

            _tutorialHandRoot.gameObject.SetActive(false);
        }

        private class VfxPool
        {
            private readonly List<ParticleSystem> _instances = new List<ParticleSystem>();
            private readonly Vector3 _offset;
            private int _next;

            public VfxPool(CarDominoVfxEntry entry, Transform parent)
            {
                _offset = entry.Offset;
                int count = Mathf.Max(1, entry.PoolSize);
                for (int i = 0; i < count; i++)
                {
                    ParticleSystem instance = Instantiate(entry.Prefab, parent, false);
                    instance.name = $"{entry.Type}_{i}";
                    instance.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    _instances.Add(instance);
                }
            }

            public void Play(Vector3 position)
            {
                ParticleSystem instance = _instances[_next];
                _next = (_next + 1) % _instances.Count;
                instance.transform.position = position + _offset;
                instance.Clear(true);
                instance.Play(true);
            }

            public void StopAll()
            {
                for (int i = 0; i < _instances.Count; i++)
                {
                    _instances[i].Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                }
            }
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
