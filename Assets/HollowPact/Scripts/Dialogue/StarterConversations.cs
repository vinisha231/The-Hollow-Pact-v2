using UnityEngine;

namespace HollowPact.Dialogue
{
    /// <summary>
    /// Creates sample DialogueNode / DialogueConversation objects at runtime
    /// so the game is playable out-of-the-box without pre-authoring every SO.
    ///
    /// Usage: Add to any scene GameObject. Each conversation is stored as a
    /// runtime ScriptableObject and pushed to DialogueTriggers by companion ID.
    /// </summary>
    public class StarterConversations : MonoBehaviour
    {
        [Header("Optional: override which conversation fires on hub enter")]
        [SerializeField] bool autoFireHubGreeting = true;
        [SerializeField] float hubGreetingDelay   = 1.5f;

        void Start()
        {
            if (autoFireHubGreeting)
                Invoke(nameof(FireHubGreeting), hubGreetingDelay);
        }

        void FireHubGreeting()
        {
            var conv = BuildHubGreeting();
            DialogueManager.Instance?.BeginConversation(conv);
        }

        // ── Hub greeting – first conversation ────────────────────────────────
        public static DialogueConversation BuildHubGreeting()
        {
            // ── Leaf nodes (no choices — auto-advance back to hub) ────────────
            var endWarm = MakeAutoNode(
                "Good. I'll be around if you need me.",
                CompanionExpression.Happy, 1.8f);

            var endCold = MakeAutoNode(
                "Fine. Don't expect miracles.",
                CompanionExpression.Guarded, 1.8f);

            var endNeutral = MakeAutoNode(
                "Understood. Let's not waste time then.",
                CompanionExpression.Neutral, 1.8f);

            var endShare = MakeAutoNode(
                "Ha. You're not wrong. I had worse company. Once.",
                CompanionExpression.Grateful, 2f);

            // ── Branch: player pushed back ────────────────────────────────────
            var branchPushBack = MakeChoiceNode(
                "You don't trust easy either — I'll grant you that.",
                CompanionExpression.Suspicious,
                new DialogueChoice
                {
                    choiceText    = "\"Then we're even. Good.\"",
                    trustDelta    = +5,
                    trustEventTag = "confided_in_companion",
                    nextNode      = endWarm,
                    companionReaction = CompanionReaction.Pleased,
                },
                new DialogueChoice
                {
                    choiceText    = "\"I still have questions about your past.\"",
                    trustDelta    = -4,
                    trustEventTag = "pried_into_past",
                    nextNode      = endCold,
                    companionReaction = CompanionReaction.Withdrawn,
                },
                new DialogueChoice
                {
                    choiceText    = "\"Fair enough. Forget I asked.\"",
                    trustDelta    = 0,
                    nextNode      = endNeutral,
                }
            );

            // ── Branch: player shared something ──────────────────────────────
            var branchShared = MakeChoiceNode(
                "You actually said that out loud. Most people don't.",
                CompanionExpression.Guarded,
                new DialogueChoice
                {
                    choiceText    = "\"I figured you'd understand.\"",
                    trustDelta    = +8,
                    trustEventTag = "confided_in_companion",
                    nextNode      = endShare,
                    companionReaction = CompanionReaction.Warm,
                },
                new DialogueChoice
                {
                    choiceText    = "\"Don't read into it. Just an observation.\"",
                    trustDelta    = 0,
                    nextNode      = endNeutral,
                }
            );

            // ── Root node ─────────────────────────────────────────────────────
            var root = MakeChoiceNode(
                "We should talk before we go any further. I want to know what kind of person I'm travelling with.",
                CompanionExpression.Neutral,
                new DialogueChoice
                {
                    choiceText    = "\"Someone who keeps their word. That's all you need to know.\"",
                    trustDelta    = +6,
                    trustEventTag = "kept_promise",
                    nextNode      = endWarm,
                    companionReaction = CompanionReaction.Pleased,
                },
                new DialogueChoice
                {
                    choiceText    = "\"Someone trying to survive. Same as you.\"",
                    trustDelta    = +3,
                    nextNode      = branchShared,
                    companionReaction = CompanionReaction.Surprised,
                },
                new DialogueChoice
                {
                    choiceText    = "\"Someone who doesn't need a character reference. Can we move?\"",
                    trustDelta    = -5,
                    trustEventTag = "humiliated_companion",
                    nextNode      = branchPushBack,
                    companionReaction = CompanionReaction.Displeased,
                },
                new DialogueChoice
                {
                    choiceText    = "\"Why does it matter to you?\"",
                    trustDelta    = 0,
                    nextNode      = branchPushBack,
                }
            );

            var conv = ScriptableObject.CreateInstance<DialogueConversation>();
            conv.conversationId = "hub_greeting";
            conv.entryNode      = root;
            conv.oneShot        = true;
            return conv;
        }

        // ── Post-combat reaction ──────────────────────────────────────────────
        public static DialogueConversation BuildPostCombat()
        {
            var endThanks = MakeAutoNode("Next time shout sooner. I almost missed it.", CompanionExpression.Neutral, 2f);
            var endProud  = MakeAutoNode("Don't go getting sentimental on me.", CompanionExpression.Happy, 2f);
            var endCold   = MakeAutoNode("Sure. Forget I said anything.", CompanionExpression.Guarded, 2f);

            var root = MakeChoiceNode(
                "You held your own back there. More than I expected.",
                CompanionExpression.Neutral,
                new DialogueChoice
                {
                    choiceText    = "\"You weren't bad yourself.\"",
                    trustDelta    = +5,
                    trustEventTag = "complimented_companion",
                    nextNode      = endProud,
                    companionReaction = CompanionReaction.Pleased,
                },
                new DialogueChoice
                {
                    choiceText    = "\"I had a plan. You just happened to help.\"",
                    trustDelta    = -3,
                    nextNode      = endCold,
                    companionReaction = CompanionReaction.Withdrawn,
                },
                new DialogueChoice
                {
                    choiceText    = "\"Thanks. Watch my back next time and we'll be fine.\"",
                    trustDelta    = +2,
                    nextNode      = endThanks,
                }
            );

            var conv = ScriptableObject.CreateInstance<DialogueConversation>();
            conv.conversationId = "post_combat";
            conv.entryNode      = root;
            conv.oneShot        = false;   // can repeat
            return conv;
        }

        // ── Low trust confrontation ───────────────────────────────────────────
        public static DialogueConversation BuildLowTrustConfrontation()
        {
            var endContinue = MakeAutoNode(
                "Good. Because I was starting to wonder.",
                CompanionExpression.Suspicious, 2f);

            var endQuit = MakeAutoNode(
                "Then why are you still here?",
                CompanionExpression.Angry, 2f);

            var endPromise = MakeAutoNode(
                "Words are cheap. I'll be watching.",
                CompanionExpression.Guarded, 2f);

            var root = MakeChoiceNode(
                "We need to talk. Right now. Because this — whatever this is between us — isn't working.",
                CompanionExpression.Angry,
                new DialogueChoice
                {
                    choiceText    = "\"You're right. I've been keeping things from you. That stops now.\"",
                    trustDelta    = +12,
                    trustEventTag = "confided_in_companion",
                    nextNode      = endContinue,
                    companionReaction = CompanionReaction.Surprised,
                },
                new DialogueChoice
                {
                    choiceText    = "\"I don't owe you an explanation.\"",
                    trustDelta    = -8,
                    trustEventTag = "humiliated_companion",
                    nextNode      = endQuit,
                    companionReaction = CompanionReaction.Displeased,
                },
                new DialogueChoice
                {
                    choiceText    = "\"I'll do better. That's a promise.\"",
                    trustDelta    = +6,
                    trustEventTag = "kept_promise",
                    nextNode      = endPromise,
                    companionReaction = CompanionReaction.Withdrawn,
                },
                new DialogueChoice
                {
                    choiceText    = "\"Maybe you're right. I've been distracted.\"",
                    trustDelta    = +3,
                    nextNode      = endPromise,
                }
            );

            var conv = ScriptableObject.CreateInstance<DialogueConversation>();
            conv.conversationId = "low_trust_confrontation";
            conv.entryNode      = root;
            conv.oneShot        = true;
            conv.minTrust       = 0;
            conv.maxTrust       = 30;   // only fires at low trust
            return conv;
        }

        // ── Factory helpers ───────────────────────────────────────────────────
        static DialogueNode MakeChoiceNode(string line, CompanionExpression expr,
            params DialogueChoice[] choices)
        {
            var node = ScriptableObject.CreateInstance<DialogueNode>();
            node.companionLine = line;
            node.expression    = expr;
            node.choices       = choices;
            return node;
        }

        static DialogueNode MakeAutoNode(string line, CompanionExpression expr, float delay)
        {
            var node = ScriptableObject.CreateInstance<DialogueNode>();
            node.companionLine    = line;
            node.expression       = expr;
            node.autoAdvance      = true;
            node.autoAdvanceDelay = delay;
            return node;
        }
    }
}
