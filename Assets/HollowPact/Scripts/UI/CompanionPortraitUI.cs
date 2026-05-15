using UnityEngine;
using UnityEngine.UI;
using TMPro;
using HollowPact.Companion;

namespace HollowPact.UI
{
    /// <summary>
    /// Animates the companion portrait widget – pulse on bark, shake on betrayal.
    /// </summary>
    public class CompanionPortraitUI : MonoBehaviour
    {
        [SerializeField] Image          portrait;
        [SerializeField] TextMeshProUGUI nameLabel;
        [SerializeField] Animator       uiAnimator;

        static readonly int AH_Pulse   = Animator.StringToHash("Pulse");
        static readonly int AH_Shake   = Animator.StringToHash("Shake");
        static readonly int AH_Betray  = Animator.StringToHash("Betray");

        public void Initialise(CompanionPersonality personality)
        {
            if (portrait   != null) portrait.sprite  = personality.Portrait;
            if (nameLabel  != null) nameLabel.text    = personality.CompanionName;
        }

        public void PulseOnBark()  => uiAnimator?.SetTrigger(AH_Pulse);
        public void ShakeOnHurt()  => uiAnimator?.SetTrigger(AH_Shake);
        public void BetrayalFlash() => uiAnimator?.SetTrigger(AH_Betray);
    }
}
