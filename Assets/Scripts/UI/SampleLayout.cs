using System.Collections.Generic;
using UnityEngine;

namespace MolecularLab.UI
{
    internal enum SampleShape
    {
        Default,
        SimpleCubic,
        BodyCentered,
        FaceCentered,
        Tetragonal,
        Hexagonal,
        DoubleHexagonal,
        Samarium,
        Crystal,
        Diamond,
        Tetrahedron,
        Chain,
        Layer,
        Icosahedron
    }

    // Finite samples of an extended solid, plus the P4 molecule. All coordinates are
    // in crystal space. Rotate only the displayed positions, never the source sites.
    internal static class SampleLayout
    {
        private static readonly Dictionary<(SampleShape, int), Vector3[]> _sites = new();

        internal static int AtomCount(SampleShape shape, int number) => Sites(shape, number).Length;

        internal static bool IsCrystal(this SampleShape shape) =>
            shape is not (SampleShape.Default or SampleShape.Tetrahedron);

        internal static bool ShowsBonds(this SampleShape shape) =>
            shape is SampleShape.Diamond or SampleShape.Tetrahedron or SampleShape.Chain or SampleShape.Layer;

        private static Vector3[] Sites(SampleShape shape, int number)
        {
            if (_sites.TryGetValue((shape, number), out var sites)) return sites;
            return _sites[(shape, number)] = shape switch
            {
                SampleShape.SimpleCubic or SampleShape.BodyCentered or SampleShape.FaceCentered => Cell(shape),
                SampleShape.Tetragonal => Cell(shape, number == 49 ? 494.61f / 325.23f : 323.8f / 392.5f),
                SampleShape.Hexagonal => Hexagonal(),
                SampleShape.DoubleHexagonal => Layers("ABAC"),
                SampleShape.Samarium => Layers("ABABCBCAC"),
                SampleShape.Crystal => CrystalSites.For(number),
                SampleShape.Diamond => Diamond(),
                SampleShape.Tetrahedron => Tetrahedron(),
                SampleShape.Chain => Tellurium(),
                SampleShape.Layer => FoldedLayer(),
                SampleShape.Icosahedron => Boron(),
                _ => throw new System.ArgumentOutOfRangeException(nameof(shape))
            };
        }

        internal static void Position(SampleShape shape, List<BenchGeometry.Atom> atoms,
            List<(int first, int second, int order)> bonds, List<(int first, int second)> guides)
        {
            int number = atoms[0].Element.AtomicNumber;
            var sites = Sites(shape, number);
            // Spacings are idealized for legibility. Lower-symmetry metals have several
            // unequal nearest contacts, measured relative to their shortest separation.
            float cutoff = number switch
            {
                25 => 1.25f, 31 => 1.14f, 50 => 1.06f, 92 => 1.22f, 93 => 1.18f, 94 => 1.32f,
                _ => 1.01f
            };
            float spacing = float.PositiveInfinity;
            for (int i = 0; i < sites.Length; i++)
                for (int j = 0; j < i; j++)
                    spacing = Mathf.Min(spacing, Vector3.Distance(sites[i], sites[j]));

            // Choose the viewing direction and ball size together so the near and far
            // sites remain distinct even as the bench gently rotates the sample.
            var (rotation, relativeRadius) = View(shape, number);
            float radius = spacing * relativeRadius;

            for (int i = 0; i < sites.Length; i++)
            {
                atoms[i].Position = rotation * sites[i];
                atoms[i].Radius = radius;
                for (int j = 0; j < i; j++)
                {
                    // Draw the cell outline as well as the center-to-corner guides.
                    if (shape is SampleShape.BodyCentered or SampleShape.Tetragonal)
                    {
                        if (i == 8 || (i ^ j) is 1 or 2 or 4) guides.Add((j, i));
                        continue;
                    }
                    if (Vector3.Distance(sites[i], sites[j]) > spacing * cutoff) continue;
                    // Trace the two shells from the central manganese atom, omitting
                    // the cross-links between shells that would obscure the center.
                    if (number == 25 && j != 0) continue;
                    if (shape.ShowsBonds()) bonds.Add((j, i, 1));
                    else guides.Add((j, i));
                }
            }
        }

        private static (Quaternion, float) View(SampleShape shape, int number) => shape switch
        {
            SampleShape.SimpleCubic => (Quaternion.Euler(25, 26, 0), .19f),
            SampleShape.FaceCentered => (Quaternion.Euler(26, 69, 0), .16f),
            SampleShape.BodyCentered => (Quaternion.Euler(20, 59, 0), .18f),
            SampleShape.Tetragonal when number == 49 => (Quaternion.Euler(28, 59, 0), .19f),
            SampleShape.Tetragonal => (Quaternion.Euler(56, 11, 0), .18f),
            SampleShape.Hexagonal => (Quaternion.Euler(18, 0, 0), .15f),
            SampleShape.DoubleHexagonal or SampleShape.Samarium => (Quaternion.Euler(7, 14, 72), .16f),
            SampleShape.Diamond => (Quaternion.Euler(1, 20, 0), .16f),
            SampleShape.Chain => (Quaternion.Euler(8, -12, 12), .24f),
            SampleShape.Layer => (Quaternion.Euler(20, 0, 0), .24f),
            SampleShape.Icosahedron => (Quaternion.Euler(0, 21, 0), .14f),
            // Look along one vertex of P4 to expose all six edges of the pyramid.
            SampleShape.Tetrahedron => (Quaternion.Euler(45, -35.264f, 0), .21f),
            SampleShape.Crystal => number switch
            {
                25 => (Quaternion.Euler(-24, 51, 0), .12f),
                31 => (Quaternion.Euler(-55, 17, 0), .16f),
                50 => (Quaternion.Euler(34, 44, 0), .16f),
                92 => (Quaternion.Euler(0, 64, 0), .16f),
                93 => (Quaternion.Euler(34, 61, 0), .15f),
                94 => (Quaternion.Euler(31, -55, 0), .15f),
                _ => throw new System.ArgumentOutOfRangeException(nameof(number))
            },
            _ => throw new System.ArgumentOutOfRangeException(nameof(shape))
        };

        private static Vector3[] Cell(SampleShape shape, float height = 1f)
        {
            var sites = new List<Vector3>();
            for (int i = 0; i < 8; i++)
                sites.Add(new Vector3((i & 1) - .5f, (((i >> 1) & 1) - .5f) * height, (i >> 2) - .5f));
            if (shape == SampleShape.FaceCentered)
            {
                foreach (var axis in new[] { Vector3.right, Vector3.up, Vector3.forward })
                {
                    sites.Add(.5f * axis);
                    sites.Add(-.5f * axis);
                }
            }
            else if (shape != SampleShape.SimpleCubic) sites.Add(Vector3.zero);
            return sites.ToArray();
        }

        // A central atom, six neighbors in its plane, and three in each adjacent plane.
        private static Vector3[] Hexagonal()
        {
            var sites = new List<Vector3> { Vector3.zero };
            for (int i = 0; i < 6; i++)
            {
                float angle = i * Mathf.PI / 3;
                sites.Add(new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)));
                if (i % 2 != 0) continue;
                float hole = angle + Mathf.PI / 6;
                var offset = new Vector3(Mathf.Cos(hole), 0, Mathf.Sin(hole)) / Mathf.Sqrt(3);
                sites.Add(offset + Vector3.up * Mathf.Sqrt(2f / 3));
                sites.Add(offset - Vector3.up * Mathf.Sqrt(2f / 3));
            }
            return sites.ToArray();
        }

        // Each triangular layer lies in the hollows of the one below it.
        private static Vector3[] Layers(string repeat)
        {
            var sites = new List<Vector3>();
            for (int i = 0; i < repeat.Length; i++)
            {
                float angle = (repeat[i] - 'A') * 2 * Mathf.PI / 3;
                var offset = new Vector3(Mathf.Cos(angle) / 3, i * Mathf.Sqrt(2f / 3), Mathf.Sin(angle) / 3);
                sites.Add(offset);
                sites.Add(offset + Vector3.right);
                sites.Add(offset + new Vector3(.5f, 0f, Mathf.Sqrt(3) / 2));
            }
            return sites.ToArray();
        }

        private static Vector3[] Tetrahedron() => new Vector3[]
        {
            new(1, 1, 1), new(1, -1, -1), new(-1, 1, -1), new(-1, -1, 1)
        };

        private static Vector3[] Diamond()
        {
            var sites = new List<Vector3> { Vector3.zero };
            var directions = Tetrahedron();
            foreach (var first in directions)
            {
                sites.Add(first);
                foreach (var second in directions)
                    if (first != second) sites.Add(first - second);
            }
            return sites.ToArray();
        }

        private static Vector3[] Tellurium()
        {
            var sites = new Vector3[7];
            for (int i = 0; i < sites.Length; i++)
            {
                float angle = i * 2 * Mathf.PI / 3;
                sites[i] = new Vector3(.67f * i, .44f * Mathf.Cos(angle), .44f * Mathf.Sin(angle));
            }
            return sites;
        }

        // Two fused six-membered rings from a buckled honeycomb sheet.
        private static Vector3[] FoldedLayer()
        {
            var sites = new List<Vector3>();
            for (int i = 0; i < 6; i++)
            {
                float angle = (i + .5f) * Mathf.PI / 3;
                var vertex = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle), i % 2 == 0 ? .22f : -.22f);
                sites.Add(vertex);
                if (i != 2 && i != 3) sites.Add(vertex + Vector3.right * Mathf.Sqrt(3));
            }
            return sites.ToArray();
        }

        // The icosahedral building block of crystalline boron has multicenter bonds.
        private static Vector3[] Boron()
        {
            float phi = (1 + Mathf.Sqrt(5)) / 2;
            var sites = new List<Vector3>();
            foreach (int a in new[] { -1, 1 })
                foreach (float b in new[] { -phi, phi })
                {
                    sites.Add(new Vector3(0, a, b));
                    sites.Add(new Vector3(a, b, 0));
                    sites.Add(new Vector3(b, 0, a));
                }
            return sites.ToArray();
        }
    }
}
