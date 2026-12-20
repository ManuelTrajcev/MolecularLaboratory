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
        private readonly Texture2D _atlas;
        private readonly Shader _shader;
        private readonly TMP_FontAsset _font;
        private readonly Transform _root;
        private readonly List<Transform> _staged = new();
        private readonly List<Transform> _results = new();
        private Transform _small;
        private Transform _held;
        private float _reveal;
        private float _builtAt;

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
        }

        public void SetActive(bool active) => _root.gameObject.SetActive(active);
        public void Dispose() => Object.Destroy(_backdrop);

        public void Reset()
        {
            Release();
            Remove(_small);
            foreach (var model in _results) Remove(model);
            _results.Clear();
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

        public void ShowProducts(LevelSO level)
        {
            Reset();
            var outputs = level.Stage2.Outputs;
            int count = 0;
            foreach (var item in outputs) count += item.count;
            foreach (var item in outputs)
            {
                var atoms = new List<ElementSO>();
                foreach (var input in item.compound.Inputs)
                    for (int k = 0; k < input.count; k++) atoms.Add(input.element);
                for (int n = 0; n < item.count; n++)
                {
                    int i = _results.Count;
                    float w = Mathf.Min(426, 1122f / count);
                    float x = 836 + (i - (count - 1) * 0.5f) * w;
                    float y = atoms.Count > 2 ? 378 : 362;
                    float h = 253;
                    if (count > 4)
                    {
                        // Glucose sits beside two rows of oxygen molecules.
                        bool large = atoms.Count > 2;
                        w = large ? 500 : 187;
                        h = large ? 270 : 110;
                        x = large ? 600 : 925 + (n % 3) * 190;
                        y = large ? 376 : 301 + (n / 3) * 139;
                    }
                    _results.Add(Model(atoms, true, w - 28, h, x, y));
                }
            }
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
            if (completed)
            {
                _reveal = Mathf.Min(1, _reveal + Time.unscaledDeltaTime * 2.4f);
                for (int i = 0; i < _results.Count; i++)
                {
                    float t = Mathf.Clamp01((_reveal - 0.15f - i * 0.025f) * 1.8f);
                    _results[i].localScale = Vector3.one * Mathf.Max(0.001f, Mathf.SmoothStep(0, 1, t));
                }
            }
            _backdrop.SetFloat("_Reveal", Mathf.SmoothStep(0, 1, _reveal));
        }

        private static Vector3 World(float x, float y, float z = 0) => new(x - 836, 470.5f - y, z);

        private Transform Model(IReadOnlyList<ElementSO> atoms, bool bonded, float width, float height, float x, float y)
        {
            var go = new GameObject("Bench molecule") { layer = ModelLayer };
            go.transform.SetParent(_root, false);
            go.transform.localPosition = World(x, y);
            go.AddComponent<BenchModel>().Initialize(atoms, bonded, width, height, _atlas, _shader, _font);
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
