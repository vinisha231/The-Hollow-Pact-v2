using UnityEngine;

namespace HollowPact.Dialogue
{
    /// <summary>
    /// A named conversation — just holds the entry node and metadata.
    /// Drag conversations onto trigger objects (NPCs, zone transitions, etc.)
    /// so they fire via InteractableObject's UnityEvent → DialogueManager.BeginConversation().
    /// </summary>
    [CreateAssetMenu(menuName = "HollowPact/Dialogue/Conversation", fileName = "NewConversation")]
    public class DialogueConversation : ScriptableObject
    {
        [Header("Identity")]
        public string conversationId;
        [TextArea(1, 3)]
        public string editorNote;

        [Header("Content")]
        public DialogueNode entryNode;

        [Tooltip("Minimum trust required to trigger this conversation. -1 = always.")]
        public int minTrust = -1;
        [Tooltip("Maximum trust that allows this conversation. 101 = always.")]
        public int maxTrust = 101;

        [Tooltip("Fire this conversation once per session only.")]
        public bool oneShot = false;

        [System.NonSerialized]
        public bool HasPlayed = false;

        /// <summary>True if trust score is within the gate and (not one-shot or not yet played).</summary>
        public bool IsAvailable(int currentTrust)
        {
            if (oneShot && HasPlayed) return false;
            return currentTrust >= minTrust && currentTrust <= maxTrust;
        }
    }
}
