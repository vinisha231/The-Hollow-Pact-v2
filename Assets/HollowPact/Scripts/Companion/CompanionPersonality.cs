using UnityEngine;

namespace HollowPact.Companion
{
    [CreateAssetMenu(fileName = "NewCompanion", menuName = "HollowPact/Companion Personality")]
    public class CompanionPersonality : ScriptableObject
    {
        [Header("Identity")]
        public string companionId;
        public string displayName;
        public string archetype;
        public Sprite portrait;

        [Header("Personality (0-100)")]
        [Range(0,100)] public int warmth = 50;
        [Range(0,100)] public int ambition = 50;
        [Range(0,100)] public int honesty = 75;
        [Range(0,100)] public int courage = 60;
        [Range(0,100)] public int deceptionTolerance = 40;
        [Range(0,100)] public int loyaltyThreshold = 25;

        [Header("Backstory")]
        [TextArea(4, 10)] public string backstory;
        [TextArea(2, 5)] public string hiddenAgendaSummary;

        [Header("Voice")]
        public AudioClip[] attackBarks;
        public AudioClip[] hurtBarks;
        public AudioClip[] victoryBarks;
        public AudioClip[] lowTrustBarks;
        public AudioClip[] betrayalBarks;
        public AudioClip[] greetBarks;
        public AudioClip[] idleBarks;

        [Header("Speech Patterns")]
        [TextArea(1, 3)]
        public string[] speechExamples;

        [Header("Taboo Topics")]
        public string[] taboos;

        // ── Convenience accessors (camelCase for BarkPlayer) ─────────────────
        public string      CompanionName  => displayName;
        public Sprite      Portrait       => portrait;
        public AudioClip[] AttackBarks    => attackBarks;
        public AudioClip[] HurtBarks      => hurtBarks;
        public AudioClip[] VictoryBarks   => victoryBarks;
        public AudioClip[] LowTrustBarks  => lowTrustBarks;
        public AudioClip[] BetrayalBarks  => betrayalBarks;
        public AudioClip[] GreetBarks     => greetBarks;
        public AudioClip[] IdleBarks      => idleBarks;
    }
}
