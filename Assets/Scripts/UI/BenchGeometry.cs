using System;
using System.Collections.Generic;
using MolecularLab.Chemistry;
using UnityEngine;

namespace MolecularLab.UI
{
    internal sealed class BenchGeometry
    {
        internal sealed class Atom
        {
            internal readonly ElementSO Element;
            internal Vector3 Position;
            internal float Radius;

            internal Atom(ElementSO element)
            {
                Element = element;
                Radius = element.AtomicNumber switch
                {
                    1 => 0.69f,
                    17 => 1f,
                    _ => Mathf.Clamp(0.53f + 5f * element.DisplayRadius, 0.64f, 1.12f)
                };
            }
        }

        internal readonly List<Atom> Atoms = new List<Atom>();
        internal readonly List<(int first, int second, int order)> Bonds = new List<(int, int, int)>();
        // Cell outlines and packing guides are not covalent bonds.
        internal readonly List<(int first, int second)> Guides = new();
        internal readonly bool IsCarbonDioxide;
        internal readonly bool IsOzone;

        internal BenchGeometry(IReadOnlyList<ElementSO> elements, bool bonded, float maxWidth, float maxHeight,
            bool completedProduct, SampleShape shape = SampleShape.Default)
        {
            foreach (ElementSO element in elements)
            {
                if (element != null)
                    Atoms.Add(new Atom(element));
            }

            if (Atoms.Count == 0)
                return;

            if (shape != SampleShape.Default)
                SampleLayout.Position(shape, Atoms, Bonds, Guides);
            else if (bonded && Atoms.Count > 1)
            {
                // Sort by atomic number so products look the same regardless of input order.
                Atoms.Sort((a, b) => a.Element.AtomicNumber.CompareTo(b.Element.AtomicNumber));
                IsCarbonDioxide = Matches("C", "O", "O");
                if (Atoms.Count == 2)
                    PositionPair();
                else if (Matches("H", "H", "O"))
                    PositionBent(104.5f, 1);
                else if (Matches("O", "O", "S"))
                    PositionBent(119.5f, 2);
                else if (Matches("O", "O", "O"))
                {
                    IsOzone = true;
                    PositionBent(116.8f, 1);
                }
                else if (Matches("S", "S", "S", "S", "S", "S", "S", "S") ||
                         Matches("Se", "Se", "Se", "Se", "Se", "Se", "Se", "Se"))
                {
                    for (int i = 0; i < 8; i++)
                    {
                        float angle = i * Mathf.PI / 4;
                        // Tilt the crown so its alternating heights are visible from the bench.
                        float depth = i % 2 == 0 ? .39f : -.39f;
                        Atoms[i].Radius = .72f;
                        Atoms[i].Position = Quaternion.Euler(31, 0, 0) *
                            new Vector3(3.2f * Mathf.Cos(angle), 3.2f * Mathf.Sin(angle), depth);
                        Bonds.Add((i, (i + 1) % 8, 1));
                    }
                }
                else if (IsCarbonDioxide)
                {
                    Vector3 direction = completedProduct
                        ? Quaternion.AngleAxis(18f, Vector3.forward) * Vector3.right
                        : Vector3.right;
                    float spacing = completedProduct ? 1.15f : 1.28f;
                    PositionAround(0, 1, -direction, spacing, 2);
                    PositionAround(0, 2, direction, spacing, 2);
                }
                else if (Matches("H", "H", "H", "N"))
                    PositionPyramid();
                else if (Matches("H", "H", "H", "H", "C"))
                    PositionTetrahedron();
                else if (Matches("H", "H", "C", "O", "O", "O"))
                    PositionCarbonicAcid();
                else if (Matches("O", "O", "O", "Fe", "Fe"))
                    PositionIronOxide();
                else if (Atoms.Count == 24 && Atoms[0].Element.Symbol == "H" && Atoms[11].Element.Symbol == "H"
                    && Atoms[12].Element.Symbol == "C" && Atoms[17].Element.Symbol == "C"
                    && Atoms[18].Element.Symbol == "O" && Atoms[23].Element.Symbol == "O")
                    PositionGlucose();
                else
                    PositionGrid(maxWidth / maxHeight);

            }
            else
            {
                PositionGrid(maxWidth / maxHeight);
            }

            CenterAndFit(maxWidth, maxHeight);
        }

        private bool Matches(params string[] symbols)
        {
            if (Atoms.Count != symbols.Length)
                return false;

            for (int i = 0; i < symbols.Length; i++)
            {
                if (!string.Equals(Atoms[i].Element.Symbol, symbols[i], StringComparison.Ordinal))
                    return false;
            }
            return true;
        }

        private void PositionPair()
        {
            bool hydrogenChloride = Matches("H", "Cl");
            Vector3 direction = hydrogenChloride ? new Vector3(1f, 0.23f, 0f) : new Vector3(1f, 0.14f, 0f);
            int order = Matches("O", "O") || Matches("S", "S") ? 2 : 1;
            if (Matches("N", "N") || Matches("C", "O"))
                order = 3;
            PositionAround(0, 1, direction, hydrogenChloride ? 1.22f : 1.3f, order);
        }

        private void PositionBent(float bondAngle, int order)
        {
            float angle = bondAngle * 0.5f * Mathf.Deg2Rad;
            float horizontal = Mathf.Sin(angle);
            float vertical = -Mathf.Cos(angle);
            PositionAround(2, 0, new Vector3(-horizontal, vertical, 0f), 1.33f, order);
            PositionAround(2, 1, new Vector3(horizontal, vertical, 0f), 1.33f, order);
        }

        private void PositionPyramid()
        {
            // Three equally spaced hydrogens below N, with H–N–H angles of 106.7°.
            float depth = Mathf.Sqrt((1 + 2 * Mathf.Cos(106.7f * Mathf.Deg2Rad)) / 3);
            var direction = new Vector3(0, -Mathf.Sqrt(1 - depth * depth), -depth);
            var tilt = Quaternion.AngleAxis(-11, Vector3.right);
            for (int i = 0; i < 3; i++)
                PositionAround(3, i, tilt * Quaternion.AngleAxis(120 * i, Vector3.forward) * direction, 1.32f);
        }

        private void PositionTetrahedron()
        {
            // Alternating cube corners form a tetrahedron and expose all five labels.
            PositionAround(4, 0, new Vector3(-1f, 1f, 1f), 1.43f);
            PositionAround(4, 1, new Vector3(1f, 1f, -1f), 1.43f);
            PositionAround(4, 2, new Vector3(-1f, -1f, -1f), 1.43f);
            PositionAround(4, 3, new Vector3(1f, -1f, 1f), 1.43f);
        }

        private void PositionCarbonicAcid()
        {
            var left = new Vector3(-0.87f, -0.50f, 0f);
            var right = new Vector3(0.87f, -0.50f, 0f);
            PositionAround(2, 3, left, 1.33f);
            PositionAround(2, 4, right, 1.33f);
            PositionAround(2, 5, Vector3.up, 1.33f, 2);
            PositionAround(3, 0, new Vector3(-1f, 0.24f, -0.22f), 1.25f);
            PositionAround(4, 1, new Vector3(1f, 0.24f, 0.22f), 1.25f);
        }

        private void PositionGlucose()
        {
            // Move the twelve hydrogens behind C and O to match the chamber's site order.
            Atoms.AddRange(Atoms.GetRange(0, 12));
            Atoms.RemoveRange(0, 12);
            for (int i = 0; i < Atoms.Count; i++)
            {
                Atoms[i].Position = GlucoseStructure.Positions[i];
                Atoms[i].Radius = Atoms[i].Element.Symbol == "H" ? .47f : .66f;
            }
            foreach (var (first, second) in GlucoseStructure.Bonds)
                Bonds.Add((first, second, 1));
        }

        private void PositionIronOxide()
        {
            // Simplified hematite lattice fragment: two iron ions share a triangular face of oxygen ions.
            const int leftIron = 3;
            const int rightIron = 4;
            Atoms[leftIron].Position = new Vector3(-2.7f, 0f, 0f);
            Atoms[rightIron].Position = new Vector3(2.7f, 0f, 0f);
            // Compress depth so the front connector stays clear of both Fe labels during rotation.
            Atoms[0].Position = new Vector3(0f, 2.3f, .5f);
            Atoms[1].Position = new Vector3(0f, 0f, -1f);
            Atoms[2].Position = new Vector3(0f, -2.3f, .5f);

            for (int oxygen = 0; oxygen < leftIron; oxygen++)
            {
                Bonds.Add((leftIron, oxygen, 1));
                Bonds.Add((rightIron, oxygen, 1));
            }
        }

        private void PositionGrid(float aspect)
        {
            // Composition alone does not specify a bond graph for an arbitrary compound.
            int columns = Mathf.Clamp(Mathf.CeilToInt(Mathf.Sqrt(Atoms.Count * aspect)), 1, Atoms.Count);
            for (int i = 0; i < Atoms.Count; i++)
            {
                int row = i / columns;
                int rowColumns = Mathf.Min(columns, Atoms.Count - row * columns);
                float column = i % columns - (rowColumns - 1) * 0.5f;
                Atoms[i].Position = new Vector3(column * 2.54f, row * -2.54f, 0f);
            }
        }

        private void PositionAround(int center, int outer, Vector3 direction, float gapScale, int order = 1)
        {
            float distance = (Atoms[center].Radius + Atoms[outer].Radius) * gapScale;
            Atoms[outer].Position = Atoms[center].Position + direction.normalized * distance;
            Bonds.Add((center, outer, order));
        }

        private void CenterAndFit(float maxWidth, float maxHeight)
        {
            Vector3 minimum = Vector3.positiveInfinity;
            Vector3 maximum = Vector3.negativeInfinity;
            foreach (Atom atom in Atoms)
            {
                var radius = Vector3.one * atom.Radius;
                minimum = Vector3.Min(minimum, atom.Position - radius);
                maximum = Vector3.Max(maximum, atom.Position + radius);
            }

            Vector3 center = (minimum + maximum) * 0.5f;
            Vector3 size = maximum - minimum;
            float width = size.x;
            float height = size.y;

            // Reserve room for the largest projected center shifts from the idle rotation.
            foreach (Atom atom in Atoms)
            {
                Vector3 offset = atom.Position - center;
                float x = Mathf.Abs(offset.x);
                float y = Mathf.Abs(offset.y);
                float z = Mathf.Abs(offset.z);
                width = Mathf.Max(width, 2f * (x + atom.Radius + y * 0.036f + z * 0.123f));
                height = Mathf.Max(height, 2f * (y + atom.Radius + x * 0.025f + z * 0.088f));
            }

            float scale = Mathf.Min(maxWidth / width, maxHeight / height);
            foreach (Atom atom in Atoms)
            {
                atom.Position = (atom.Position - center) * scale;
                atom.Radius *= scale;
            }
        }
    }
}
