using System.Collections.Generic;
using MolecularLab.Chemistry;
using MolecularLab.Managers;
using UnityEngine;

namespace MolecularLab.Interaction
{
    [RequireComponent(typeof(Atom))]
    public class AtomGrabSensor : MonoBehaviour
    {
        [SerializeField] private bool debugLog = false;

        private Atom _atom;
        private AtomGrabSensor _grabOwner;
        private Vector3 _startPosition;
        private Quaternion _startRotation;
        private readonly List<HeldAtom> _heldAtoms = new List<HeldAtom>();
        private readonly List<(Collider Held, Collider Other)> _ignoredCollisions =
            new List<(Collider Held, Collider Other)>();

        public bool IsHeld => _grabOwner != null;
        public bool IsDraggingWholeMolecule => IsHeld && _grabOwner._heldAtoms.Count > 1;

        private struct HeldAtom
        {
            public Atom Atom;
            public AtomGrabSensor Sensor;
            public Rigidbody Body;
            public Vector3 Position;
            public Quaternion Rotation;
            public bool WasKinematic;
            public RigidbodyInterpolation Interpolation;
        }

        private void Awake()
        {
            _atom = GetComponent<Atom>();
        }

        private void OnDisable()
        {
            if (_grabOwner != null)
                _grabOwner.CancelGrab();
        }

        public bool TryGrab()
        {
            if (!isActiveAndEnabled || IsHeld || _heldAtoms.Count != 0)
                return false;

            var atoms = Molecule.BuildFrom(_atom).Atoms;
            foreach (var atom in atoms)
            {
                if (atom.TryGetComponent<AtomGrabSensor>(out var sensor) &&
                    (!sensor.isActiveAndEnabled || sensor.IsHeld))
                    return false;
            }

            _startPosition = transform.position;
            _startRotation = transform.rotation;
            foreach (var atom in atoms)
            {
                var body = atom.GetComponent<Rigidbody>();
                atom.TryGetComponent<AtomGrabSensor>(out var sensor);
                _heldAtoms.Add(new HeldAtom
                {
                    Atom = atom,
                    Sensor = sensor,
                    Body = body,
                    Position = atom.transform.position,
                    Rotation = atom.transform.rotation,
                    WasKinematic = body.isKinematic,
                    Interpolation = body.interpolation,
                });

                if (sensor != null)
                    sensor._grabOwner = this;
                if (!body.isKinematic)
                    atom.Freeze();
                body.isKinematic = true;
                body.interpolation = RigidbodyInterpolation.None;
            }

            IgnoreOtherAtomCollisions(atoms);
            if (debugLog)
                Debug.Log($"[AtomGrabSensor] Grabbed {name} ({_heldAtoms.Count} atoms)", this);
            return true;
        }

        public void MoveHeld(Vector3 position, Quaternion rotation)
        {
            if (_grabOwner != this)
                return;

            Quaternion delta = rotation * Quaternion.Inverse(_startRotation);
            foreach (var held in _heldAtoms)
            {
                SetPose(held, position + delta * (held.Position - _startPosition), delta * held.Rotation);
            }
        }

        public void Release()
        {
            if (_grabOwner != this)
                return;

            // End the grab before staging, since chambers disable the sensors on accepted atoms.
            EndGrab();

            if (TryPlaceInChamber() && debugLog)
                Debug.Log($"[AtomGrabSensor] Placed {name} in a chamber", this);

            _heldAtoms.Clear();
        }

        public void CancelGrab()
        {
            if (_grabOwner != this)
                return;

            RestoreStartPose();
            EndGrab();
            _heldAtoms.Clear();
        }

        private bool TryPlaceInChamber()
        {
            var chamber = FindFirstObjectByType<ReactionChamber>();
            if (chamber != null && (_heldAtoms.Count > 1 || HasCompoundTag()))
            {
                var result = chamber.TryAcceptReleasedMolecule(_atom);
                if (result == ReactionChamber.ChamberAcceptResult.Rejected)
                {
                    RestoreStartPose();
                    return false;
                }
                if (result == ReactionChamber.ChamberAcceptResult.Accepted)
                    return true;
            }

            var smallChamber = FindFirstObjectByType<SmallMoleculeChamber>();
            if (smallChamber != null && _heldAtoms.Count == 1)
            {
                var result = smallChamber.TryAcceptReleasedAtom(_atom);
                if (result == SmallMoleculeChamber.SmallChamberAcceptResult.Rejected)
                {
                    RestoreStartPose();
                    return false;
                }
                if (result == SmallMoleculeChamber.SmallChamberAcceptResult.Accepted)
                    return true;
            }

            if (chamber != null && chamber.GetComponent<Collider>().bounds.Contains(transform.position))
                AudioManager.Instance?.PlayPlaceDown(transform.position);

            return false;
        }

        private bool HasCompoundTag()
        {
            return _atom.TryGetComponent<MoleculeTag>(out var tag) && tag.Compound != null;
        }

        private void RestoreStartPose()
        {
            foreach (var held in _heldAtoms)
                SetPose(held, held.Position, held.Rotation);
        }

        private static void SetPose(HeldAtom held, Vector3 position, Quaternion rotation)
        {
            if (held.Body == null)
                return;

            held.Body.position = position;
            held.Body.rotation = rotation;
            held.Body.transform.SetPositionAndRotation(position, rotation);
        }

        private void EndGrab()
        {
            foreach (var held in _heldAtoms)
            {
                if (held.Sensor != null)
                    held.Sensor._grabOwner = null;
                if (held.Body != null)
                {
                    held.Body.isKinematic = held.WasKinematic;
                    held.Body.interpolation = held.Interpolation;
                    if (!held.WasKinematic)
                        held.Atom.Freeze();
                }
            }

            foreach (var pair in _ignoredCollisions)
            {
                if (pair.Held != null && pair.Other != null)
                    Physics.IgnoreCollision(pair.Held, pair.Other, false);
            }

            _ignoredCollisions.Clear();
        }

        private void IgnoreOtherAtomCollisions(List<Atom> heldAtoms)
        {
            var heldColliders = new List<Collider>();
            foreach (var atom in heldAtoms)
                heldColliders.AddRange(atom.GetComponentsInChildren<Collider>());

            foreach (var other in Atom.AllAtoms)
            {
                if (other == null || heldAtoms.Contains(other))
                    continue;

                foreach (var otherCollider in other.GetComponentsInChildren<Collider>())
                {
                    if (!otherCollider.enabled)
                        continue;

                    foreach (var heldCollider in heldColliders)
                    {
                        if (!heldCollider.enabled || Physics.GetIgnoreCollision(heldCollider, otherCollider))
                            continue;

                        Physics.IgnoreCollision(heldCollider, otherCollider);
                        _ignoredCollisions.Add((heldCollider, otherCollider));
                    }
                }
            }
        }
    }
}
