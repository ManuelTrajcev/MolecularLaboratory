using System.Collections.Generic;
using MolecularLab.Chemistry;

namespace MolecularLab.UI
{
    // A display fragment may contain many more atoms than its chemical symbol implies.
    // Only an authored compound can be counted by the level's recipe.
    internal sealed class ElementSample
    {
        internal readonly ElementSO Element;
        internal readonly CompoundSO Ingredient;
        internal readonly string Formula, Name, Description;
        internal readonly SampleShape Shape;
        internal readonly int Count;

        internal ElementSample(CompoundSO ingredient)
        {
            Ingredient = ingredient;
            Formula = ingredient.Formula;
            Name = Formula switch
            {
                "C" => "Carbon atom",
                "Fe" => "Iron atom",
                "O" => "Oxygen atom",
                _ => ingredient.CompoundName.Trim()
            };
            if (ingredient.Inputs.Count == 1)
            {
                Element = ingredient.Inputs[0].element;
                Count = ingredient.Inputs[0].count;
            }
            Description = Formula switch
            {
                "S" or "Fe" => "One atom in\nthe equation",
                "S8" => "Eight atoms\nin a ring",
                "O2" => "Two atoms in the\noxygen we breathe",
                "O3" => "Two equal bonds\nin a bent shape",
                _ when Count == 1 => "One atom",
                _ => Element ? $"{Count} atoms bonded\ntogether" : "Compound"
            };
        }

        private ElementSample(ElementSO element, string name, string description, SampleShape shape, int count)
        {
            Element = element;
            Name = name;
            Description = description;
            Shape = shape;
            Count = shape == SampleShape.Default ? count : SampleLayout.AtomCount(shape, element.AtomicNumber);
            Formula = element.Symbol + (count > 1 ? count.ToString() : "");
        }

        internal string Label => Shape == SampleShape.Default ? BenchRecipe.Formula(Formula)
            : $"{Name} ({BenchRecipe.Formula(Formula)})";

        internal static string Overview(IReadOnlyList<ElementSample> forms)
        {
            if (forms.Count == 1) return forms[0].Description;
            return forms[0].Element.AtomicNumber switch
            {
                8 => "Atom, oxygen gas\nand ozone",
                _ => string.Join("  ·  ", FormLabels(forms))
            };
        }

        private static IEnumerable<string> FormLabels(IReadOnlyList<ElementSample> forms)
        {
            foreach (var form in forms) yield return BenchRecipe.Formula(form.Formula);
        }

        // Keep unusual conditions and equation symbols explicit. Models of solids show only a small part.
        internal static List<ElementSample> For(ElementSO e, CompoundSO[] authored)
        {
            var samples = new List<ElementSample>();
            void Add(string name, string info, SampleShape shape = SampleShape.Default, int count = 1)
                => samples.Add(new ElementSample(e, name, info, shape, count));

            foreach (var form in authored)
                if (form && form.Inputs.Count == 1 && form.Inputs[0].element == e)
                    samples.Add(new ElementSample(form));

            switch (e.AtomicNumber)
            {
                case 6:
                    if (!samples.Exists(sample => sample.Count == 1))
                        Add("Carbon atom", "One carbon atom");
                    break;
                case 8:
                    if (!samples.Exists(sample => sample.Count == 1))
                        Add("Oxygen atom", "One oxygen atom");
                    break;
                case 9: case 35: case 53:
                    Add(e.ElementName, "Two atoms bonded\ntogether", count: 2);
                    break;
                case 15:
                    Add("White phosphorus", "Four atoms in a\ntriangular pyramid", SampleShape.Tetrahedron, 4);
                    break;
                case 16:
                    Add("Sulfur vapor", "Pairs of atoms in\nvery hot sulfur gas", count: 2);
                    break;
                case 34:
                    Add("Red selenium", "Eight atoms\nin a ring", count: 8);
                    break;
                case 52:
                    Add("Tellurium", "Three atoms per turn\nin a spiral chain", SampleShape.Chain);
                    break;
                case 5:
                    Add("Boron", "12 atoms in a\n20-sided cage", SampleShape.Icosahedron);
                    break;
                case 14: case 32:
                    Add(e.ElementName, "Four neighbors per\natom in the crystal", SampleShape.Diamond);
                    break;
                case 33: case 51: case 83:
                    Add(e.ElementName, "Atoms arranged\nin folded layers", SampleShape.Layer);
                    break;
                case 2: case 10: case 18: case 36: case 54: case 86:
                    Add(e.ElementName, "A gas made of\nseparate atoms");
                    break;
                case 80:
                    Add("Mercury", "Liquid metal\nOne atom shown");
                    break;
                case 85: case 87: case >= 99:
                    Add(e.ElementName, "Rare element\nOne atom shown");
                    break;
                case 3: case 11: case 19: case 23: case 24: case 37: case 41:
                case 42: case 55: case 56: case 63: case 73: case 74: case 88:
                    Add(e.ElementName, "Atoms at the corners\nand center of a cube", SampleShape.BodyCentered);
                    break;
                case 13: case 20: case 28: case 29: case 38: case 45: case 46: case 47:
                case 58: case 70: case 77: case 78: case 79: case 82: case 89: case 90:
                    Add(e.ElementName, "Atoms at corners and\ncenters of cube faces", SampleShape.FaceCentered);
                    break;
                case 4: case 12: case 21: case 22: case 27: case 30: case 39: case 40:
                case 43: case 44: case 48: case 64: case 65: case 66: case 67: case 68:
                case 69: case 71: case 72: case 75: case 76: case 81:
                    Add(e.ElementName, "Hexagonal layers\nrepeat every 2 layers", SampleShape.Hexagonal);
                    break;
                case 57: case 59: case 60: case 61: case 95: case 96: case 97: case 98:
                    Add(e.ElementName, "Hexagonal layers\nrepeat every 4 layers", SampleShape.DoubleHexagonal);
                    break;
                case 62:
                    Add(e.ElementName, "The pattern repeats\nevery 9 layers", SampleShape.Samarium);
                    break;
                case 49: case 91:
                    Add(e.ElementName, "Atoms at the corners\nand center of a box", SampleShape.Tetragonal);
                    break;
                case 84:
                    Add(e.ElementName, "Atoms at the\ncorners of a cube", SampleShape.SimpleCubic);
                    break;
                case 25: case 31: case 50: case 92: case 93: case 94:
                    string pattern = e.AtomicNumber switch
                    {
                        25 => "Two shells around\na central atom",
                        31 => "Close pairs of atoms\nin a crystal",
                        50 => "White tin crystal\nwith staggered rows",
                        92 => "Atoms in rippled\nsheets",
                        93 => "Uneven rows in a\nbox-shaped cell",
                        _ => "Atoms in a tilted\ncrystal cell"
                    };
                    Add(e.ElementName, pattern, SampleShape.Crystal);
                    break;
                default:
                    // H, N, Cl and Fe use the scene forms. Never invent a crystal if one is missing.
                    if (samples.Count == 0)
                        Add(e.ElementName, "One atom");
                    break;
            }
            return samples;
        }
    }
}
