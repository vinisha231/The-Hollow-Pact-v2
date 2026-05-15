using System;
using UnityEngine;

namespace HollowPact.Dialogue
{
    /// <summary>
    /// A single beat in a conversation: the companion speaks, then the player
    /// picks from up to four choices (Episode-style). Each choice can shift
    /// companion trust and branch to a follow-up node.
    /// </summary>
    [CreateAssetMenu(menuName = "HollowPact/Dialogue/Node", fileName = "NewDialogueNode")]
    public class DialogueNode : ScriptableObject
    {
        [Header("Companion Line")]
        [TextArea(2, 6)]
        public string companionLine;

        [Tooltip("Optional: override which companion portrait expression to show.")]
        public CompanionExpression expression = CompanionExpression.Neutral;

        [Header("Player Choices (2-4)")]
        public DialogueChoice[] choices;

        [Header("Auto-advance (no choices)")]
        [Tooltip("If true and choices is empty, advance automatically after delay.")]
        public bool autoAdvance = false;
        public float autoAdvanceDelay = 2f;
        public DialogueNode autoNextNode;
    }

    [Serializable]
    public class DialogueChoice
    {
        [TextArea(1, 3)]
        public string choiceText;

        [Tooltip("+/- applied to companion trust score.")]
        public int trustDelta;

        [Tooltip("Optional tag fed to the trust system (e.g. 'confided_in_companion').")]
        public string trustEventTag;

        [Tooltip("Next node to play. Leave null to end the conversation.")]
        public DialogueNode nextNode;

        [Tooltip("Optional bark type the companion plays after this choice.")]
        public CompanionReaction companionReaction = CompanionReaction.None;
    }

    public enum CompanionExpression
    {
        Neutral, Happy, Suspicious, Angry, Hurt, Grateful, Guarded
    }

    public enum CompanionReaction
    {
        None, Pleased, Displeased, Surprised, Withdrawn, Warm
    }
}
