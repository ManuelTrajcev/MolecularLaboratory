#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.Linq;
using MolecularLab.Chemistry;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

namespace MolecularLab.UI
{
    // Compile alongside BenchGeometry so the Editor can inspect the same data the preview renders.
    public static class VerifyMoleculeStructures
    {
        private const string LaboratoryScene = "Assets/Scenes/Laboratory - new models.unity";
        private const float PositionTolerance = 0.0001f;

        [MenuItem("Molecular Lab/Verify Molecule Structures")]
        public static void Run()
        {
            var elements = AssetDatabase.FindAssets("t:ElementSO", new[] { "Assets/ScriptableObjects/Elements" })
                .Select(guid => AssetDatabase.LoadAssetAtPath<ElementSO>(AssetDatabase.GUIDToAssetPath(guid)))
                .OrderBy(element => element.AtomicNumber)
                .ToArray();
            Require(elements.Select(element => element.AtomicNumber).SequenceEqual(Enumerable.Range(1, 118)),
                "Expected one element asset for each atomic number 1–118.");

            CompoundSO[] authored = ReadSceneForms();
            int formCount = 0;
            foreach (ElementSO element in elements)
            {
                var forms = ElementSample.For(element, authored);
                Require(forms.Count > 0, $"{element.Symbol} has no sample forms.");
                foreach (var form in forms)
                {
                    string context = $"{element.Symbol}, {form.Name}";
                    int expectedCount = ExpectedCount(form);
                    Require(form.Element == element && expectedCount > 0 && form.Count == expectedCount,
                        $"{context}: expected {expectedCount} atoms of {element.Symbol}, found {form.Count}.");
                    var geometry = new BenchGeometry(Enumerable.Repeat(element, form.Count).ToArray(),
                        bonded: true, maxWidth: 24f, maxHeight: 12f, completedProduct: false, shape: form.Shape);
                    var neighbors = VerifyGeometry(geometry, expectedCount, context);
                    VerifySample(form, geometry, neighbors, context);
                    formCount++;
                }
            }

            Require(formCount == 122, $"Expected 122 selectable samples. Found {formCount}.");
            VerifyMolecules(elements.ToDictionary(element => element.Symbol));
            Debug.Log($"Verified {formCount} sample forms across {elements.Length} elements and the reaction models.");
        }

        private static CompoundSO[] ReadSceneForms()
        {
            var scene = EditorSceneManager.OpenPreviewScene(LaboratoryScene);
            try
            {
                var benches = scene.GetRootGameObjects()
                    .SelectMany(root => root.GetComponentsInChildren<LaboratoryBench>(true)).ToArray();
                Require(benches.Length == 1, $"Expected one LaboratoryBench in {LaboratoryScene}.");
                var forms = new SerializedObject(benches[0]).FindProperty("elementalForms");
                Require(forms != null && forms.isArray && forms.arraySize == 8,
                    $"Expected eight elemental forms on LaboratoryBench in {LaboratoryScene}.");
                return Enumerable.Range(0, forms.arraySize).Select(index =>
                {
                    var form = forms.GetArrayElementAtIndex(index).objectReferenceValue as CompoundSO;
                    Require(form != null, $"LaboratoryBench elemental form {index} is missing.");
                    return form;
                }).ToArray();
            }
            finally
            {
                EditorSceneManager.ClosePreviewScene(scene);
            }
        }

        private static int ExpectedCount(ElementSample form)
        {
            if (form.Ingredient != null)
                return form.Ingredient.Inputs.Single().count;
            return form.Element.AtomicNumber switch
            {
                5 or 57 or 59 or 60 or 61 or 95 or 96 or 97 or 98 => 12,
                9 or 16 or 35 or 53 => 2,
                14 or 25 or 32 => 17,
                15 => 4,
                33 or 51 or 83 => 10,
                34 or 84 => 8,
                50 => 11,
                52 => 7,
                62 => 27,
                93 => 15,
                3 or 11 or 19 or 23 or 24 or 37 or 41 or 42 or 49 or 55 or 56 or 63 or 73 or 74 or 88 or 91 => 9,
                13 or 20 or 28 or 29 or 31 or 38 or 45 or 46 or 47 or 58 or 70 or 77 or 78 or 79 or 82 or 89 or 90 => 14,
                2 or 6 or 8 or 10 or 18 or 36 or 54 or 80 or 85 or 86 or 87 or >= 99 => 1,
                _ => 13
            };
        }

        private static void VerifySample(ElementSample form, BenchGeometry model, List<int>[] neighbors, string context)
        {
            if (form.Shape.IsCrystal())
                Require(form.Formula == form.Element.Symbol, $"{context}: a fragment must use the element symbol.");

            if (form.Shape.IsCrystal() && !form.Shape.ShowsBonds())
                Require(model.Bonds.Count == 0 && model.Guides.Count > 0, $"{context}: expected packing guides.");
            else
                Require(model.Guides.Count == 0, $"{context}: unexpected crystal guides.");

            var degrees = neighbors.Select(list => list.Count).ToArray();
            bool correct = form.Shape switch
            {
                SampleShape.Tetrahedron => degrees.All(d => d == 3),
                SampleShape.Icosahedron => degrees.All(d => d == 5),
                SampleShape.SimpleCubic => degrees.All(d => d == 3),
                SampleShape.FaceCentered => degrees.Count(d => d == 3) == 8 && degrees.Count(d => d == 8) == 6,
                SampleShape.BodyCentered or SampleShape.Tetragonal => degrees.Count(d => d == 8) == 1 && degrees.Count(d => d == 4) == 8,
                SampleShape.Hexagonal => degrees.Count(d => d == 12) == 1,
                SampleShape.Layer => degrees.Count(d => d == 3) == 2 && degrees.Count(d => d == 2) == 8,
                SampleShape.Diamond => degrees.Count(d => d == 4) == 5 && degrees.Count(d => d == 1) == 12,
                SampleShape.Chain => degrees.Count(d => d == 1) == 2 && degrees.Count(d => d == 2) == 5,
                _ when form.Formula is "S8" or "Se8" => degrees.All(d => d == 2),
                _ when form.Count == 2 => model.Bonds.Single().order == (form.Formula switch
                {
                    "O2" or "S2" => 2, "N2" => 3, _ => 1
                }),
                _ => true
            };
            Require(correct, $"{context}: unexpected arrangement of neighbors.");
            VerifyProjection(model, form.Shape.IsCrystal(), context);
        }

        // An atom at the back of a crystal can be hidden even when the 3D sites are distinct.
        private static void VerifyProjection(BenchGeometry model, bool crystal, string context)
        {
            for (int frame = 0; frame < 160; frame++)
            {
                Quaternion rotation = BenchModel.IdleRotation(frame * .35f, crystal);
                for (int i = 0; i < model.Atoms.Count; i++)
                {
                    var a = model.Atoms[i];
                    for (int j = 0; j < i; j++)
                    {
                        var b = model.Atoms[j];
                        Vector2 separation = rotation * (a.Position - b.Position);
                        if (separation.magnitude + PositionTolerance < a.Radius + b.Radius)
                            throw new InvalidOperationException($"{context}: atoms {i} and {j} overlap on screen at frame {frame}.");
                    }
                }
            }
        }

        private static void VerifyMolecules(IReadOnlyDictionary<string, ElementSO> elements)
        {
            var random = new System.Random(143);
            foreach (var (formula, symbols, pair, order, bondCount) in new[]
            {
                ("CO2", "C O O", ("C", "O"), 2, 2),
                ("CO", "C O", ("C", "O"), 3, 1),
                ("N2", "N N", ("N", "N"), 3, 1),
                ("NH3", "N H H H", ("N", "H"), 1, 3),
                ("SO2", "S O O", ("S", "O"), 2, 2),
                ("Fe2O3", "Fe Fe O O O", ("Fe", "O"), 1, 6),
                ("H2CO3", "H H C O O O", ("", ""), 0, 5),
                ("O2", "O O", ("O", "O"), 2, 1),
                ("H2O", "H H O", ("H", "O"), 1, 2),
                ("O3", "O O O", ("O", "O"), 1, 2),
                ("HCl", "H Cl", ("Cl", "H"), 1, 1),
                ("CH4", "H H H H C", ("C", "H"), 1, 4),
                ("C6H12O6", "H H H H H H H H H H H H C C C C C C O O O O O O", ("", ""), 1, 24)
            })
            {
                var sorted = symbols.Split(' ').Select(symbol => elements[symbol])
                    .OrderBy(element => element.AtomicNumber).ToArray();
                var shuffled = sorted.OrderBy(_ => random.Next()).ToArray();
                if (sorted.SequenceEqual(shuffled))
                    Array.Reverse(shuffled);

                foreach (var (input, inputOrder) in new[] { (sorted, "sorted"), (shuffled, "shuffled") })
                {
                    foreach (bool completed in new[] { false, true })
                    {
                        string context = $"{formula}, {inputOrder} input, completed={completed}";
                        var geometry = new BenchGeometry(input, true, 24f, 12f, completed);
                        var neighbors = VerifyGeometry(geometry, input.Length, context);
                        Require(geometry.Guides.Count == 0 && geometry.Bonds.Count == bondCount,
                            $"{context}: expected {bondCount} chemical bonds and zero guides.");
                        if (formula == "H2CO3")
                        {
                            var edges = geometry.Bonds.Select(edge =>
                                geometry.Atoms[edge.first].Element.Symbol + geometry.Atoms[edge.second].Element.Symbol + edge.order);
                            Require(edges.OrderBy(edge => edge).SequenceEqual(new[] { "CO1", "CO1", "CO2", "OH1", "OH1" }),
                                $"{context}: expected a carbonyl and two hydroxyl groups.");
                            continue;
                        }
                        foreach (var (first, second, actualOrder) in geometry.Bonds)
                        {
                            var actual = (geometry.Atoms[first].Element.Symbol, geometry.Atoms[second].Element.Symbol);
                            if (formula != "O3")
                                Require(actualOrder == order, $"{context}: unexpected order {actualOrder} for bond {actual}.");
                            Require(formula == "C6H12O6" || actual == pair || actual == (pair.Item2, pair.Item1),
                                $"{context}: unexpected element pair {actual}.");
                        }
                        if (formula == "O3")
                            Require(geometry.IsOzone && geometry.Bonds[0].order == geometry.Bonds[1].order,
                                $"{context}: the two ozone connectors should have equivalent orders.");
                        if (formula == "C6H12O6")
                        {
                            VerifyProjection(geometry, false, context);
                            VerifyGlucose(geometry, neighbors, context);
                        }
                    }
                }
            }
        }

        private static List<int>[] VerifyGeometry(BenchGeometry geometry, int expectedCount, string context)
        {
            var atoms = geometry.Atoms;
            Require(atoms.Count == expectedCount, $"{context}: expected {expectedCount} rendered atoms, found {atoms.Count}.");
            var neighbors = Enumerable.Range(0, atoms.Count).Select(_ => new List<int>()).ToArray();
            for (int first = 0; first < atoms.Count; first++)
            {
                Require(atoms[first].Radius > 0f && atoms[first].Radius < float.PositiveInfinity &&
                    atoms[first].Position.sqrMagnitude < float.PositiveInfinity,
                    $"{context}: invalid geometry on atom {first}.");
                for (int second = 0; second < first; second++)
                {
                    float distance = Vector3.Distance(atoms[first].Position, atoms[second].Position);
                    Require(distance > PositionTolerance, $"{context}: atoms {first} and {second} share a center.");
                    Require(distance + PositionTolerance >= atoms[first].Radius + atoms[second].Radius,
                        $"{context}: atoms {first} and {second} overlap in 3D.");
                }
            }

            foreach (var (first, second, order) in geometry.Bonds)
            {
                Require(order >= 1 && order <= 3, $"{context}: invalid bond order {order}.");
                AddEdge(first, second);
            }
            foreach (var (first, second) in geometry.Guides)
                AddEdge(first, second);

            var visited = new HashSet<int> { 0 };
            var frontier = new Queue<int>();
            frontier.Enqueue(0);
            while (frontier.Count > 0)
            {
                foreach (int neighbor in neighbors[frontier.Dequeue()])
                    if (visited.Add(neighbor))
                        frontier.Enqueue(neighbor);
            }
            Require(visited.Count == atoms.Count, $"{context}: the connector graph is disconnected.");
            return neighbors;

            void AddEdge(int first, int second)
            {
                Require(first >= 0 && first < atoms.Count && second >= 0 && second < atoms.Count && first != second,
                    $"{context}: invalid edge {first}–{second}.");
                Require(!neighbors[first].Contains(second), $"{context}: repeated edge {first}–{second}.");
                neighbors[first].Add(second);
                neighbors[second].Add(first);
            }
        }

        private static void VerifyGlucose(BenchGeometry geometry, IReadOnlyList<List<int>> neighbors, string context)
        {
            string Symbol(int index) => geometry.Atoms[index].Element.Symbol;
            int[] indices = Enumerable.Range(0, geometry.Atoms.Count).ToArray();
            foreach (int atom in indices)
            {
                int valence = Symbol(atom) switch { "H" => 1, "O" => 2, "C" => 4, _ => 0 };
                Require(neighbors[atom].Count == valence, $"{context}: wrong valence for {Symbol(atom)} at index {atom}.");
            }

            // Repeatedly remove terminal atoms and substituents to isolate the ring.
            var ring = new HashSet<int>(indices);
            while (ring.RemoveWhere(atom => neighbors[atom].Count(ring.Contains) < 2) > 0)
            {
            }
            Require(ring.Count == 6 && ring.Count(atom => Symbol(atom) == "C") == 5 &&
                ring.Count(atom => Symbol(atom) == "O") == 1 && ring.All(atom => neighbors[atom].Count(ring.Contains) == 2),
                $"{context}: expected a six-membered ring with five carbons and one oxygen.");

            var hydroxyls = indices.Where(atom => !ring.Contains(atom) && Symbol(atom) == "O").ToArray();
            Require(hydroxyls.Length == 5 && hydroxyls.All(oxygen => HasNeighbors(oxygen, "C", "H")),
                $"{context}: expected five hydroxyl oxygens, each linked to a carbon and a hydrogen.");
            int sideCarbon = indices.Single(atom => !ring.Contains(atom) && Symbol(atom) == "C");
            Require(HasNeighbors(sideCarbon, "C", "H", "H", "O"),
                $"{context}: the carbon outside the ring must be a hydroxymethyl group attached to one ring carbon.");
            Require(ring.Where(atom => Symbol(atom) == "C")
                    .All(atom => neighbors[atom].Count(neighbor => Symbol(neighbor) == "H") == 1),
                $"{context}: each ring carbon must carry one hydrogen and one heavy substituent.");

            bool HasNeighbors(int atom, params string[] expected) =>
                neighbors[atom].Select(Symbol).OrderBy(symbol => symbol, StringComparer.Ordinal).SequenceEqual(expected);
        }

        private static void Require(bool condition, string message)
        {
            if (!condition)
                throw new InvalidOperationException(message);
        }
    }
}
#endif
