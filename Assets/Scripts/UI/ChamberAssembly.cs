using System;
using System.Collections.Generic;
using MolecularLab.Chemistry;
using MolecularLab.Interaction;

namespace MolecularLab.UI
{
    internal sealed class ChamberAssembly
    {
        private readonly BenchChemistry _bench;
        private readonly Dictionary<ElementSO, List<ElementSample>> _forms = new();
        private readonly Dictionary<CompoundSO, (List<ElementSample> parts, int amount)> _recipes = new();
        private readonly List<CompoundSO> _mixed = new();
        private readonly List<CompoundSO> _compatible = new();
        private readonly List<(ElementSample sample, int count)> _direct = new();
        private readonly List<ElementSample> _choices = new();
        private readonly List<ElementSample> _parts = new();

        internal ChamberAssembly(BenchChemistry bench, IReadOnlyList<ElementSO> elements, CompoundSO[] forms)
        {
            _bench = bench;
            Choices = _choices.AsReadOnly();
            Parts = _parts.AsReadOnly();
            foreach (var element in elements)
            {
                if (!element) continue;
                _forms.Add(element, ElementSample.For(element, forms));
            }
        }

        internal IReadOnlyList<ElementSample> Forms(ElementSO element) => _forms[element];

        internal IReadOnlyList<ElementSample> Choices { get; }
        internal IReadOnlyList<ElementSample> Parts { get; }
        internal CompoundSO Target { get; private set; }
        internal CompoundSO FirstTarget => Target ?? (_mixed.Count > 0 ? _mixed[0] : null);
        internal bool Ambiguous => Target && _compatible.Count > 1;
        internal bool Complete => Target && _parts.Count == _recipes[Target].parts.Count;

        internal IReadOnlyList<ElementSample> Recipe(CompoundSO target) =>
            target && _recipes.TryGetValue(target, out var recipe) ? recipe.parts : Array.Empty<ElementSample>();

        internal int Yield(CompoundSO target) =>
            target && _recipes.TryGetValue(target, out var recipe) ? recipe.amount : 1;

        internal void Reset()
        {
            Target = null;
            _parts.Clear();
            _recipes.Clear();
            _mixed.Clear();
            _compatible.Clear();
            _direct.Clear();
            _choices.Clear();

            var level = _bench.Levels?.CurrentLevel;
            if (!level) return;

            foreach (var entry in level.Stage1)
            {
                var compound = entry.compound;
                int remaining = _bench.Remaining(compound);
                if (remaining <= 0) continue;

                if (compound.Inputs.Count == 1)
                {
                    var input = compound.Inputs[0];
                    if (input.element && input.count > 0)
                        _direct.Add((new ElementSample(compound), remaining));
                }
                else if (TryBuildRecipe(compound, out var recipe, out int amount) &&
                         _recipes.TryAdd(compound, (recipe, amount)))
                    _mixed.Add(compound);
            }

            RefreshMatches();
        }

        internal bool IsPart(ElementSample sample)
        {
            if (DirectNeeded(sample) > 0) return false;
            foreach (var compound in _compatible)
                if (_recipes[compound].parts.Exists(part => Matches(part, sample))) return true;
            return false;
        }

        internal int Needed(ElementSample sample)
        {
            int direct = DirectNeeded(sample);
            if (direct > 0 || Complete) return direct;

            int needed = 0;
            foreach (var compound in _compatible)
                needed = Math.Max(needed, RemainingParts(compound, sample));
            return needed;
        }

        internal bool TryAdd(ElementSample sample)
        {
            if (DirectNeeded(sample) > 0 || Needed(sample) <= 0) return false;

            _parts.Add(sample);
            RefreshMatches();
            return true;
        }

        internal void Undo()
        {
            if (_parts.Count == 0) return;

            _parts.RemoveAt(_parts.Count - 1);
            RefreshMatches();
        }

        private int DirectNeeded(ElementSample sample)
        {
            // Starting a mixed recipe reserves shared feeds for that recipe.
            if (_parts.Count == 0)
                foreach (var (part, count) in _direct)
                    if (Matches(part, sample)) return count;
            return 0;
        }

        private bool TryBuildRecipe(CompoundSO compound, out List<ElementSample> recipe, out int amount)
        {
            recipe = new List<ElementSample>();
            amount = 1;
            foreach (var input in compound.Inputs)
            {
                if (!input.element || input.count <= 0) return false;
                // Double the batch when a molecular feed would otherwise need half a pair.
                if (FeedSize(input.element) == 2 && input.count % 2 != 0)
                    amount = 2;
            }

            foreach (var input in compound.Inputs)
            {
                int units = FeedSize(input.element);
                if (!_forms.TryGetValue(input.element, out var options)) return false;
                var sample = options.Find(form => form.Shape == SampleShape.Default && form.Count == units);
                if (sample == null) return false;

                for (int i = 0; i < input.count * amount; i += units)
                    recipe.Add(sample);
            }
            recipe.Sort((left, right) => FeedOrder(left).CompareTo(FeedOrder(right)));
            return recipe.Count > 0;
        }

        private static int FeedSize(ElementSO element) => element.AtomicNumber is 1 or 8 ? 2 : 1;

        private static int FeedOrder(ElementSample sample) => sample.Element.AtomicNumber switch
        {
            6 => 0,
            1 => 1,
            _ => 2
        };

        private void RefreshMatches()
        {
            _compatible.Clear();
            foreach (var compound in _mixed)
                if (_parts.TrueForAll(part => RemainingParts(compound, part) >= 0))
                    _compatible.Add(compound);

            Target = _parts.Count > 0 && _compatible.Count > 0 ? _compatible[0] : null;
            _choices.Clear();
            foreach (var compound in _compatible)
                foreach (var part in Recipe(compound))
                    AddChoice(part);
            if (Target) return;
            foreach (var (sample, _) in _direct)
                AddChoice(sample);
        }

        private void AddChoice(ElementSample sample)
        {
            if (!_choices.Exists(part => Matches(part, sample)))
                _choices.Add(sample);
        }

        private int RemainingParts(CompoundSO target, ElementSample sample)
        {
            int remaining = 0;
            foreach (var part in _recipes[target].parts)
                if (Matches(part, sample)) remaining++;
            foreach (var part in _parts)
                if (Matches(part, sample)) remaining--;
            return remaining;
        }

        private static bool Matches(ElementSample part, ElementSample sample) =>
            sample != null && sample.Shape == SampleShape.Default &&
            ReferenceEquals(sample.Element, part.Element) && sample.Count == part.Count;
    }
}
