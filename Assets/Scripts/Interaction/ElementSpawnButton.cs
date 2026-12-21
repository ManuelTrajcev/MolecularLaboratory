using MolecularLab.Chemistry;
using MolecularLab.Managers;
using UnityEngine;

namespace MolecularLab.Interaction
{
    public class ElementSpawnButton : MonoBehaviour
    {
        [SerializeField] private ElementSO element;
        [SerializeField] private GameObject atomPrefab;
        [SerializeField] private Transform spawnAnchor;
        [SerializeField, Min(0f)] private float spawnCooldown = 0.4f;

        [Tooltip("Оддалеченост пред копчето каде ќе се spawn-ира атомот (ако нема spawnAnchor)")]
        [SerializeField, Min(0f)] private float spawnForwardOffset = 0.15f;
        [SerializeField] private bool debugLog = false;

        private float _lastSpawnTime = -999f;

        public ElementSO Element => element;

        public void Configure(ElementSO el, GameObject prefab, Transform anchor)
        {
            element   = el;
            atomPrefab = prefab;
            spawnAnchor = anchor;
        }

        public void Spawn()
        {
            if (!isActiveAndEnabled || Time.time - _lastSpawnTime < spawnCooldown)
                return;

            if (element == null || atomPrefab == null)
            {
                if (debugLog) Debug.LogWarning($"[PT] ElementSpawnButton: недостасуваат refs (element={element}, prefab={atomPrefab})", this);
                return;
            }

            _lastSpawnTime = Time.time;
            Transform activeSpawnAnchor = GetActiveSpawnAnchor();
            Vector3 pos = activeSpawnAnchor != null
                ? activeSpawnAnchor.position
                : transform.position + transform.forward * spawnForwardOffset + Vector3.up * 0.02f;

            SpawnAt(pos);
        }

        internal Atom SpawnAt(Vector3 pos, bool playFeedback = true)
        {
            if (!isActiveAndEnabled || element == null || atomPrefab == null)
                return null;

            // Play element chosen teleport sound immediately before heavy instantiation cost to eliminate latency
            if (playFeedback && AudioManager.Instance != null)
            {
                AudioManager.Instance.PlayElementChosen(pos);
                AudioManager.Instance.PlayPlaceDown(pos);
            }

            var go   = Instantiate(atomPrefab, pos, Quaternion.identity);
            go.name  = $"Atom_{element.Symbol}";

            var atom = go.GetComponent<Atom>();
            if (atom == null)
            {
                Destroy(go);
                return null;
            }

            atom.SetElement(element);
            LevelManager.Instance?.OnAtomSpawned(atom);

            // НЕ додаваме никаков импулс — атомот останува точно каде spawn-ираме
            // Rigidbody е веќе конфигуриран во Atom.Awake (useGravity=false, висок drag)

            if (debugLog) Debug.Log($"[PT] Spawn-иран {element.Symbol} на {pos}", this);
            return atom;
        }

        private Transform GetActiveSpawnAnchor()
        {
            var smallChamber = FindFirstObjectByType<SmallMoleculeChamber>();
            if (smallChamber != null && smallChamber.HasActiveTarget && smallChamber.AtomSpawnAnchor != null)
                return smallChamber.AtomSpawnAnchor;

            return spawnAnchor;
        }
    }
}
