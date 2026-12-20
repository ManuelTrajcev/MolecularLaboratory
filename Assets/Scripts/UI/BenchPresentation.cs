using System.Collections.Generic;
using MolecularLab.Chemistry;
using MolecularLab.Interaction;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace MolecularLab.UI
{
    // The bench camera sees only presentation meshes. Physics and chemistry stay in the room.
    internal sealed class BenchPresentation
    {
        private const int ModelLayer = 30;
        private readonly Camera _camera;
        private readonly Material _backdrop;
        private readonly CompletionCelebration _celebration;
        private readonly Texture2D _atlas;
        private readonly Shader _shader;
        private readonly TMP_FontAsset _font;
        private readonly Transform _root;
        private readonly List<Transform> _staged = new();
        private readonly List<(Transform Model, Vector3 Center)> _results = new();
        private Transform _productGroup;
        private Transform _small;
        private Transform _held;
        private float _reveal;
        private float _builtAt;
        private float _productsShownAt;
        private bool _reduceMotion;

        public BenchPresentation(Transform parent, Texture2D bench, Texture2D results, Shader backdrop,
            Texture2D atlas, Shader atomShader, TMP_FontAsset font)
        {
            _atlas = atlas;
            _shader = atomShader;
            _font = font;
            _root = new GameObject("Bench display").transform;
            _root.SetParent(parent, false);
            _camera = new GameObject("Bench camera", typeof(Camera)).GetComponent<Camera>();
            _camera.transform.SetParent(_root, false);
            _camera.transform.localPosition = new Vector3(0, 0, -1500);
            _camera.orthographic = true;
            _camera.farClipPlane = 3000;
            _camera.cullingMask = 1 << ModelLayer;
            _camera.clearFlags = CameraClearFlags.SolidColor;
            _camera.allowHDR = false;
            _camera.useOcclusionCulling = false;
            _camera.GetUniversalAdditionalCameraData().renderPostProcessing = false;
            var panel = GameObject.CreatePrimitive(PrimitiveType.Quad);
            panel.name = "Laboratory backdrop";
            panel.layer = ModelLayer;
            Object.Destroy(panel.GetComponent<Collider>());
            panel.transform.SetParent(_root, false);
            panel.transform.localPosition = Vector3.forward * 800;
            panel.transform.localScale = new Vector3(6688, 3764, 1);
            _backdrop = new Material(backdrop) { mainTexture = bench };
            _backdrop.SetTexture("_Result", results);
            var renderer = panel.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = _backdrop;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;

            // Put the ribbons between the backdrop and atoms so labels always stay readable.
            var effects = new GameObject("Celebration", typeof(RectTransform), typeof(Canvas)) { layer = ModelLayer };
            effects.transform.SetParent(_root, false);
            var canvas = effects.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.worldCamera = _camera;
            effects.transform.localPosition = Vector3.forward * 400;
            var confetti = BenchHud.Box(effects.transform, "Confetti", 0, 0, 1672, 941);
            confetti.gameObject.layer = ModelLayer;
            _celebration = confetti.gameObject.AddComponent<CompletionCelebration>();
            _celebration.gameObject.SetActive(false);
        }

        public void SetActive(bool active) => _root.gameObject.SetActive(active);
        public void Dispose() => Object.Destroy(_backdrop);

        public void Reset()
        {
            Release();
            Remove(_small);
            _small = null;
            Remove(_productGroup);
            _productGroup = null;
            _results.Clear();
            _celebration.gameObject.SetActive(false);
            foreach (var model in _staged) Remove(model);
            _staged.Clear();
            _reveal = 0;
        }

        public void Hold(IReadOnlyList<ElementSO> atoms, bool molecule)
        {
            Release();
            if (molecule && _small) _small.gameObject.SetActive(false);
            _held = Model(atoms, molecule, molecule ? 350 : 196, 195, 0, 0);
        }

        public void Release()
        {
            Remove(_held);
            _held = null;
            if (_small) _small.gameObject.SetActive(true);
        }

        public void ShowSmall(BenchChemistry bench)
        {
            Remove(_small);
            _small = null;
            if (bench.Placed.Count == 0) return;
            _builtAt = Time.unscaledTime;
            bool single = bench.Placed.Count == 1;
            _small = Model(bench.Placed, bench.Ready, single ? 170 : 425, single ? 170 : 212,
                single && !bench.Ready ? 666 : 780, single ? 476 : 444);
        }

        public void Stage(IReadOnlyList<ElementSO> atoms, int total)
        {
            int i = _staged.Count;
            int columns = Mathf.Min(total, total > 6 ? 4 : 3);
            int rows = Mathf.CeilToInt((float)total / columns);
            float width = Mathf.Min(200, 420f / columns);
            float height = Mathf.Min(130, 285f / rows);
            float x = 1380 + (i % columns - (columns - 1) * 0.5f) * width;
            _staged.Add(Model(atoms, true, width - 8, height - 6, x, 528 - (i / columns + 0.5f) * height));
        }

        public void ShowProducts(LevelSO level, bool reduceMotion)
        {
            Reset();
            _reduceMotion = reduceMotion;
            var products = new List<(string Formula, List<ElementSO> Atoms)>();
            foreach (var item in level.Stage2.Outputs)
            {
                if (!item.compound) continue;
                var atoms = new List<ElementSO>();
                foreach (var input in item.compound.Inputs)
                    for (int k = 0; k < input.count; k++) atoms.Add(input.element);
                for (int n = 0; n < item.count; n++)
                    products.Add((item.compound.Formula, atoms));
            }

            if (products.Count == 0) return;
            bool carbonDioxidePair = products.Count == 2 && products[0].Formula == "CO2" && products[1].Formula == "CO2";
            bool rust = products.TrueForAll(product => product.Formula == "Fe2O3");
            int glucose = products.Count == 7 ? products.FindIndex(product => product.Formula == "C6H12O6") : -1;
            _productGroup = new GameObject(rust ? "Rust formula units" : "Reaction products").transform;
            _productGroup.SetParent(_root, false);
            _productsShownAt = Time.unscaledTime;
            _celebration.gameObject.SetActive(true);
            _celebration.Play(reduceMotion);

            for (int i = 0; i < products.Count; i++)
            {
                var (formula, atoms) = products[i];
                var (x, y, width, height) = ProductPlacement(i, products.Count, carbonDioxidePair, rust, glucose);
                Transform model = Model(atoms, formula != "Fe2O3", width, height, x, y, _productGroup,
                    $"Product {i + 1}: {formula}");
                if (reduceMotion) model.GetComponent<BenchModel>().enabled = false;
                else model.localScale = Vector3.one * 0.001f;
                _results.Add((model, model.localPosition));
            }
        }

        private static (float x, float y, float width, float height) ProductPlacement(int index, int count,
            bool carbonDioxidePair, bool rust, int glucose)
        {
            // The geometry fit reserves a few pixels for the idle tilt.
            if (carbonDioxidePair)
                return index == 0 ? (1055f, 238f, 410f, 223f) : (1270f, 386f, 410f, 223f);

            if (glucose >= 0)
            {
                if (index == glucose) return (1175f, 208f, 580f, 178f);
                int oxygen = index < glucose ? index : index - 1;
                return (980f + oxygen % 3 * 195f, 346f + oxygen / 3 * 91f, 150f, 72f);
            }

            if (count == 1) return (1175f, 300f, 490f, 300f);
            if (count == 2 && rust)
                return (index == 0 ? 1028f : 1322f, 302f, 264f, 235f);
            if (count == 2)
                return index == 0 ? (1030f, 221f, 300f, 212f) : (1320f, 371f, 300f, 212f);
            if (count == 3)
                return index == 0 ? (1175f, 210f, 370f, 180f) : (1020f + (index - 1) * 310f, 388f, 266f, 166f);

            int columns = count == 4 ? 2 : 3;
            int rows = Mathf.CeilToInt((float)count / columns);
            int row = index / columns;
            int itemsInRow = Mathf.Min(columns, count - row * columns);
            float cellWidth = 630f / columns;
            float cellHeight = 374f / rows;
            return (1175f + (index % columns - (itemsInRow - 1) * 0.5f) * cellWidth,
                113f + (row + 0.5f) * cellHeight, cellWidth - 20f, cellHeight - 20f);
        }

        public void Tick(Vector2 pointer, int target, bool completed)
        {
            _camera.orthographicSize = Mathf.Max(470.5f, 836f / _camera.aspect);
            _backdrop.SetFloat("_Target", target);
            if (_small)
            {
                float t = Mathf.Clamp01((Time.unscaledTime - _builtAt) / .32f);
                _small.localScale = Vector3.one * (1 - .21f * Mathf.Cos(t * 5) * (1-t));
            }
            if (_held) _held.localPosition = World(pointer.x, pointer.y, -370);
            if (completed && _reduceMotion) _reveal = 1;
            else if (completed)
            {
                _reveal = Mathf.Min(1, _reveal + Time.unscaledDeltaTime * 2.4f);
                float elapsed = Time.unscaledTime - _productsShownAt;
                for (int i = 0; i < _results.Count; i++)
                {
                    var (model, center) = _results[i];
                    float t = Mathf.Clamp01((elapsed - 0.09f - i * 0.037f) / 0.36f);
                    float remaining = 1 - t;
                    float scale = 1 - remaining * remaining * remaining;
                    float floatHeight = Mathf.Sin(elapsed * 1.5f + i * 0.8f) * 5f;
                    model.localScale = Vector3.one * Mathf.Max(0.001f, scale);
                    model.localPosition = center + Vector3.up * (floatHeight * t - 30f * remaining);
                }
            }
            _backdrop.SetFloat("_Reveal", Mathf.SmoothStep(0, 1, _reveal));
        }

        private static Vector3 World(float x, float y, float z = 0) => new(x - 836, 470.5f - y, z);

        private Transform Model(IReadOnlyList<ElementSO> atoms, bool bonded, float width, float height, float x, float y,
            Transform productGroup = null, string name = "Bench molecule")
        {
            var go = new GameObject(name) { layer = ModelLayer };
            go.transform.SetParent(productGroup ? productGroup : _root, false);
            go.transform.localPosition = World(x, y);
            go.AddComponent<BenchModel>().Initialize(atoms, bonded, width, height, _atlas, _shader, _font,
                completedProduct: productGroup != null);
            return go.transform;
        }

        private static void Remove(Transform model)
        {
            if (!model) return;
            model.gameObject.SetActive(false);
            Object.Destroy(model.gameObject);
        }
    }
}
