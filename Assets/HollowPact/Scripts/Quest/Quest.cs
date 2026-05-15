using System;
using System.Collections.Generic;
using UnityEngine;

namespace HollowPact.Quest
{
    public enum QuestState { Inactive, Active, Completed, Failed }

    [Serializable]
    public class QuestObjective
    {
        public string id;
        public string description;
        public int    requiredCount = 1;
        public int    currentCount;
        public bool   IsComplete => currentCount >= requiredCount;

        public void Increment(int amount = 1)
        {
            currentCount = Mathf.Min(currentCount + amount, requiredCount);
        }
    }

    /// <summary>
    /// ScriptableObject-based quest definition.
    /// Instances live in Assets/HollowPact/Data/Quests/.
    /// </summary>
    [CreateAssetMenu(menuName = "HollowPact/Quest", fileName = "NewQuest")]
    public class Quest : ScriptableObject
    {
        [Header("Identity")]
        public string questId;
        public string questTitle;
        [TextArea(3, 8)]
        public string description;

        [Header("Structure")]
        public List<QuestObjective> objectives = new();
        public string completionDialogueKey;    // key into dialogue bank
        public string failureDialogueKey;

        [Header("Rewards")]
        public int    trustReward   = 10;       // added to companion trust on complete
        public string[] unlockZoneIds;          // zones unlocked on completion

        [Header("State")]
        [SerializeField] QuestState state = QuestState.Inactive;
        public QuestState State => state;
        public bool IsActive    => state == QuestState.Active;
        public bool IsComplete  => state == QuestState.Completed;

        // ── Events ───────────────────────────────────────────────────────────
        public event Action<Quest>            OnQuestStarted;
        public event Action<Quest>            OnQuestCompleted;
        public event Action<Quest>            OnQuestFailed;
        public event Action<QuestObjective>   OnObjectiveUpdated;

        // ── API ──────────────────────────────────────────────────────────────
        public void Activate()
        {
            if (state != QuestState.Inactive) return;
            state = QuestState.Active;
            OnQuestStarted?.Invoke(this);
        }

        public void UpdateObjective(string objectiveId, int increment = 1)
        {
            if (state != QuestState.Active) return;
            var obj = objectives.Find(o => o.id == objectiveId);
            if (obj == null) return;
            obj.Increment(increment);
            OnObjectiveUpdated?.Invoke(obj);
            CheckCompletion();
        }

        public void Fail()
        {
            if (state != QuestState.Active) return;
            state = QuestState.Failed;
            OnQuestFailed?.Invoke(this);
        }

        void CheckCompletion()
        {
            if (objectives.TrueForAll(o => o.IsComplete))
            {
                state = QuestState.Completed;
                OnQuestCompleted?.Invoke(this);
            }
        }

        public void Reset()
        {
            state = QuestState.Inactive;
            foreach (var obj in objectives) obj.currentCount = 0;
        }
    }
}
