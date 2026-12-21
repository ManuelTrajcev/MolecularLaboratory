using System.Collections.Generic;
using UnityEngine;

namespace MolecularLab.UI
{
    internal enum SampleShape
    {
        Default,
        Metal,
        BodyCentered,
        Hexagonal,
        Liquid,
        Diamond,
        Tetrahedron,
        Chain,
        Layer,
        Network
    }

    internal static class SampleLayout
    {
        private static readonly Vector3[] _tetrahedralDirections =
        {
            new Vector3(1f, 1f, 1f).normalized,
            new Vector3(1f, -1f, -1f).normalized,
            new Vector3(-1f, 1f, -1f).normalized,
            new Vector3(-1f, -1f, 1f).normalized
        };

        internal static int AtomCount(SampleShape shape) => shape switch
        {
            SampleShape.Metal or SampleShape.Hexagonal => 13,
            SampleShape.BodyCentered => 9,
            SampleShape.Liquid => 11,
            SampleShape.Diamond => 17,
            SampleShape.Tetrahedron => 4,
            SampleShape.Chain => 7,
            SampleShape.Layer => 12,
            SampleShape.Network => 10,
            _ => 0
        };

        internal static void Position(SampleShape shape, List<BenchGeometry.Atom> atoms,
            List<(int first, int second, int order)> bonds)
        {
            switch (shape)
            {
                case SampleShape.Metal:
                case SampleShape.BodyCentered:
                case SampleShape.Hexagonal:
                    PositionMetal(atoms, shape);
                    break;
                case SampleShape.Liquid:
                    PositionLiquid(atoms);
                    break;
                case SampleShape.Diamond:
                    PositionDiamond(atoms, bonds);
                    break;
                case SampleShape.Tetrahedron:
                    PositionTetrahedron(atoms, bonds);
                    break;
                case SampleShape.Chain:
                    PositionChain(atoms, bonds);
                    break;
                case SampleShape.Layer:
                    PositionLayer(atoms, bonds);
                    break;
                case SampleShape.Network:
                    PositionNetwork(atoms, bonds);
                    break;
            }
        }

        private static void PositionMetal(List<BenchGeometry.Atom> atoms, SampleShape shape)
        {
            Quaternion view = Quaternion.Euler(22f, 17f, 8f);
            if (shape == SampleShape.BodyCentered)
            {
                SetAtom(atoms[0], Vector3.zero, .866f);
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) * 2 - 1, (i & 2) - 1, (i >> 2) * 2 - 1);
                    SetAtom(atoms[i + 1], view * corner, .866f);
                }
                return;
            }
            if (shape == SampleShape.Hexagonal)
            {
                // Six in the middle layer, with matching triangles above and below.
                SetAtom(atoms[0], Vector3.zero, .5f);
                for (int i = 0; i < 6; i++)
                {
                    float angle = i * Mathf.PI / 3f;
                    SetAtom(atoms[i + 1], view * new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)), .5f);
                    float upper = 2 * angle + Mathf.PI / 6;
                    var site = new Vector3(Mathf.Cos(upper), 0, Mathf.Sin(upper)) / Mathf.Sqrt(3);
                    site.y = i < 3 ? .8165f : -.8165f;
                    SetAtom(atoms[i + 7], view * site, .5f);
                }
                return;
            }

            // One site and its twelve nearest neighbours in a face-centred cubic lattice.
            SetAtom(atoms[0], Vector3.zero, .7071f);
            int index = 1;
            for (int first = -1; first <= 1; first += 2)
            {
                for (int second = -1; second <= 1; second += 2)
                {
                    SetAtom(atoms[index++], view * new Vector3(first, second, 0f), .7071f);
                    SetAtom(atoms[index++], view * new Vector3(first, 0f, second), .7071f);
                    SetAtom(atoms[index++], view * new Vector3(0f, first, second), .7071f);
                }
            }
        }

        private static void PositionLiquid(List<BenchGeometry.Atom> atoms)
        {
            // Unevenly packed sites within a flattened droplet.
            Vector3[] positions =
            {
                new Vector3(-1.52f, -.27f, .21f),
                new Vector3(-.91f, .46f, .22f),
                new Vector3(.12f, .65f, .21f),
                new Vector3(1.02f, .34f, .42f),
                new Vector3(1.56f, -.30f, .16f),
                new Vector3(-.57f, -.45f, .44f),
                new Vector3(.43f, -.46f, .46f),
                new Vector3(-.96f, .02f, -.53f),
                new Vector3(-.09f, .23f, -.53f),
                new Vector3(.92f, -.08f, -.45f),
                new Vector3(-.11f, -.66f, -.35f)
            };
            for (int i = 0; i < positions.Length; i++)
                SetAtom(atoms[i], positions[i], .51f);
        }

        private static void PositionDiamond(List<BenchGeometry.Atom> atoms,
            List<(int first, int second, int order)> bonds)
        {
            // Alternate the tetrahedra on the two diamond sublattices.
            Quaternion view = Quaternion.Euler(178f, 166f, 7f);
            SetAtom(atoms[0], Vector3.zero, .25f);
            int outer = 5;
            for (int i = 0; i < _tetrahedralDirections.Length; i++)
            {
                int inner = i + 1;
                SetAtom(atoms[inner], view * _tetrahedralDirections[i], .25f);
                bonds.Add((0, inner, 1));

                for (int j = 0; j < _tetrahedralDirections.Length; j++)
                {
                    if (i == j)
                        continue;

                    Vector3 position = _tetrahedralDirections[i] - _tetrahedralDirections[j];
                    SetAtom(atoms[outer], view * position, .25f);
                    bonds.Add((inner, outer, 1));
                    outer++;
                }
            }
        }

        private static void PositionTetrahedron(List<BenchGeometry.Atom> atoms,
            List<(int first, int second, int order)> bonds)
        {
            Quaternion view = Quaternion.Euler(12f, -9f, 8f);
            for (int i = 0; i < _tetrahedralDirections.Length; i++)
            {
                SetAtom(atoms[i], view * _tetrahedralDirections[i], .31f);
                for (int j = 0; j < i; j++)
                    bonds.Add((j, i, 1));
            }
        }

        private static void PositionChain(List<BenchGeometry.Atom> atoms,
            List<(int first, int second, int order)> bonds)
        {
            for (int i = 0; i < atoms.Count; i++)
            {
                float angle = i * 108f * Mathf.Deg2Rad;
                var position = new Vector3(i * .59f, .40f * Mathf.Cos(angle), .40f * Mathf.Sin(angle));
                SetAtom(atoms[i], position, .25f);
                if (i > 0)
                    bonds.Add((i - 1, i, 1));
            }
        }

        private static void PositionLayer(List<BenchGeometry.Atom> atoms,
            List<(int first, int second, int order)> bonds)
        {
            const int chainLength = 6;
            Quaternion view = Quaternion.Euler(18f, -12f, -10f);
            for (int row = 0; row < 2; row++)
            {
                float side = row == 0 ? -1f : 1f;
                for (int column = 0; column < chainLength; column++)
                {
                    bool bridge = column % 2 == 0;
                    int index = row * chainLength + column;
                    float y = side * (bridge ? .41f : .83f);
                    var position = new Vector3(column * .76f, y, bridge ? side * .24f : side * .62f);
                    SetAtom(atoms[index], view * position, .235f);
                    if (column > 0)
                        bonds.Add((index - 1, index, 1));
                    if (row == 1 && bridge)
                        bonds.Add((column, index, 1));
                }
            }
        }

        private static void PositionNetwork(List<BenchGeometry.Atom> atoms,
            List<(int first, int second, int order)> bonds)
        {
            const int ringSize = 5;
            Quaternion view = Quaternion.Euler(129.5f, 7f, 60.3f);
            for (int ring = 0; ring < 2; ring++)
            {
                for (int i = 0; i < ringSize; i++)
                {
                    float angle = (i * 72f + ring * 20f) * Mathf.Deg2Rad;
                    float horizontal = (ring - .5f) * 1.3f;
                    float depth = (ring - .5f) * 1.18f;
                    var position = new Vector3(horizontal + Mathf.Cos(angle), Mathf.Sin(angle),
                        depth + .24f * Mathf.Sin(2f * angle));
                    int index = ring * ringSize + i;
                    SetAtom(atoms[index], view * position, .23f);
                    bonds.Add((index, ring * ringSize + (i + 1) % ringSize, 1));
                }
            }

            bonds.Add((0, 9, 1));
            bonds.Add((1, 7, 1));
        }

        private static void SetAtom(BenchGeometry.Atom atom, Vector3 position, float radius)
        {
            atom.Position = position;
            atom.Radius = radius;
        }
    }
}
