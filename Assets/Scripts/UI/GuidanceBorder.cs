using UnityEngine;
using UnityEngine.UI;

namespace MolecularLab.UI
{
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class GuidanceBorder : MaskableGraphic
    {
        private const int CornerSegments = 6;
        private const int Points = 4 * (CornerSegments + 1);
        private static readonly Color32 DarkTeal = new(3, 49, 55, 255);
        private static readonly Color32 Mint = new(86, 255, 202, 255);
        private readonly Vector3[] _corners = new Vector3[4];
        private float _shownAt;

        internal static GuidanceBorder Create(Transform parent)
        {
            var instance = new GameObject("Guidance Border", typeof(RectTransform));
            instance.SetActive(false);
            var border = instance.AddComponent<GuidanceBorder>();
            border.raycastTarget = false;
            var rect = border.rectTransform;
            rect.SetParent(parent, false);
            var anchor = parent is RectTransform parentRect ? parentRect.pivot : new Vector2(.5f, .5f);
            rect.anchorMin = rect.anchorMax = anchor;
            return border;
        }

        internal void Show(RectTransform target, float padding = 6f)
        {
            if (!target || !target.gameObject.activeInHierarchy)
            {
                Hide();
                return;
            }

            target.GetWorldCorners(_corners);
            var parent = transform.parent;
            Vector2 min = parent.InverseTransformPoint(_corners[0]);
            Vector2 max = min;
            for (int i = 1; i < _corners.Length; i++)
            {
                var point = parent.InverseTransformPoint(_corners[i]);
                min = Vector2.Min(min, point);
                max = Vector2.Max(max, point);
            }

            Vector2 position = (min + max) * .5f;
            Vector2 size = max - min + Vector2.one * (2f * padding);
            if (rectTransform.anchoredPosition != position)
                rectTransform.anchoredPosition = position;
            if (rectTransform.sizeDelta != size)
                rectTransform.sizeDelta = size;

            if (!gameObject.activeSelf)
            {
                _shownAt = Time.unscaledTime;
                gameObject.SetActive(true);
            }

            float pulse = .5f + .5f * Mathf.Cos((Time.unscaledTime - _shownAt) * (2f * Mathf.PI));
            canvasRenderer.SetAlpha(Mathf.Lerp(.08f, 1f, pulse));
        }

        internal void Hide()
        {
            if (gameObject.activeSelf)
                gameObject.SetActive(false);
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            Vector2 halfSize = rectTransform.rect.size * .5f;
            if (Mathf.Min(halfSize.x, halfSize.y) <= 0f)
                return;

            float stroke = Mathf.Min(8f, Mathf.Min(halfSize.x, halfSize.y) * .2f);
            float radius = Mathf.Min(26f, Mathf.Min(halfSize.x, halfSize.y) * .35f);
            AddRing(mesh, halfSize, radius, 0f, stroke, DarkTeal);
            AddRing(mesh, halfSize, radius, stroke * .2f, stroke * .8f, Mint);
        }

        private static void AddRing(VertexHelper mesh, Vector2 halfSize, float radius,
            float outerInset, float innerInset, Color32 tint)
        {
            int start = mesh.currentVertCount;
            for (int corner = 0; corner < 4; corner++)
            {
                float x = corner == 0 || corner == 3 ? 1f : -1f;
                float y = corner < 2 ? 1f : -1f;
                var center = new Vector2(x * (halfSize.x - radius), y * (halfSize.y - radius));
                for (int step = 0; step <= CornerSegments; step++)
                {
                    float angle = (corner + (float)step / CornerSegments) * (Mathf.PI * .5f);
                    var direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                    mesh.AddVert(center + direction * (radius - outerInset), tint, Vector2.zero);
                    mesh.AddVert(center + direction * (radius - innerInset), tint, Vector2.zero);
                }
            }

            for (int i = 0; i < Points; i++)
            {
                int outer = start + 2 * i;
                int nextOuter = start + 2 * ((i + 1) % Points);
                mesh.AddTriangle(outer, outer + 1, nextOuter);
                mesh.AddTriangle(nextOuter, outer + 1, nextOuter + 1);
            }
        }
    }
}
