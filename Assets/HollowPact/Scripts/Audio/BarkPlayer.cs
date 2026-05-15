using System.Collections;
using UnityEngine;
using HollowPact.Companion;

namespace HollowPact.Audio
{
    /// <summary>
    /// Plays companion voice barks from CompanionPersonality AudioClip arrays.
    /// Respects a cooldown so barks don't overlap constantly.
    /// </summary>
    [RequireComponent(typeof(AudioSource))]
    public class BarkPlayer : MonoBehaviour
    {
        [SerializeField] CompanionPersonality personality;
        [SerializeField] float minBarkInterval = 4f;    // seconds between barks
        [SerializeField] float barkVolume      = 0.85f;

        AudioSource audioSource;
        float lastBarkTime = -99f;

        public enum BarkType
        {
            Attack,
            Hurt,
            Victory,
            LowTrust,
            Betrayal,
            Greet,
            Idle,
        }

        void Awake() => audioSource = GetComponent<AudioSource>();

        public void PlayBark(BarkType type)
        {
            if (personality == null) return;
            if (Time.time - lastBarkTime < minBarkInterval) return;

            AudioClip clip = PickClip(type);
            if (clip == null) return;

            lastBarkTime = Time.time;
            audioSource.PlayOneShot(clip, barkVolume);
        }

        AudioClip PickClip(BarkType type)
        {
            AudioClip[] pool = type switch
            {
                BarkType.Attack   => personality.AttackBarks,
                BarkType.Hurt     => personality.HurtBarks,
                BarkType.Victory  => personality.VictoryBarks,
                BarkType.LowTrust => personality.LowTrustBarks,
                BarkType.Betrayal => personality.BetrayalBarks,
                BarkType.Greet    => personality.GreetBarks,
                BarkType.Idle     => personality.IdleBarks,
                _                 => null,
            };
            if (pool == null || pool.Length == 0) return null;
            return pool[Random.Range(0, pool.Length)];
        }

        // ── Convenience coroutine for delayed barks ───────────────────────
        public void PlayBarkDelayed(BarkType type, float delay) =>
            StartCoroutine(DelayedBark(type, delay));

        IEnumerator DelayedBark(BarkType type, float delay)
        {
            yield return new WaitForSeconds(delay);
            PlayBark(type);
        }
    }
}
