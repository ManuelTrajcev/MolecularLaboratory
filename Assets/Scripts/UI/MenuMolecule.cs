using UnityEngine;
using UnityEngine.Rendering;

namespace MolecularLab.UI
{
    public sealed class MenuMolecule : MonoBehaviour
    {
        [SerializeField] private Texture2D _sphereAtlas;
        [SerializeField] private Shader _moleculeShader;
        [Tooltip("The hydrogen center (XY) and radii (ZW), measured in bottom-up atlas UVs.")]
        [SerializeField] private Vector4 _hydrogenAtlasRegion = new Vector4(0.251f, 0.507f, 0.218f, 0.436f);
        [Tooltip("The chlorine center (XY) and radii (ZW), measured in bottom-up atlas UVs.")]
        [SerializeField] private Vector4 _chlorineAtlasRegion = new Vector4(0.745f, 0.507f, 0.219f, 0.439f);

        private static readonly Vector3 HydrogenCenter = new Vector3(251f, 26f, 0f);
        private static readonly Vector3 ChlorineCenter = new Vector3(566f, 196f, 0f);
        private static readonly Vector3 MoleculeCenter = (HydrogenCenter + ChlorineCenter) * 0.5f;
        private static readonly int SphereAtlasId = Shader.PropertyToID("_SphereAtlas");
        private static readonly int AtlasRegionId = Shader.PropertyToID("_AtlasRegion");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int IsBondId = Shader.PropertyToID("_IsBond");

        private Transform _pivot;
        private Material _hydrogenMaterial;
        private Material _chlorineMaterial;
        private Material _bondMaterial;
        private Mesh _sphereMesh;
        private Mesh _bondMesh;
        private float _startTime;

        private void Awake()
        {
            if (_moleculeShader == null)
            {
                return;
            }

            var rig = new GameObject("Molecule Model") { layer = gameObject.layer };
            _pivot = rig.transform;
            _pivot.SetParent(transform, false);
            _pivot.localPosition = MoleculeCenter;

            _sphereMesh = CreateRoundMesh("Menu Atom Sphere", 32, false);
            _bondMesh = CreateRoundMesh("Menu Bond Cylinder", 1, true);
            _hydrogenMaterial = CreateAtomMaterial(_hydrogenAtlasRegion, new Color(0.91f, 0.93f, 0.95f));
            _chlorineMaterial = CreateAtomMaterial(_chlorineAtlasRegion, new Color(0.58f, 0.82f, 0.04f));
            _bondMaterial = new Material(_moleculeShader) { name = "Menu Silver Bond" };
            _bondMaterial.SetFloat(IsBondId, 1f);

            var bondAxis = ChlorineCenter - HydrogenCenter;
            CreatePart("Hydrogen", _sphereMesh, _hydrogenMaterial, HydrogenCenter - MoleculeCenter,
                Quaternion.identity, Vector3.one * 108.5f);
            CreatePart("Chlorine", _sphereMesh, _chlorineMaterial, ChlorineCenter - MoleculeCenter,
                Quaternion.identity, Vector3.one * 172.5f);
            CreatePart("Silver Bond", _bondMesh, _bondMaterial, Vector3.zero,
                Quaternion.FromToRotation(Vector3.up, bondAxis),
                new Vector3(29.5f, bondAxis.magnitude, 29.5f));
        }

        private void OnEnable()
        {
            _startTime = Time.unscaledTime;
            if (_pivot != null)
            {
                _pivot.gameObject.SetActive(true);
            }
        }

        private void OnDisable()
        {
            if (_pivot != null)
            {
                _pivot.gameObject.SetActive(false);
            }
        }

        private void Update()
        {
            if (_pivot == null)
            {
                return;
            }

            float elapsed = Time.unscaledTime - _startTime;
            _pivot.localPosition = MoleculeCenter + Vector3.up * (6f * Mathf.Sin(elapsed * 1.15f));
            _pivot.localRotation = Quaternion.Euler(
                3.5f * Mathf.Sin(elapsed * 0.72f),
                5.5f * Mathf.Sin(elapsed * 0.56f),
                1.6f * Mathf.Sin(elapsed * 0.85f));
        }

        private void OnDestroy()
        {
            if (_pivot != null)
            {
                Destroy(_pivot.gameObject);
            }

            Destroy(_hydrogenMaterial);
            Destroy(_chlorineMaterial);
            Destroy(_bondMaterial);
            Destroy(_sphereMesh);
            Destroy(_bondMesh);
        }

        private Material CreateAtomMaterial(Vector4 atlasRegion, Color color)
        {
            var material = new Material(_moleculeShader) { name = "Menu Atom Surface" };
            material.SetTexture(SphereAtlasId, _sphereAtlas);
            material.SetVector(AtlasRegionId, _sphereAtlas != null ? atlasRegion : Vector4.zero);
            material.SetColor(BaseColorId, color);
            return material;
        }

        private void CreatePart(string partName, Mesh mesh, Material material, Vector3 position,
            Quaternion rotation, Vector3 scale)
        {
            var part = new GameObject(partName) { layer = gameObject.layer };
            part.transform.SetParent(_pivot, false);
            part.transform.SetLocalPositionAndRotation(position, rotation);
            part.transform.localScale = scale;
            part.AddComponent<MeshFilter>().sharedMesh = mesh;

            var renderer = part.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
        }

        internal static Mesh CreateRoundMesh(string meshName, int rings, bool cylinder)
        {
            const int sides = 64;
            int stride = sides + 1;
            var vertices = new Vector3[(rings + 1) * stride];
            var normals = new Vector3[vertices.Length];
            var triangles = new int[rings * sides * 6];
            int triangle = 0;

            for (int ring = 0; ring <= rings; ring++)
            {
                float height = (float)ring / rings;
                float latitude = height * Mathf.PI;
                float radius = cylinder ? 1f : Mathf.Sin(latitude);
                float y = cylinder ? height - 0.5f : -Mathf.Cos(latitude);
                for (int side = 0; side <= sides; side++)
                {
                    float angle = side * (2f * Mathf.PI / sides);
                    var radial = new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle));
                    int index = ring * stride + side;
                    vertices[index] = radial * radius + Vector3.up * y;
                    normals[index] = cylinder ? radial : vertices[index];

                    if (ring == rings || side == sides)
                    {
                        continue;
                    }

                    triangles[triangle++] = index;
                    triangles[triangle++] = index + stride;
                    triangles[triangle++] = index + 1;
                    triangles[triangle++] = index + 1;
                    triangles[triangle++] = index + stride;
                    triangles[triangle++] = index + stride + 1;
                }
            }

            // The ends of the bond sit at the atom centers, so its caps are fully occluded.
            var mesh = new Mesh { name = meshName };
            mesh.vertices = vertices;
            mesh.normals = normals;
            mesh.triangles = triangles;
            mesh.UploadMeshData(true);
            return mesh;
        }
    }
}
