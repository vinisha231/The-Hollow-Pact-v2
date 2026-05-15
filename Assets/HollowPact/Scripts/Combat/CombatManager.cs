using UnityEngine;
using System.Collections.Generic;
using HollowPact.Core;
using HollowPact.Companion;

namespace HollowPact.Combat
{
    /// <summary>
    /// Manages a single combat encounter — enemy spawning,
    /// companion entry, betrayal beat evaluation, end conditions.
    /// </summary>
    public class CombatManager : MonoBehaviour
    {
        [Header("References")]
        public BetrayalSystem betrayalSystem;
        public CompanionController companion;

        [Header("Encounter Settings")]
        public string narrativeBeatId = "act1_treasure_room";
        public GameObject[] enemyPrefabs;
        public Transform[] spawnPoints;

        [Header("Runtime")]
        [SerializeField] private List<GameObject> _activeEnemies = new();
        [SerializeField] private bool _combatActive;

        public event System.Action OnCombatStart;
        public event System.Action OnCombatEnd;

        void Start()
        {
            betrayalSystem ??= FindFirstObjectByType<BetrayalSystem>();
            companion      ??= FindFirstObjectByType<CompanionController>();
        }

        public void StartEncounter()
        {
            if (_combatActive) return;
            _combatActive = true;

            SpawnEnemies();

            var trust = companion?.GetComponent<TrustSystem>();
            if (trust != null && betrayalSystem != null)
                betrayalSystem.Evaluate(narrativeBeatId, trust);

            companion?.EnterCombat(_activeEnemies.Count > 0
                ? _activeEnemies[0].transform : null);

            GameManager.Instance?.SetPhase(GamePhase.Combat);
            OnCombatStart?.Invoke();
        }

        void SpawnEnemies()
        {
            _activeEnemies.Clear();
            if (enemyPrefabs == null || spawnPoints == null) return;

            for (int i = 0; i < Mathf.Min(enemyPrefabs.Length, spawnPoints.Length); i++)
            {
                var e = Instantiate(enemyPrefabs[i], spawnPoints[i].position, spawnPoints[i].rotation);
                _activeEnemies.Add(e);
                var eh = e.GetComponent<EnemyBase>();
                if (eh != null) eh.OnDied += () => CheckEndCondition(e);
            }
        }

        void CheckEndCondition(GameObject killed)
        {
            _activeEnemies.Remove(killed);
            if (_activeEnemies.Count > 0) return;
            FinishEncounter();
        }

        /// <summary>Called by EnemySpawner when all waves are complete.</summary>
        public void OnAllWavesCleared() => FinishEncounter();

        void FinishEncounter()
        {
            if (!_combatActive) return;
            _combatActive = false;
            companion?.ExitCombat();
            GameManager.Instance?.SetPhase(GamePhase.Hub);
            OnCombatEnd?.Invoke();
            Audio.MusicManager.Instance?.PlayVictoryStinger();
            Debug.Log("[CombatManager] Encounter cleared!");
        }
    }
}
