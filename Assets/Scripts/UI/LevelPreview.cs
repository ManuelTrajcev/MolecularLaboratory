using System.Collections.Generic;
using MolecularLab.Chemistry;
using TMPro;
using UnityEngine;

namespace MolecularLab.UI
{
    public sealed class LevelPreview : MonoBehaviour
    {
        [SerializeField] private Texture2D atomAtlas;
        [SerializeField] private Shader atomShader;
        [SerializeField] private TMP_FontAsset font;

        private LevelSO _level;
        private Transform _model;
        private float _shownAt;

        public void Show(LevelSO level)
        {
            if (_model != null && _level == level)
                return;

            if (_model != null)
            {
                _model.gameObject.SetActive(false);
                Destroy(_model.gameObject);
                _model = null;
            }

            _level = level;
            var outputs = level != null && level.Stage2 != null ? level.Stage2.Outputs : null;
            if (outputs == null || outputs.Count == 0 || outputs[0].compound == null || atomShader == null)
                return;

            var elements = new List<ElementSO>();
            foreach (var input in outputs[0].compound.Inputs)
            {
                if (input.element == null)
                    continue;

                for (int i = 0; i < input.count; i++)
                    elements.Add(input.element);
            }

            if (elements.Count == 0)
                return;

            var preview = new GameObject("Product Molecule") { layer = gameObject.layer };
            _model = preview.transform;
            _model.SetParent(transform, false);
            _shownAt = Time.unscaledTime;
            _model.localScale = Vector3.one * 0.76f;

            float maxHeight = elements.Count <= 2 ? 288f : 350f;
            float maxWidth = elements.Count > 6 ? 548f : 602f;
            preview.AddComponent<BenchModel>().Initialize(elements, true, maxWidth, maxHeight,
                atomAtlas, atomShader, font, selectionPreview: true);
        }

        private void Update()
        {
            if (_model == null)
                return;

            float elapsed = Time.unscaledTime - _shownAt;
            float remaining = 1f - Mathf.Clamp01(elapsed / 0.24f);
            _model.localScale = Vector3.one * (1f - 0.24f * remaining * remaining * remaining);
            _model.localPosition = Vector3.up * (7f * Mathf.Sin(elapsed * 1.4f) - 10f * remaining * remaining);
        }
    }
}
