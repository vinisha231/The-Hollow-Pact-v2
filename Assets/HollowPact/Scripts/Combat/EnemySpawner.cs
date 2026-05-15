using System.Collections;
using UnityEngine;

namespace HollowPact.Combat
{
    /// <summary>
    /// Wave-based enemy spawner. Notify CombatManager when all waves are done.
    /// </summary>
    public class EnemySpawner : MonoBehaviour
    {
        [System.Serializable]
        public class EnemyWave
        {
            public GameObject[] enemyPrefabs;
            public Transform[]  spawnPoints;
            public float        delayBeforeWave = 1f;
            public float        spawnInterval   = 0.4f;
        }

        [SerializeField] EnemyWave[] waves;
        [SerializeField] CombatManager combatManager;

        int aliveEnemies = 0;

        public void BeginSpawning() => StartCoroutine(SpawnAllWaves());

        IEnumerator SpawnAllWaves()
        {
            for (int w = 0; w < waves.Length; w++)
            {
                Debug.Log($"[EnemySpawner] Wave {w + 1}/{waves.Length}");
                yield return new WaitForSeconds(waves[w].delayBeforeWave);
                yield return StartCoroutine(SpawnWave(waves[w]));

                // Wait until all enemies from this wave are dead before next
                yield return new WaitUntil(() => aliveEnemies <= 0);
            }
            // All waves cleared
            combatManager?.OnAllWavesCleared();
        }

        IEnumerator SpawnWave(EnemyWave wave)
        {
            for (int i = 0; i < wave.enemyPrefabs.Length; i++)
            {
                Transform sp = wave.spawnPoints[i % wave.spawnPoints.Length];
                var go       = Instantiate(wave.enemyPrefabs[i], sp.position, sp.rotation);
                var enemy    = go.GetComponent<EnemyBase>();
                if (enemy != null)
                {
                    aliveEnemies++;
                    enemy.OnEnemyDied += () => aliveEnemies--;
                }
                yield return new WaitForSeconds(wave.spawnInterval);
            }
        }
    }
}
