using System;
using System.IO;
using UnityEngine;
using HollowPact.Core;
using HollowPact.Companion;

namespace HollowPact.Save
{
    [Serializable]
    public class SaveData
    {
        public string saveVersion     = "1.0";
        public string campaignId;
        public string playerName;
        public int    act             = 1;
        public int    sessionNumber   = 0;
        public string currentZone     = "saltmere_hub";
        public float  playtimeHours   = 0f;
        public string activeCompanionId;
        public int    companionTrust   = 50;
        public string trustBand        = "Neutral";
        public string[] completedQuests = Array.Empty<string>();
        public string[] triggeredBetrayal = Array.Empty<string>();
        public long   saveTimestamp;
    }

    /// <summary>
    /// JSON-based local save system. One save slot per campaign.
    /// </summary>
    public static class SaveSystem
    {
        static readonly string SaveDir =
            Path.Combine(Application.persistentDataPath, "Saves");

        static string SlotPath(string campaignId) =>
            Path.Combine(SaveDir, $"{campaignId}.json");

        public static bool HasSave()
        {
            Directory.CreateDirectory(SaveDir);
            return Directory.GetFiles(SaveDir, "*.json").Length > 0;
        }

        public static void Save(SaveData data)
        {
            Directory.CreateDirectory(SaveDir);
            data.saveTimestamp = DateTimeOffset.UtcNow.ToUnixTimeSeconds();
            string json = JsonUtility.ToJson(data, prettyPrint: true);
            File.WriteAllText(SlotPath(data.campaignId), json);
            Debug.Log($"[SaveSystem] Saved campaign {data.campaignId}");
        }

        public static SaveData Load(string campaignId)
        {
            string path = SlotPath(campaignId);
            if (!File.Exists(path))
            {
                Debug.LogWarning($"[SaveSystem] No save found for {campaignId}");
                return null;
            }
            string json = File.ReadAllText(path);
            return JsonUtility.FromJson<SaveData>(json);
        }

        public static SaveData LoadLatest()
        {
            Directory.CreateDirectory(SaveDir);
            var files = Directory.GetFiles(SaveDir, "*.json");
            if (files.Length == 0) return null;

            // Pick the most recently modified file
            string latest = files[0];
            DateTime latestTime = File.GetLastWriteTimeUtc(latest);
            foreach (var f in files)
            {
                var t = File.GetLastWriteTimeUtc(f);
                if (t > latestTime) { latestTime = t; latest = f; }
            }
            return JsonUtility.FromJson<SaveData>(File.ReadAllText(latest));
        }

        public static void Delete(string campaignId)
        {
            string path = SlotPath(campaignId);
            if (File.Exists(path)) File.Delete(path);
            Debug.Log($"[SaveSystem] Deleted save for {campaignId}");
        }

        // ── Convenience builder ───────────────────────────────────────────────
        public static SaveData BuildFromCurrentState()
        {
            var gm = GameManager.Instance;
            var ts = TrustSystem.ActiveInstance;
            var qm = Quest.QuestManager.Instance;

            var data = new SaveData
            {
                campaignId    = gm?.Campaign?.campaignId ?? Guid.NewGuid().ToString(),
                playerName    = gm?.Campaign?.playerName ?? "Wanderer",
                act           = gm?.Campaign?.act ?? 1,
                sessionNumber = gm?.Campaign?.sessionNumber ?? 0,
                currentZone   = World.ZoneManager.Instance?.CurrentZoneId ?? "saltmere_hub",
                playtimeHours = gm?.Campaign?.playtimeHours ?? 0f,
                activeCompanionId = ts?.CompanionId,
                companionTrust    = ts?.TrustValue ?? 50,
                trustBand         = ts?.Band.ToString() ?? "Neutral",
            };
            return data;
        }
    }
}
