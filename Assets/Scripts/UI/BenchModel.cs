using System.Collections.Generic;
using MolecularLab.Chemistry;
using TMPro;
using UnityEngine;
using UnityEngine.Rendering;

namespace MolecularLab.UI
{
    public sealed class BenchModel : MonoBehaviour
    {
        private static readonly Vector4 HydrogenRegion = new Vector4(0.251f, 0.507f, 0.218f, 0.436f);
        private static readonly Vector4 ChlorineRegion = new Vector4(0.745f, 0.507f, 0.219f, 0.439f);
        internal static readonly Color LatticeGuideColor = new Color32(119, 232, 214, 255);
        internal const float PartialBondRadiusScale = .10f;
        private static readonly int SphereAtlasId = Shader.PropertyToID("_SphereAtlas");
        private static readonly int AtlasRegionId = Shader.PropertyToID("_AtlasRegion");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int IsBondId = Shader.PropertyToID("_IsBond");
        private static readonly int BondContactId = Shader.PropertyToID("_BondContact");

        private readonly Dictionary<int, Material> _surfaces = new Dictionary<int, Material>();
        private readonly List<(Transform label, BenchGeometry.Atom atom)> _uprightLabels =
            new List<(Transform, BenchGeometry.Atom)>();
        private Transform _pivot;
        private Material _bondMaterial;
        private Material _guideMaterial;
        private Mesh _sphereMesh;
        private Mesh _bondMesh;
        private float _createdAt;
        private bool _crystal;

        public static Color ColorFor(ElementSO element)
        {
            if (element == null)
                return Color.white;

            return element.AtomicNumber switch
            {
                1 => new Color32(248, 245, 237, 255),
                6 => new Color32(101, 113, 126, 255),
                7 => new Color32(126, 99, 226, 255),
                8 => new Color32(112, 209, 250, 255),
                16 => new Color32(245, 207, 51, 255),
                17 => new Color32(167, 245, 9, 255),
                26 => new Color32(242, 136, 63, 255),
                _ => element.CpkColor
            };
        }

        internal void Initialize(IReadOnlyList<ElementSO> elements, bool bonded, float maxWidth, float maxHeight,
            Texture2D atlas, Shader shader, TMP_FontAsset font, bool selectionPreview = false,
            bool completedProduct = false, SampleShape shape = SampleShape.Default)
        {
            if (elements == null || elements.Count == 0 || shader == null || maxWidth <= 0f || maxHeight <= 0f)
                return;

            var layout = new BenchGeometry(elements, bonded, maxWidth, maxHeight, completedProduct, shape);
            bool carbonDioxidePreview = selectionPreview && layout.IsCarbonDioxide;
            bool projector = selectionPreview || completedProduct;
            if (carbonDioxidePreview)
            {
                Quaternion incline = Quaternion.AngleAxis(20f, Vector3.forward);
                foreach (var atom in layout.Atoms)
                    atom.Position = incline * atom.Position;
            }

            _createdAt = Time.unscaledTime;
            _crystal = shape.IsCrystal();
            _pivot = CreateChild("Model Pivot", transform);
            _sphereMesh = MenuMolecule.CreateRoundMesh("Bench Atom Sphere", 24, false);

            for (int i = 0; i < layout.Atoms.Count; i++)
            {
                var atom = layout.Atoms[i];
                Transform sphere = CreateChild(atom.Element.ElementName, _pivot);
                sphere.localPosition = atom.Position;
                sphere.localScale = Vector3.one * atom.Radius;

                Vector4 region = atom.Element.AtomicNumber switch
                {
                    1 => HydrogenRegion,
                    17 => ChlorineRegion,
                    _ => Vector4.zero
                };
                bool usesAtlas = atlas != null && region.z > 0f;
                Color color = projector ? PreviewColorFor(atom.Element) : ColorFor(atom.Element);

                if (!_surfaces.TryGetValue(atom.Element.AtomicNumber, out Material surface))
                {
                    surface = new Material(shader) { name = atom.Element.ElementName + " Bench Surface" };
                    surface.SetColor(BaseColorId, color);
                    if (projector && !usesAtlas)
                        surface.SetFloat("_ProjectorLight", 1f);
                    if (usesAtlas)
                    {
                        surface.SetTexture(SphereAtlasId, atlas);
                        surface.SetVector(AtlasRegionId, region);
                    }
                    _surfaces.Add(atom.Element.AtomicNumber, surface);
                }

                AddRenderer(sphere, _sphereMesh, surface);
                if (!usesAtlas && (shape == SampleShape.Default || layout.Atoms.Count <= 8))
                {
                    Transform label = CreateLabel(atom, color, font, projector);
                    if (projector)
                        _uprightLabels.Add((label, atom));
                }
            }

            if (layout.Bonds.Count == 0 && layout.Guides.Count == 0)
                return;

            _bondMesh = MenuMolecule.CreateRoundMesh("Bench Connector Cylinder", 1, true);
            if (layout.Bonds.Count > 0)
            {
                _bondMaterial = new Material(shader) { name = "Bench Silver Bond" };
                _bondMaterial.SetFloat(IsBondId, 1f);
                var contact = new MaterialPropertyBlock();

                foreach (var (first, second, order) in layout.Bonds)
                {
                    float radius = order switch { 1 => 0.29f, 2 => 0.14f, _ => 0.11f };
                    float spacing = order == 2 ? 0.42f : 0.32f;
                    for (int i = 0; i < order; i++)
                    {
                        float offset = (i - (order - 1) * 0.5f) * spacing;
                        CreateConnector(layout.Atoms[first], layout.Atoms[second], _bondMaterial, radius, offset, contact);
                    }
                }

                if (layout.IsOzone)
                {
                    contact.SetVector(BondContactId, new Vector4(-1f, -.5f, .5f, 1f));
                    foreach (var (first, second, _) in layout.Bonds)
                    {
                        float radius = Mathf.Min(layout.Atoms[first].Radius, layout.Atoms[second].Radius)
                            * PartialBondRadiusScale;
                        var (innerStart, innerEnd, outerStart, outerEnd) = OzoneDashes(layout, first, second);
                        CreatePartialBondDash(innerStart, innerEnd, radius, contact);
                        CreatePartialBondDash(outerStart, outerEnd, radius, contact);
                    }
                }
            }

            if (layout.Guides.Count > 0)
            {
                _guideMaterial = new Material(shader) { name = "Bench Lattice Guide" };
                _guideMaterial.SetColor(BaseColorId, LatticeGuideColor);
                foreach (var (first, second) in layout.Guides)
                    CreateConnector(layout.Atoms[first], layout.Atoms[second], _guideMaterial, .095f);
            }
        }

        private static Color PreviewColorFor(ElementSO element)
        {
            return element.AtomicNumber switch
            {
                6 => new Color32(68, 77, 88, 255),
                8 => new Color32(35, 198, 249, 255),
                _ => ColorFor(element)
            };
        }

        internal static (Vector3 innerStart, Vector3 innerEnd, Vector3 outerStart, Vector3 outerEnd) OzoneDashes(
            BenchGeometry layout, int first, int second)
        {
            var center = layout.Atoms[first];
            var outer = layout.Atoms[second];
            int opposite = layout.Bonds[0].second == second ? layout.Bonds[1].second : layout.Bonds[0].second;
            Vector3 axis = (outer.Position - center.Position).normalized;
            Vector3 across = Vector3.Cross(axis, Vector3.forward).normalized;
            if (Vector3.Dot(across, layout.Atoms[opposite].Position - center.Position) < 0f)
                across = -across;

            // Offset both strokes toward the inside of the bond angle and clear the atom surfaces.
            float offset = Mathf.Min(center.Radius, outer.Radius) * .52f;
            Vector3 start = center.Position + across * offset + axis * Mathf.Sqrt(center.Radius * center.Radius - offset * offset);
            Vector3 end = outer.Position + across * offset - axis * Mathf.Sqrt(outer.Radius * outer.Radius - offset * offset);
            return (Vector3.Lerp(start, end, .10f), Vector3.Lerp(start, end, .42f),
                Vector3.Lerp(start, end, .58f), Vector3.Lerp(start, end, .90f));
        }

        internal static Quaternion IdleRotation(float elapsed, bool crystal) => Quaternion.Euler(
            (crystal ? 2f : 5f) * Mathf.Sin(elapsed * .81f),
            (crystal ? 3f : 7f) * Mathf.Sin(elapsed * .63f),
            1.4f * Mathf.Sin(elapsed * .92f));

        private void Update()
        {
            if (_pivot == null)
                return;

            _pivot.localRotation = IdleRotation(Time.unscaledTime - _createdAt, _crystal);

            if (_uprightLabels.Count == 0)
                return;

            Quaternion upright = Quaternion.Inverse(_pivot.localRotation);
            foreach (var (label, atom) in _uprightLabels)
            {
                label.SetLocalPositionAndRotation(
                    atom.Position + upright * Vector3.back * (atom.Radius + 0.25f), upright);
            }
        }

        private void OnDestroy()
        {
            if (_pivot != null)
                Destroy(_pivot.gameObject);

            foreach (Material material in _surfaces.Values)
                Destroy(material);

            Destroy(_bondMaterial);
            Destroy(_guideMaterial);
            Destroy(_sphereMesh);
            Destroy(_bondMesh);
        }

        private Transform CreateChild(string childName, Transform parent)
        {
            var child = new GameObject(childName) { layer = gameObject.layer };
            child.transform.SetParent(parent, false);
            return child.transform;
        }

        private static MeshRenderer AddRenderer(Transform part, Mesh mesh, Material surface)
        {
            part.gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;

            var renderer = part.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = surface;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return renderer;
        }

        private void CreateConnector(BenchGeometry.Atom first, BenchGeometry.Atom second, Material surface,
            float radiusScale, float offsetScale = 0f, MaterialPropertyBlock contact = null)
        {
            // Orient the cylinder consistently so its narrow highlight sits on the same side of each bond.
            if (Vector3.Cross(second.Position - first.Position, Vector3.forward).y > 0f)
                (first, second) = (second, first);

            Vector3 axis = second.Position - first.Position;
            float length = axis.magnitude;
            if (length <= Mathf.Epsilon)
                return;

            float atomRadius = Mathf.Min(first.Radius, second.Radius);
            float offset = atomRadius * offsetScale;

            Transform cylinder = CreateChild(contact == null ? "Lattice Guide" : "Silver Bond", _pivot);
            Vector3 along = axis / length;
            Vector3 across = Vector3.Cross(along, Vector3.forward);
            if (across.sqrMagnitude < 0.000001f)
                across = Vector3.Cross(along, Vector3.up);
            across.Normalize();
            Quaternion rotation = Quaternion.LookRotation(Vector3.Cross(across, along), along);
            cylinder.SetLocalPositionAndRotation((first.Position + second.Position) * 0.5f + across * offset, rotation);
            float radius = atomRadius * radiusScale;
            cylinder.localScale = new Vector3(radius, length, radius);

            var renderer = AddRenderer(cylinder, _bondMesh, surface);
            if (contact == null)
                return;

            float start = Mathf.Sqrt(first.Radius * first.Radius - offset * offset) / length - 0.5f;
            float end = 0.5f - Mathf.Sqrt(second.Radius * second.Radius - offset * offset) / length;
            float fade = (end - start) * 0.32f;
            contact.SetVector(BondContactId, new Vector4(start - fade * 0.5f, start + fade, end - fade, end + fade * 0.5f));
            renderer.SetPropertyBlock(contact);
        }

        private void CreatePartialBondDash(Vector3 start, Vector3 end, float radius, MaterialPropertyBlock contact)
        {
            Transform dash = CreateChild("Partial Bond Dash", _pivot);
            Vector3 axis = end - start;
            Vector3 along = axis.normalized;
            if (along.x < 0f)
                along = -along;
            dash.SetLocalPositionAndRotation((start + end) * .5f, Quaternion.LookRotation(Vector3.forward, along));
            dash.localScale = new Vector3(radius, axis.magnitude, radius);
            AddRenderer(dash, _bondMesh, _bondMaterial).SetPropertyBlock(contact);
        }

        private Transform CreateLabel(BenchGeometry.Atom atom, Color color, TMP_FontAsset font, bool preview)
        {
            var labelObject = new GameObject(atom.Element.Symbol, typeof(RectTransform)) { layer = gameObject.layer };
            labelObject.transform.SetParent(_pivot, false);
            labelObject.transform.localPosition = atom.Position + Vector3.back * (atom.Radius + 0.25f);
            var label = labelObject.AddComponent<TextMeshPro>();
            if (font != null)
                label.font = font;

            label.text = atom.Element.Symbol;
            label.isOrthographic = true;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.Center;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.fontSize = atom.Radius * (preview && atom.Element.Symbol.Length == 1 ? 1.25f : 1.06f);
            label.color = color.linear.grayscale >= 0.34f
                ? new Color32(7, 32, 60, 255)
                : new Color32(253, 249, 232, 255);
            label.rectTransform.sizeDelta = Vector2.one * (atom.Radius * 1.9f);

            // TMP assigns its fallback submeshes the same layer as the text object.
            var renderer = label.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return labelObject.transform;
        }
    }
}
