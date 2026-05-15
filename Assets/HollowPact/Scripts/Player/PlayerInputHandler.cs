using UnityEngine;
using UnityEngine.InputSystem;

namespace HollowPact.Player
{
    /// <summary>
    /// Bridges Unity's new Input System to PlayerCharacter method calls.
    /// Attach alongside PlayerCharacter; wire up your Input Action Asset
    /// or use the default keyboard bindings below.
    /// </summary>
    [RequireComponent(typeof(PlayerCharacter))]
    public class PlayerInputHandler : MonoBehaviour
    {
        PlayerCharacter player;

        void Awake() => player = GetComponent<PlayerCharacter>();

        void Update()
        {
            if (player == null || !player.IsAlive) return;

            var kb = Keyboard.current;
            if (kb == null) return;

            // Roll – Space
            if (kb.spaceKey.wasPressedThisFrame)
                player.TryRoll();

            // Light attack – Left Mouse / J
            if (kb.jKey.wasPressedThisFrame || (Mouse.current?.leftButton.wasPressedThisFrame ?? false))
                player.TryLightAttack();

            // Heavy attack – K / Right Mouse
            if (kb.kKey.wasPressedThisFrame || (Mouse.current?.rightButton.wasPressedThisFrame ?? false))
                player.TryHeavyAttack();
        }
    }
}
