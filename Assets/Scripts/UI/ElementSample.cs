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
                "O3" => "Three atoms in\na bent shape",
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
            Count = shape == SampleShape.Default ? count : SampleLayout.AtomCount(shape);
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
                    Add("Tellurium", "Atoms linked\nin long chains", SampleShape.Chain);
                    break;
                case 5:
                    Add("Boron", "Atoms linked in\na solid network", SampleShape.Network);
                    break;
                case 14: case 32:
                    Add(e.ElementName, "Atoms linked in\na 3D network", SampleShape.Diamond);
                    break;
                case 33: case 51: case 83:
                    Add(e.ElementName, "Atoms arranged\nin folded layers", SampleShape.Layer);
                    break;
                case 2: case 10: case 18: case 36: case 54: case 86:
                    Add(e.ElementName, "A gas made of\nseparate atoms");
                    break;
                case 80:
                    Add("Mercury", "A metal that flows\nat room temperature", SampleShape.Liquid);
                    break;
                case 85: case 87: case >= 100:
                    Add(e.ElementName, "Rare element\nSingle atom model");
                    break;
                case 3: case 11: case 19: case 23: case 24: case 37: case 41:
                case 42: case 55: case 56: case 73: case 74:
                    Add(e.ElementName, "An atom at the center\nof a cube of atoms", SampleShape.BodyCentered);
                    break;
                case 4: case 12: case 21: case 22: case 27: case 30: case 39: case 40:
                case 43: case 44: case 48: case 64: case 65: case 66: case 67: case 68:
                case 69: case 71: case 72: case 75: case 76:
                    Add(e.ElementName, "Atoms packed in\nhexagonal layers", SampleShape.Hexagonal);
                    break;
                default:
                    if (samples.Count == 0)
                        Add(e.ElementName, "A small part of\na metal crystal", SampleShape.Metal);
                    break;
            }
            return samples;
        }
    }
}
