using UnityEngine;
using System.Collections.Generic;
using HollowPact.Core;

namespace HollowPact.Companion
{
    /// <summary>
    /// Hidden trust engine — never shown as a number to the player.
    /// Drives companion dialogue tone, combat behaviour, and betrayal.
    /// </summary>
    public class TrustSystem : MonoBehaviour
    {
        // ── Singleton-like access so SaveSystem can read active state ────────
        public static TrustSystem ActiveInstance { get; private set; }

        [Header("Identity")]
        public string companionId = "unknown";

        [Header("Settings")]
        [Range(0, 100)] public int startingTrust = 50;
        [Range(0, 100)] public int betrayalThreshold = 25;

        [Header("Runtime (read-only in Inspector)")]
        [SerializeField, Range(0, 100)] private int _trustValue = 50;
        [SerializeField] private TrustBand _currentBand = TrustBand.Neutral;
        [SerializeField] private bool _betrayalUnlocked = false;

        public int TrustValue  => _trustValue;
        public TrustBand Band  => _currentBand;
        public bool BetrayalUnlocked => _betrayalUnlocked;
        public string CompanionId    => companionId;

        public static event System.Action<TrustBand> OnTrustBandChanged;
        public static event System.Action OnBetrayalUnlocked;

        // Designer-tunable event weights
        private static readonly Dictionary<string, int> EventWeights = new()
        {
            { "kept_promise",           +8  },
            { "broke_promise",          -15 },
            { "defended_companion",     +10 },
            { "abandoned_companion",    -20 },
            { "shared_loot",            +5  },
            { "stole_loot",             -12 },
            { "helped_villager",        +2  },
            { "harmed_villager",        -8  },
            { "lied_to_companion",      -10 },
            { "confided_in_companion",  +6  },
            { "completed_quest",        +15 },
            { "blocked_agenda",         -18 },
            { "humiliated_companion",   -25 },
            { "complimented_companion", +2  },
        };

        void Awake()
        {
            _trustValue    = startingTrust;
            ActiveInstance = this;
        }

        void OnDestroy()
        {
            if (ActiveInstance == this) ActiveInstance = null;
        }

        /// <summary>Static helper so QuestManager can poke trust without a direct reference.</summary>
        public static void RecordEventStatic(string eventType, int overrideDelta = int.MinValue)
        {
            if (ActiveInstance != null)
                ActiveInstance.RecordEvent(eventType, overrideDelta);
        }

        public void RecordEvent(string eventType, int overrideDelta = int.MinValue)
        {
            int delta = overrideDelta != int.MinValue
                ? overrideDelta
                : EventWeights.GetValueOrDefault(eventType, 0);

            bool wasAbove = _trustValue > betrayalThreshold;
            _trustValue = Mathf.Clamp(_trustValue + delta, 0, 100);

            var newBand = ComputeBand(_trustValue);
            if (newBand != _currentBand)
            {
                _currentBand = newBand;
                OnTrustBandChanged?.Invoke(_currentBand);
            }

            if (wasAbove && _trustValue <= betrayalThreshold && !_betrayalUnlocked)
            {
                _betrayalUnlocked = true;
                Debug.LogWarning($"[TrustSystem] BETRAYAL UNLOCKED — trust={_trustValue}");
                OnBetrayalUnlocked?.Invoke();
            }
        }

        public string GetLLMToneDirective() => _currentBand switch
        {
            TrustBand.Devoted    => "You are deeply loyal and openly warm.",
            TrustBand.Loyal      => "You are cooperative and professional.",
            TrustBand.Neutral    => "You are guarded and give clipped answers.",
            TrustBand.Suspicious => "You are wary and watch your words.",
            TrustBand.Hostile    => "You are cold, contemptuous, and look for exits.",
            _ => ""
        };

        static TrustBand ComputeBand(int v) => v switch
        {
            >= 80 => TrustBand.Devoted,
            >= 60 => TrustBand.Loyal,
            >= 40 => TrustBand.Neutral,
            >= 20 => TrustBand.Suspicious,
            _     => TrustBand.Hostile
        };
    }
}
