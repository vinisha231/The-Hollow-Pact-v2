using UnityEngine;
using System.Collections.Generic;
using HollowPact.Core;
using HollowPact.Companion;

namespace HollowPact.Combat
{
    public enum BetrayalType { None, Sandbag, IntelLeak, ItemHoard, Desert, StealMacguffin, TurnHostile }

    [System.Serializable]
    public class NarrativeBeat
    {
        public string beatId;
        public string label;
        [Range(0, 100)] public int requiresTrustBelow = 30;
        public BetrayalType betrayalType;
        [TextArea(1, 3)] public string[] telegraphHints;
    }

    /// <summary>
    /// Evaluates named narrative beats to decide if a companion betrays.
    /// Hard betrayals are one-shot; soft betrayals can repeat.
    /// </summary>
    public class BetrayalSystem : MonoBehaviour
    {
        [Header("Narrative Beats")]
        public List<NarrativeBeat> beats = new()
        {
            new NarrativeBeat
            {
                beatId = "act1_treasure_room",
                label = "Act 1 — Treasure Room",
                requiresTrustBelow = 30,
                betrayalType = BetrayalType.StealMacguffin,
                telegraphHints = new[]
                {
                    "Companion grew unusually interested in the map",
                    "Companion asked twice about the vault location",
                    "Companion went quiet after learning the artifact's value"
                }
            },
            new NarrativeBeat
            {
                beatId = "act2_midboss",
                label = "Act 2 — Mid Boss",
                requiresTrustBelow = 20,
                betrayalType = BetrayalType.TurnHostile,
                telegraphHints = new[]
                {
                    "Companion has been hostile for several sessions",
                    "Companion missed two critical heals in the last dungeon"
                }
            },
        };

        readonly HashSet<string> _triggeredHardBetraysals = new();

        public event System.Action<NarrativeBeat> OnBetrayalTriggered;

        public bool Evaluate(string beatId, TrustSystem trust)
        {
            var beat = beats.Find(b => b.beatId == beatId);
            if (beat == null) return false;

            bool isHard = beat.betrayalType is BetrayalType.StealMacguffin
                or BetrayalType.TurnHostile or BetrayalType.Desert;

            if (isHard && _triggeredHardBetraysals.Contains(beatId)) return false;
            if (trust.TrustValue >= beat.requiresTrustBelow) return false;

            if (isHard) _triggeredHardBetraysals.Add(beatId);

            Debug.LogWarning($"[BetrayalSystem] {beat.label} triggered! Type={beat.betrayalType}");
            OnBetrayalTriggered?.Invoke(beat);
            return true;
        }
    }
}
