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

        public LevelManager Levels { get; private set; }
        public CompoundSO Target => _small != null ? _small.TargetCompound : null;
        public ElementSO Needed => !Ready && !Busy && _small != null ? _small.GetNextNeededElement() : null;
        public IReadOnlyList<ElementSO> Placed => _placed;
        public bool Ready => _readyMolecule != null && _readyMolecule.Owner != null;
        public bool Busy => (_small != null && _small.IsBuilding) || (_reaction != null && _reaction.IsReacting);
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
            if (_small != null)
                _small.MoleculeBuilt += OnMoleculeBuilt;
        }

        private void OnDisable()
        {
            if (Levels != null)
                Levels.LevelChanged -= ClearPlacement;
            if (_small != null)
                _small.MoleculeBuilt -= OnMoleculeBuilt;
            ClearPlacement();
        }

        public bool TryPlace(ElementSO element)
        {
            if (!IsActive() || Ready || Busy || !_small.IsElementNeeded(element))
                return false;

            if (_spawners.Count == 0)
            {
                foreach (var button in FindObjectsByType<ElementSpawnButton>(FindObjectsSortMode.None))
                {
                    if (button.Element != null)
                        _spawners.TryAdd(button.Element, button);
                }
            }

            if (!_spawners.TryGetValue(element, out var spawner))
                return false;

            var atom = spawner.SpawnAt(_small.GuidanceTarget);
            if (atom == null)
                return false;

            if (_small.TryAcceptReleasedAtom(atom) == SmallMoleculeChamber.SmallChamberAcceptResult.Accepted)
            {
                if (atom.TryGetComponent<Rigidbody>(out var body))
                    body.isKinematic = true;
                _placed.Add(element);
                return true;
            }

            Destroy(atom.gameObject);
            return false;
        }

        public bool TryStage()
        {
            if (!IsActive() || !Ready || Busy)
                return false;

            if (_reaction.TryStageMolecule(_readyMolecule.Owner, requireProximity: false) != ReactionChamber.ChamberAcceptResult.Accepted)
                return false;

            ClearPlacement();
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
            return isActiveAndEnabled && Levels != null && Levels.BenchActive && !Completed
                && _small != null && _reaction != null;
        }

        private void OnMoleculeBuilt(CompoundSO compound, MoleculeTag tag)
        {
            if (IsActive() && compound == Target)
                _readyMolecule = tag;
        }

        private void ClearPlacement()
        {
            _readyMolecule = null;
            _placed.Clear();
        }
    }
}
