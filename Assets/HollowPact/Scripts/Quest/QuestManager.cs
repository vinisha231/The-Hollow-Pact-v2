using System;
using System.Collections.Generic;
using UnityEngine;
using HollowPact.Companion;

namespace HollowPact.Quest
{
    /// <summary>
    /// Central quest registry – tracks active/completed quests and
    /// routes objective completion events.
    /// </summary>
    public class QuestManager : MonoBehaviour
    {
        public static QuestManager Instance { get; private set; }

        [Header("All quests in campaign")]
        [SerializeField] List<Quest> allQuests = new();

        // Runtime state
        readonly List<Quest> activeQuests    = new();
        readonly List<Quest> completedQuests = new();

        // ── Events ───────────────────────────────────────────────────────────
        public static event Action<Quest> OnQuestActivated;
        public static event Action<Quest> OnQuestCompleted;
        public static event Action<Quest> OnQuestFailed;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        // ── Public API ────────────────────────────────────────────────────────
        public void StartQuest(string questId)
        {
            var q = allQuests.Find(x => x.questId == questId);
            if (q == null) { Debug.LogWarning($"Quest '{questId}' not found."); return; }
            if (q.IsActive || q.IsComplete) return;

            q.OnQuestCompleted += HandleQuestCompleted;
            q.OnQuestFailed    += HandleQuestFailed;
            q.Activate();

            activeQuests.Add(q);
            OnQuestActivated?.Invoke(q);
            UI.HUDManager.Instance?.ShowSubtitle($"New quest: {q.questTitle}", 4f);
            Debug.Log($"[QuestManager] Started: {q.questTitle}");
        }

        public void ProgressObjective(string questId, string objectiveId, int increment = 1)
        {
            var q = activeQuests.Find(x => x.questId == questId);
            q?.UpdateObjective(objectiveId, increment);
        }

        public bool IsQuestComplete(string questId) =>
            completedQuests.Exists(q => q.questId == questId);

        public bool IsQuestActive(string questId) =>
            activeQuests.Exists(q => q.questId == questId);

        // ── Internal ─────────────────────────────────────────────────────────
        void HandleQuestCompleted(Quest q)
        {
            activeQuests.Remove(q);
            completedQuests.Add(q);
            OnQuestCompleted?.Invoke(q);

            // Give trust reward to the active companion
            TrustSystem.RecordEventStatic("quest_completed", q.trustReward);
            UI.HUDManager.Instance?.ShowSubtitle($"Quest complete: {q.questTitle}", 4f);
            Debug.Log($"[QuestManager] Completed: {q.questTitle}");
        }

        void HandleQuestFailed(Quest q)
        {
            activeQuests.Remove(q);
            OnQuestFailed?.Invoke(q);
            Debug.Log($"[QuestManager] Failed: {q.questTitle}");
        }
    }
}
