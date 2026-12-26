using UnityEngine;

namespace MolecularLab.UI
{
    internal static class CrystalSites
    {
        // Each fragment is centered at its centroid with its shortest separation set to one.
        internal static Vector3[] For(int atomicNumber) => atomicNumber switch
        {
            25 => Manganese(),
            31 => Gallium(),
            50 => Tin(),
            92 => Uranium(),
            93 => Neptunium(),
            94 => Plutonium(),
            _ => null
        };

        private static Vector3[] Manganese()
        {
            // α-Mn, the 16 neighbors of the 2a site in the cI58 structure.
            // https://aflow.org/p/A_cI58_217_ac2g-001/
            // Fractional parameters: Oberteuffer and Ibers, https://doi.org/10.1107/S0567740870004399
            // Arblaster's compilation averages those parameters with Yamada and Fujii's.
            const float u = 0.08963f;
            const float v = 0.28202f;
            const float t = 0.5f - 0.31776f;
            return Normalize(Vector3.one, new Vector3[]
            {
                Vector3.zero,
                new(u, u, v), new(-u, -u, v), new(u, -u, -v), new(-u, u, -v),
                new(u, v, u), new(-u, v, -u), new(u, -v, -u), new(-u, -v, u),
                new(v, u, u), new(v, -u, -u), new(-v, u, -u), new(-v, -u, u),
                new(-t, -t, -t), new(-t, t, t), new(t, -t, t), new(t, t, -t)
            });
        }

        private static Vector3[] Gallium()
        {
            // α-Ga, the short dimer and all six longer neighbors of each dimer atom.
            // https://aflow.org/p/A_oC8_64_f-001/
            // Room-temperature lattice and site parameters: Arblaster, chapter 31.
            // https://books.google.com/books?id=ITpsDwAAQBAJ
            const float y = 0.1539f;
            const float z = 0.0798f;
            const float yOffset = 0.5f - y;
            const float zOffset = 0.5f - z;
            return Normalize(new Vector3(4.5205f, 7.6625f, 4.5266f), new Vector3[]
            {
                new(0, y, z), new(0, -y, -z),
                new(0, yOffset, z + 0.5f), new(0, -yOffset, -z - 0.5f),
                new(0, yOffset, -zOffset), new(0, -yOffset, zOffset),
                new(0.5f, y, zOffset), new(-0.5f, y, zOffset),
                new(0.5f, -y, -zOffset), new(-0.5f, -y, -zOffset),
                new(0.5f, yOffset, -z), new(-0.5f, yOffset, -z),
                new(0.5f, -yOffset, z), new(-0.5f, -yOffset, z)
            });
        }

        private static Vector3[] Tin()
        {
            // β-Sn (white tin), three groups of neighbors around a 4a site, with the origin on that site.
            // https://aflow.org/p/A_tI4_141_a-001/
            // https://www.webelements.com/tin/crystal_structure.html
            return Normalize(new Vector3(5.8318f, 5.8318f, 3.1819f), new Vector3[]
            {
                Vector3.zero,
                new(-0.5f, 0, 0.25f), new(0.5f, 0, 0.25f),
                new(0, -0.5f, -0.25f), new(0, 0.5f, -0.25f),
                new(0, 0, -1), new(0, 0, 1),
                new(-0.5f, 0, -0.75f), new(0.5f, 0, -0.75f),
                new(0, -0.5f, 0.75f), new(0, 0.5f, 0.75f)
            });
        }

        private static Vector3[] Uranium()
        {
            // α-U, corrugated sheets around a 4c site in the Cmcm cell.
            // https://aflow.org/p/A_oC4_63_c-001/
            // Lattice and 4c site parameter: Barrett et al., https://doi.org/10.1103/PhysRev.129.625
            const float y = 0.102f;
            return Normalize(new Vector3(2.836f, 5.867f, 4.936f), new Vector3[]
            {
                new(0, y, 0.25f), new(0, -y, -0.25f), new(0, -y, 0.75f),
                new(-1, y, 0.25f), new(1, y, 0.25f),
                new(-0.5f, y - 0.5f, 0.25f), new(0.5f, y - 0.5f, 0.25f),
                new(-0.5f, y + 0.5f, 0.25f), new(0.5f, y + 0.5f, 0.25f),
                new(-0.5f, 0.5f - y, -0.25f), new(0.5f, 0.5f - y, -0.25f),
                new(-0.5f, 0.5f - y, 0.75f), new(0.5f, 0.5f - y, 0.75f)
            });
        }

        private static Vector3[] Neptunium()
        {
            // α-Np, two 4c sites and their neighbors in the conventional Pnma axes.
            // Zachariasen's Pmcn axes are permuted from (a, b, c) to (c, a, b).
            // https://doi.org/10.1107/S0365110X52001799
            // https://www.aflow.org/p/A_oP8_62_2c-001/
            return Normalize(new Vector3(6.663f, 4.723f, 4.887f), new Vector3[]
            {
                new(0.036f, 0.25f, 0.208f), new(0.319f, 0.25f, -0.158f),
                new(-0.181f, 0.25f, 0.658f), new(-0.181f, 0.25f, -0.342f),
                new(0.181f, -0.25f, 0.342f), new(0.181f, 0.75f, 0.342f),
                new(-0.036f, -0.25f, -0.208f), new(-0.036f, 0.75f, -0.208f),
                new(-0.319f, -0.25f, 0.158f), new(-0.319f, 0.75f, 0.158f),
                new(-0.464f, 0.25f, 0.292f), new(0.536f, 0.25f, 0.292f),
                new(0.319f, 0.25f, 0.842f),
                new(-0.036f, -0.25f, 0.792f), new(-0.036f, 0.75f, 0.792f)
            });
        }

        private static Vector3[] Plutonium()
        {
            // α-Pu, twelve neighbors around site I in the monoclinic P21/m cell.
            // Zachariasen and Ellinger, https://doi.org/10.1107/S0365110X63002012
            // https://aflow.org/p/A_mP16_11_8e-001/
            const float c = 10.963f;
            const float beta = 101.79f * Mathf.Deg2Rad;
            return Normalize(new Vector3(6.183f, 4.822f, c * Mathf.Sin(beta)), new Vector3[]
            {
                new(0.345f, 0.25f, 0.162f), new(0.328f, 0.25f, -0.074f),
                new(0.128f, 0.25f, 0.340f), new(0.767f, 0.25f, 0.168f),
                new(0.131f, -0.25f, 0.106f), new(0.131f, 0.75f, 0.106f),
                new(0.527f, -0.25f, 0.347f), new(0.527f, 0.75f, 0.347f),
                new(0.672f, -0.25f, 0.074f), new(0.672f, 0.75f, 0.074f),
                new(0.657f, 0.25f, 0.457f), new(-0.233f, 0.25f, 0.168f),
                new(-0.131f, 0.25f, -0.106f)
            }, c * Mathf.Cos(beta));
        }

        private static Vector3[] Normalize(Vector3 cellScale, Vector3[] sites, float cellShear = 0f)
        {
            var center = Vector3.zero;
            for (int i = 0; i < sites.Length; i++)
            {
                Vector3 fractional = sites[i];
                sites[i] = Vector3.Scale(fractional, cellScale);
                sites[i].x += fractional.z * cellShear;
                center += sites[i];
            }

            float minDistanceSquared = float.PositiveInfinity;
            for (int i = 0; i < sites.Length; i++)
            {
                for (int j = i + 1; j < sites.Length; j++)
                {
                    float distanceSquared = (sites[i] - sites[j]).sqrMagnitude;
                    minDistanceSquared = Mathf.Min(minDistanceSquared, distanceSquared);
                }
            }

            center /= sites.Length;
            float spacing = Mathf.Sqrt(minDistanceSquared);
            for (int i = 0; i < sites.Length; i++)
                sites[i] = (sites[i] - center) / spacing;

            return sites;
        }
    }
}
