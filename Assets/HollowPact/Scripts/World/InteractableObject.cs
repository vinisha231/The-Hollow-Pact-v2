using UnityEngine;
using UnityEngine.Events;

namespace HollowPact.World
{
    /// <summary>
    /// Generic interactable – chests, levers, NPCs, quest items.
    /// Player walks within range, HUD shows prompt, press E to interact.
    /// </summary>
    public class InteractableObject : MonoBehaviour
    {
        [Header("Settings")]
        [SerializeField] string promptText = "Press E to interact";
        [SerializeField] float  interactRange = 2.5f;
        [SerializeField] bool   oneShot       = true;

        [Header("Events")]
        [SerializeField] UnityEvent onInteract;

        bool used;
        bool playerInRange;
        Transform playerTransform;

        void Start()
        {
            var player = Player.PlayerCharacter.Instance;
            if (player) playerTransform = player.transform;
        }

        void Update()
        {
            if (used && oneShot) return;
            if (playerTransform == null) return;

            float dist = Vector3.Distance(transform.position, playerTransform.position);
            bool inRange = dist <= interactRange;

            if (inRange != playerInRange)
            {
                playerInRange = inRange;
                if (inRange)
                    UI.HUDManager.Instance?.ShowPrompt(promptText);
                else
                    UI.HUDManager.Instance?.HidePrompt();
            }

            if (inRange && UnityEngine.InputSystem.Keyboard.current?.eKey.wasPressedThisFrame == true)
                Interact();
        }

        void Interact()
        {
            if (used && oneShot) return;
            used = true;
            onInteract?.Invoke();
            UI.HUDManager.Instance?.HidePrompt();
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, interactRange);
        }
    }
}
