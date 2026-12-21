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
            var compound = PreviewCompound(level);
            if (compound == null || atomShader == null)
                return;

            var elements = new List<ElementSO>();
            foreach (var input in compound.Inputs)
            {
                if (input.element == null)
                    continue;

                for (int i = 0; i < input.count; i++)
                    elements.Add(input.element);
            }

            if (elements.Count == 0)
                return;

            var preview = new GameObject("Preview Molecule") { layer = gameObject.layer };
            _model = preview.transform;
            _model.SetParent(transform, false);
            _shownAt = Time.unscaledTime;
            _model.localScale = Vector3.one * 0.76f;

            float maxHeight = elements.Count <= 2 ? 288f : 350f;
            float maxWidth = elements.Count > 6 ? 548f : 602f;
            preview.AddComponent<BenchModel>().Initialize(elements, true, maxWidth, maxHeight,
                atomAtlas, atomShader, font, selectionPreview: true);
        }

        private static CompoundSO PreviewCompound(LevelSO level)
        {
            if (level == null || level.Stage2 == null)
                return null;

            bool missingProduct = level.MissingProduct;
            var candidates = missingProduct ? level.Stage2.Inputs : level.Stage2.Outputs;
            var missing = level.IsChallenge ? level.MissingCompound : null;

            foreach (var entry in candidates)
            {
                var compound = entry.compound;
                if (compound != null && (missing == null || compound.Formula != missing.Formula))
                    return compound;
            }

            return null;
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
