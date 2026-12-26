using System.Linq;
using UnityEngine;
using UnityEngine.UI;

namespace MolecularLab.UI
{
    // Render the same atoms and bonds as the bench into a single uGUI graphic.
    [RequireComponent(typeof(CanvasRenderer))]
    internal sealed class MoleculeDiagram : MaskableGraphic
    {
        private BenchGeometry _geometry;

        internal BenchGeometry Geometry
        {
            get => _geometry;
            set
            {
                _geometry = value;
                SetVerticesDirty();
            }
        }

        protected override void Awake()
        {
            base.Awake();
            useLegacyMeshGeneration = false;
        }

        protected override void OnPopulateMesh(VertexHelper mesh)
        {
            mesh.Clear();
            if (_geometry == null)
                return;

            bool softenBack = _geometry.Atoms.Count > 8;
            Color guideTint = BenchModel.LatticeGuideColor;
            guideTint.a = color.a * .62f;
            foreach (var (first, second) in _geometry.Guides)
            {
                var firstAtom = _geometry.Atoms[first];
                var secondAtom = _geometry.Atoms[second];
                float radius = Mathf.Min(firstAtom.Radius, secondAtom.Radius);
                Color line = ConnectorTint(firstAtom, secondAtom, guideTint, softenBack);
                DrawConnector(mesh, firstAtom.Position, secondAtom.Position, line, Mathf.Min(radius * .085f, 1.4f));
            }

            foreach (var (first, second, order) in _geometry.Bonds)
            {
                var firstAtom = _geometry.Atoms[first];
                var secondAtom = _geometry.Atoms[second];
                float radius = Mathf.Min(firstAtom.Radius, secondAtom.Radius);
                float halfWidth = order == 1 ? Mathf.Min(radius * .23f, 3.5f) : Mathf.Min(radius * .085f, 1.8f);
                float spacing = Mathf.Min(radius * .34f, 7f);
                Color line = ConnectorTint(firstAtom, secondAtom, color, softenBack);
                DrawConnector(mesh, firstAtom.Position, secondAtom.Position, line, halfWidth, order, spacing);
                if (_geometry.IsOzone)
                {
                    var (innerStart, innerEnd, outerStart, outerEnd) = BenchModel.OzoneDashes(_geometry, first, second);
                    float dashWidth = Mathf.Min(radius * BenchModel.PartialBondRadiusScale, 1.6f);
                    DrawConnector(mesh, innerStart, innerEnd, line, dashWidth);
                    DrawConnector(mesh, outerStart, outerEnd, line, dashWidth);
                }
            }

            // The camera faces +Z, so draw the more distant discs first.
            foreach (var atom in _geometry.Atoms.OrderByDescending(atom => atom.Position.z))
            {
                Vector2 center = atom.Position;
                Color tint = BenchModel.ColorFor(atom.Element);
                if (softenBack && atom.Position.z > 0)
                    tint = Color.Lerp(tint, Color.white, .48f);
                Disc(mesh, center, atom.Radius, color, color);
                Disc(mesh, center, atom.Radius * .84f, Color.Lerp(tint, Color.white, .34f), tint);
            }
        }

        private static Color ConnectorTint(BenchGeometry.Atom first, BenchGeometry.Atom second, Color tint, bool softenBack)
        {
            if (softenBack && first.Position.z + second.Position.z > 0f)
                tint.a *= .45f;
            return tint;
        }

        private static void DrawConnector(VertexHelper mesh, Vector2 a, Vector2 b, Color tint, float halfWidth,
            int order = 1, float spacing = 0f)
        {
            Vector2 normal = Vector2.Perpendicular(b - a).normalized;
            if (normal == Vector2.zero)
                return;

            Vector2 half = normal * halfWidth;
            for (int i = 0; i < order; i++)
            {
                Vector2 offset = normal * ((i - (order - 1) * .5f) * spacing);
                Stroke(mesh, a + offset, b + offset, half, tint);
            }
        }

        private static void Stroke(VertexHelper mesh, Vector2 a, Vector2 b, Vector2 half, Color tint)
        {
            int start = mesh.currentVertCount;
            mesh.AddVert(a - half, tint, Vector2.zero);
            mesh.AddVert(a + half, tint, Vector2.zero);
            mesh.AddVert(b + half, tint, Vector2.zero);
            mesh.AddVert(b - half, tint, Vector2.zero);
            mesh.AddTriangle(start, start + 1, start + 2);
            mesh.AddTriangle(start, start + 2, start + 3);
        }

        private static void Disc(VertexHelper mesh, Vector2 center, float radius, Color core, Color rim)
        {
            const int segments = 40;
            int start = mesh.currentVertCount;
            mesh.AddVert(center, core, Vector2.zero);
            for (int i = 0; i <= segments; i++)
            {
                float angle = i * (2 * Mathf.PI / segments);
                Vector2 radial = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
                mesh.AddVert(center + radius * radial, rim, Vector2.zero);
                mesh.AddVert(center + (radius + 1.2f) * radial, new Color(rim.r, rim.g, rim.b, 0), Vector2.zero);
                if (i == 0) continue;
                int edge = start + 2 * i + 1;
                mesh.AddTriangle(start, edge, edge - 2);
                mesh.AddTriangle(edge - 2, edge, edge - 1);
                mesh.AddTriangle(edge, edge + 1, edge - 1);
            }
        }
    }
}
