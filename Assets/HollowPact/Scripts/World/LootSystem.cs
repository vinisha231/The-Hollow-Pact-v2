using System;
using System.Collections.Generic;
using UnityEngine;
using HollowPact.Companion;
using HollowPact.Core;

namespace HollowPact.World
{
    [Serializable]
    public class LootItem
    {
        public string itemId;
        public string displayName;
        public Sprite icon;
        public float  dropWeight   = 1f;
        public bool   isFlagged;           // companion may pocket this
        public int    trustImpact;         // if companion pockets it
    }

    /// <summary>
    /// Weighted-random loot generation with hostile-companion "pocketing" behaviour.
    /// Attach to chest/enemy GameObjects.
    /// </summary>
    public class LootSystem : MonoBehaviour
    {
        [SerializeField] List<LootItem> lootTable = new();
        [SerializeField] int minDrops = 1;
        [SerializeField] int maxDrops = 3;

        [Header("Betrayal Loot")]
        [SerializeField] TrustSystem companionTrust;
        [SerializeField] float companionPocketChance = 0.35f;   // at Hostile trust

        // Event: item picked up by player
        public static event Action<LootItem> OnItemPickedUp;
        // Event: companion pocketed item (soft betrayal)
        public static event Action<LootItem, string> OnItemPocketed;   // item, companionName

        public List<LootItem> GenerateLoot()
        {
            var result = new List<LootItem>();
            int count  = UnityEngine.Random.Range(minDrops, maxDrops + 1);
            float totalWeight = 0f;
            foreach (var item in lootTable) totalWeight += item.dropWeight;

            for (int i = 0; i < count; i++)
            {
                float roll = UnityEngine.Random.Range(0f, totalWeight);
                float cumul = 0f;
                foreach (var item in lootTable)
                {
                    cumul += item.dropWeight;
                    if (roll <= cumul) { result.Add(item); break; }
                }
            }
            return result;
        }

        /// <summary>
        /// Called when the player opens a chest or an enemy dies.
        /// Resolves companion pocketing before returning items to the player.
        /// </summary>
        public List<LootItem> OpenLoot()
        {
            var items   = GenerateLoot();
            var toPlayer = new List<LootItem>();

            foreach (var item in items)
            {
                bool companionPockets = item.isFlagged
                    && companionTrust != null
                    && companionTrust.Band == TrustBand.Hostile
                    && UnityEngine.Random.value < companionPocketChance;

                if (companionPockets)
                {
                    companionTrust.RecordEvent("item_stolen", item.trustImpact);
                    OnItemPocketed?.Invoke(item, companionTrust.CompanionId);
                    Debug.Log($"[LootSystem] Companion pocketed: {item.displayName}");
                }
                else
                {
                    toPlayer.Add(item);
                    OnItemPickedUp?.Invoke(item);
                }
            }
            return toPlayer;
        }
    }
}
