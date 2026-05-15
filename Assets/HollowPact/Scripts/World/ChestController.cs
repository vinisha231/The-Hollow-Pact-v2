using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using HollowPact.Companion;

namespace HollowPact.World
{
    /// <summary>
    /// Chest with animated lid, loot generation, and companion pocketing integration.
    /// Requires an InteractableObject on the same GameObject to handle the E-prompt.
    /// </summary>
    [RequireComponent(typeof(InteractableObject))]
    public class ChestController : MonoBehaviour
    {
        [SerializeField] LootSystem lootSystem;
        [SerializeField] Animator   chestAnimator;
        [SerializeField] Transform  lootSpawnPoint;

        [Header("Particle FX")]
        [SerializeField] ParticleSystem openParticles;
        [SerializeField] ParticleSystem companionPocketParticles;

        static readonly int AH_Open = Animator.StringToHash("Open");

        bool opened = false;

        // Called by InteractableObject's UnityEvent
        public void OnInteract()
        {
            if (opened) return;
            opened = true;
            StartCoroutine(OpenSequence());
        }

        IEnumerator OpenSequence()
        {
            chestAnimator?.SetTrigger(AH_Open);
            openParticles?.Play();

            yield return new WaitForSeconds(0.35f);  // wait for lid anim

            var items = lootSystem?.OpenLoot() ?? new List<LootItem>();

            if (items.Count == 0)
                Debug.Log("[Chest] Empty — companion may have pocketed everything!");
            else
                Debug.Log($"[Chest] Player received {items.Count} item(s): " +
                          string.Join(", ", items.ConvertAll(i => i.displayName)));

            // Show subtitle for dramatic effect
            string msg = items.Count > 0
                ? $"Found: {items[0].displayName}" + (items.Count > 1 ? $" (+{items.Count - 1} more)" : "")
                : "The chest is empty...";
            UI.HUDManager.Instance?.ShowSubtitle(msg, 3f);
        }

        // LootSystem fires this event when companion pockets an item
        void OnEnable()
        {
            LootSystem.OnItemPocketed += HandleItemPocketed;
        }

        void OnDisable()
        {
            LootSystem.OnItemPocketed -= HandleItemPocketed;
        }

        void HandleItemPocketed(LootItem item, string companionId)
        {
            companionPocketParticles?.Play();
            UI.HUDManager.Instance?.ShowSubtitle(
                $"{companionId} slips something into their cloak...", 4f);
        }
    }
}
