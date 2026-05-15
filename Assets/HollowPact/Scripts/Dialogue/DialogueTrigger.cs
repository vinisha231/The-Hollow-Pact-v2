using UnityEngine;

namespace HollowPact.Dialogue
{
    /// <summary>
    /// Drop on any GameObject to make it a conversation trigger.
    /// Wire to InteractableObject's UnityEvent, or call TriggerConversation() directly.
    /// Optionally auto-fires on scene load (useful for cutscene moments).
    /// </summary>
    public class DialogueTrigger : MonoBehaviour
    {
        [SerializeField] DialogueConversation conversation;
        [SerializeField] bool autoFireOnStart = false;
        [SerializeField] float autoFireDelay  = 0.5f;

        void Start()
        {
            if (autoFireOnStart)
                Invoke(nameof(TriggerConversation), autoFireDelay);
        }

        public void TriggerConversation()
        {
            if (DialogueManager.Instance != null)
                DialogueManager.Instance.BeginConversation(conversation);
            else
                Debug.LogWarning("[DialogueTrigger] No DialogueManager in scene.");
        }

        // ── Zone/combat hook ─────────────────────────────────────────────────
        /// <summary>
        /// Called by CombatManager.OnCombatEnd to trigger post-battle
        /// companion dialogue automatically.
        /// </summary>
        public void TriggerOnCombatEnd()
        {
            if (conversation == null) return;
            Invoke(nameof(TriggerConversation), 1.2f); // small delay for victory bark
        }
    }
}
