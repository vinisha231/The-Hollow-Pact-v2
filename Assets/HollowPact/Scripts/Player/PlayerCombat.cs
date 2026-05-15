using UnityEngine;
using HollowPact.Audio;

namespace HollowPact.Player
{
    /// <summary>
    /// Visual and audio feedback for player combat events (screen shake, VFX triggers, bark lines).
    /// Works alongside PlayerCharacter and PlayerInputHandler.
    /// </summary>
    [RequireComponent(typeof(PlayerCharacter))]
    public class PlayerCombat : MonoBehaviour
    {
        [Header("Hit VFX")]
        [SerializeField] ParticleSystem hitParticles;
        [SerializeField] ParticleSystem blockParticles;

        [Header("Screen Shake")]
        [SerializeField] float hitShakeMagnitude  = 0.15f;
        [SerializeField] float hitShakeDuration   = 0.12f;

        [Header("Audio")]
        [SerializeField] AudioSource weaponSwing;
        [SerializeField] AudioClip[] swingClips;
        [SerializeField] AudioClip[] impactClips;

        PlayerCharacter player;

        void Awake() => player = GetComponent<PlayerCharacter>();

        void OnEnable()  => PlayerCharacter.OnHealthChanged += OnHealthChanged;
        void OnDisable() => PlayerCharacter.OnHealthChanged -= OnHealthChanged;

        void OnHealthChanged(float current, float max)
        {
            // Called when player takes damage
            if (current < max) TriggerHitFeedback();
        }

        public void TriggerSwingFeedback()
        {
            PlayRandom(weaponSwing, swingClips);
        }

        public void TriggerHitFeedback()
        {
            hitParticles?.Play();
            PlayRandom(weaponSwing, impactClips);
            StartCoroutine(ScreenShakeRoutine(hitShakeMagnitude, hitShakeDuration));
        }

        public void TriggerBlockFeedback()
        {
            blockParticles?.Play();
        }

        System.Collections.IEnumerator ScreenShakeRoutine(float magnitude, float duration)
        {
            var cam = Camera.main;
            if (cam == null) yield break;

            Vector3 originalPos = cam.transform.localPosition;
            float elapsed = 0f;
            while (elapsed < duration)
            {
                float x = Random.Range(-1f, 1f) * magnitude;
                float y = Random.Range(-1f, 1f) * magnitude;
                cam.transform.localPosition = originalPos + new Vector3(x, y, 0f);
                elapsed += Time.deltaTime;
                yield return null;
            }
            cam.transform.localPosition = originalPos;
        }

        void PlayRandom(AudioSource src, AudioClip[] clips)
        {
            if (src == null || clips == null || clips.Length == 0) return;
            src.PlayOneShot(clips[Random.Range(0, clips.Length)]);
        }
    }
}
