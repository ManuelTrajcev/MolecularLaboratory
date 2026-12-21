using System.Collections.Generic;
using MolecularLab.Chemistry;
using MolecularLab.Managers;
using UnityEngine;

namespace MolecularLab.Interaction
{
    public sealed class BenchChemistry : MonoBehaviour
    {
        private readonly List<ElementSO> _placed = new();
        private readonly Dictionary<ElementSO, ElementSpawnButton> _spawners = new();
        private SmallMoleculeChamber _small;
        private ReactionChamber _reaction;
        private MoleculeTag _readyMolecule;
        private bool _preparing;

        public LevelManager Levels { get; private set; }
        public CompoundSO Target => _small != null ? _small.TargetCompound : null;
        public CompoundSO PreparedCompound { get; private set; }
        internal bool DoubleBatch { get; private set; }
        internal bool DiscardExtra { get; private set; }
        public bool Preview => Ready && _readyMolecule == null;
        public IReadOnlyList<ElementSO> Placed => _placed;
        public bool Ready => _placed.Count > 0;
        public bool Reacting => _reaction != null && _reaction.IsReacting;
        public bool Busy => _preparing || (_small != null && _small.IsBuilding) || Reacting;
        public bool Completed => Levels != null && Levels.LevelCompleted;

        private void Awake()
        {
            Levels = LevelManager.Instance ?? FindFirstObjectByType<LevelManager>();
            _small = FindFirstObjectByType<SmallMoleculeChamber>();
            _reaction = FindFirstObjectByType<ReactionChamber>();
        }

        private void OnEnable()
        {
            if (Levels != null)
                Levels.LevelChanged += ClearPlacement;
        }

        private void OnDisable()
        {
            if (Levels != null)
                Levels.LevelChanged -= ClearPlacement;
            ClearPlacement();
        }

        // A sample outside the recipe is movable, but never enters the reaction simulation.
        internal void PreviewForm(ElementSO element, int displayCount)
        {
            if (!IsActive() || Busy || Ready || !element) return;
            for (int i = 0; i < displayCount; i++) _placed.Add(element);
        }

        internal void DiscardPreview()
        {
            if (Preview) ClearPlacement();
        }

        public int Remaining(CompoundSO compound)
        {
            return Levels != null ? Levels.RemainingStage1Count(compound) : 0;
        }

        public bool TryPrepare(CompoundSO compound, int batchSize = 1)
        {
            if (!IsActive() || Ready || Busy || Remaining(compound) == 0)
                return false;

            var ingredient = Levels.FindStage1Compound(compound);
            if (ingredient == null || ingredient.Inputs.Count == 0)
                return false;

            CacheSpawners();
            foreach (var input in ingredient.Inputs)
            {
                if (input.element == null || input.count <= 0 || !_spawners.ContainsKey(input.element))
                    return false;
            }

            var atoms = new List<Atom>();
            var audio = AudioManager.Instance;
            bool previousBondFeedbackSuppression = audio != null && audio.SuppressBondFeedback;
            bool prepared = false;
            _preparing = true;
            if (audio != null)
                audio.SuppressBondFeedback = true;

            try
            {
                foreach (var input in ingredient.Inputs)
                {
                    var spawner = _spawners[input.element];
                    for (int i = 0; i < input.count; i++)
                    {
                        var atom = spawner.SpawnAt(_small.GuidanceTarget, playFeedback: false);
                        if (atom == null)
                            return false;

                        atom.Freeze();
                        if (atom.TryGetComponent<Rigidbody>(out var body))
                            body.isKinematic = true;
                        atoms.Add(atom);
                    }
                }

                var tag = _small.BuildPreparedMolecule(ingredient, atoms);
                if (tag == null)
                    return false;

                _readyMolecule = tag;
                PreparedCompound = ingredient;
                // Only the active copy enters the chemistry simulation. Keep a second
                // one in reserve only when the level can use both.
                DoubleBatch = batchSize == 2;
                DiscardExtra = DoubleBatch && Remaining(ingredient) == 1;
                _placed.Clear();
                foreach (var atom in atoms)
                    _placed.Add(atom.Element);

                prepared = true;
                if (audio != null)
                    audio.PlayDisplayUpdate(tag.Owner.transform.position);
                return true;
            }
            finally
            {
                _preparing = false;
                if (audio != null)
                    audio.SuppressBondFeedback = previousBondFeedbackSuppression;

                if (!prepared)
                {
                    foreach (var atom in atoms)
                    {
                        while (atom.Bonds.Count > 0)
                            atom.Bonds[0].BreakImmediately();

                        atom.gameObject.SetActive(false);
                        Destroy(atom.gameObject);
                    }
                }
            }
        }

        public bool TryStage()
        {
            if (!IsActive() || !_readyMolecule || !_readyMolecule.Owner || Busy)
                return false;

            if (_reaction.TryStageMolecule(_readyMolecule.Owner, requireProximity: false) != ReactionChamber.ChamberAcceptResult.Accepted)
                return false;

            var next = DoubleBatch && !DiscardExtra ? PreparedCompound : null;
            ClearPlacement();
            if (next && Remaining(next) > 0 && !TryPrepare(next))
                Debug.LogError($"Could not prepare the second {next.Formula} in this batch.", this);
            return true;
        }

        public void Restart()
        {
            if (Levels != null)
                Levels.ResetCurrentLevel();
            ClearPlacement();
        }

        public void Next()
        {
            if (Completed)
                Levels.AdvanceToNextLevel();
        }

        private bool IsActive()
        {
            return isActiveAndEnabled && Levels != null && Levels.BenchActive && !Levels.FormulaPending && !Completed
                && _small != null && _reaction != null;
        }

        private void CacheSpawners()
        {
            if (_spawners.Count > 0)
                return;

            foreach (var button in FindObjectsByType<ElementSpawnButton>(FindObjectsSortMode.None))
            {
                if (button.Element != null)
                    _spawners.TryAdd(button.Element, button);
            }
        }

        private void ClearPlacement()
        {
            _readyMolecule = null;
            PreparedCompound = null;
            DoubleBatch = false;
            DiscardExtra = false;
            _placed.Clear();
        }
    }
}
