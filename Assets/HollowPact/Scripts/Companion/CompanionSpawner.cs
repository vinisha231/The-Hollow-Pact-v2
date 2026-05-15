using System.IO;
using UnityEngine;

namespace HollowPact.Companion
{
    /// <summary>
    /// Spawns a companion prefab and initialises it from a JSON data file.
    /// Attach to an empty GameObject in the Hub scene.
    /// </summary>
    public class CompanionSpawner : MonoBehaviour
    {
        [Header("Setup")]
        [SerializeField] GameObject            companionPrefab;
        [SerializeField] CompanionPersonality  personality;
        [SerializeField] Transform             spawnPoint;
        [SerializeField] string               jsonDataPath;  // relative to StreamingAssets

        GameObject spawnedCompanion;

        void Start() => SpawnCompanion();

        public CompanionController SpawnCompanion()
        {
            if (companionPrefab == null)
            {
                Debug.LogError("[CompanionSpawner] No prefab assigned.");
                return null;
            }

            Vector3 pos = spawnPoint != null ? spawnPoint.position : transform.position;
            spawnedCompanion = Instantiate(companionPrefab, pos, Quaternion.identity);

            var controller = spawnedCompanion.GetComponent<CompanionController>();
            var trustSys   = spawnedCompanion.GetComponent<TrustSystem>();

            // Wire personality
            if (personality != null)
            {
                if (trustSys != null) trustSys.companionId = personality.companionId;
                controller?.SetPersonality(personality);
            }

            // Optional: load runtime overrides from JSON (StreamingAssets)
            if (!string.IsNullOrEmpty(jsonDataPath))
                ApplyJsonOverrides(trustSys);

            Debug.Log($"[CompanionSpawner] Spawned {personality?.displayName ?? "unknown"} at {pos}");
            return controller;
        }

        void ApplyJsonOverrides(TrustSystem ts)
        {
            string fullPath = Path.Combine(Application.streamingAssetsPath, jsonDataPath);
            if (!File.Exists(fullPath)) return;

            try
            {
                string json = File.ReadAllText(fullPath);
                var data    = JsonUtility.FromJson<CompanionJsonData>(json);
                if (ts != null) ts.startingTrust = data.startingTrust;
            }
            catch (System.Exception e)
            {
                Debug.LogWarning($"[CompanionSpawner] JSON parse failed: {e.Message}");
            }
        }

        [System.Serializable]
        struct CompanionJsonData
        {
            public int startingTrust;
            public int betrayalThreshold;
        }
    }
}
