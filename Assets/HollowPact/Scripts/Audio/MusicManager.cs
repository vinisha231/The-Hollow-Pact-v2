using System.Collections;
using UnityEngine;
using HollowPact.Core;

namespace HollowPact.Audio
{
    /// <summary>
    /// Adaptive music system – layers tracks based on game phase and trust level.
    /// Uses two AudioSources for smooth cross-fading.
    /// </summary>
    public class MusicManager : MonoBehaviour
    {
        public static MusicManager Instance { get; private set; }

        [Header("Tracks")]
        [SerializeField] AudioClip hubTheme;
        [SerializeField] AudioClip explorationTheme;
        [SerializeField] AudioClip combatTheme;
        [SerializeField] AudioClip betrayalTheme;
        [SerializeField] AudioClip gameOverTheme;
        [SerializeField] AudioClip victoryStinger;

        [Header("Settings")]
        [SerializeField] float crossfadeDuration = 1.5f;
        [SerializeField] [Range(0f,1f)] float masterVolume = 0.7f;

        AudioSource[] sources = new AudioSource[2];
        int activeIndex = 0;
        AudioClip currentClip;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            for (int i = 0; i < 2; i++)
            {
                sources[i]      = gameObject.AddComponent<AudioSource>();
                sources[i].loop = true;
                sources[i].volume = 0f;
            }
        }

        void OnEnable()  => GameManager.OnPhaseChanged += HandlePhaseChange;
        void OnDisable() => GameManager.OnPhaseChanged -= HandlePhaseChange;

        void HandlePhaseChange(GamePhase phase)
        {
            AudioClip target = phase switch
            {
                GamePhase.Hub      => hubTheme,
                GamePhase.Quest    => explorationTheme,
                GamePhase.Combat   => combatTheme,
                GamePhase.Betrayal => betrayalTheme,
                GamePhase.GameOver => gameOverTheme,
                _                  => null,
            };
            if (target != null && target != currentClip)
                CrossfadeTo(target);
        }

        public void CrossfadeTo(AudioClip clip, bool loop = true)
        {
            if (clip == currentClip) return;
            currentClip = clip;

            int next = 1 - activeIndex;
            sources[next].clip  = clip;
            sources[next].loop  = loop;
            sources[next].Play();

            StopAllCoroutines();
            StartCoroutine(Crossfade(activeIndex, next, crossfadeDuration));
            activeIndex = next;
        }

        IEnumerator Crossfade(int from, int to, float duration)
        {
            float t = 0f;
            float startVol = sources[from].volume;
            while (t < duration)
            {
                t += Time.deltaTime;
                float p = t / duration;
                sources[from].volume = Mathf.Lerp(startVol, 0f, p)        * masterVolume;
                sources[to].volume   = Mathf.Lerp(0f, masterVolume, p);
                yield return null;
            }
            sources[from].Stop();
        }

        public void PlayStinger(AudioClip stinger) =>
            AudioSource.PlayClipAtPoint(stinger, Camera.main?.transform.position ?? Vector3.zero, masterVolume);

        public void PlayVictoryStinger() => PlayStinger(victoryStinger);

        public void SetMasterVolume(float v)
        {
            masterVolume = Mathf.Clamp01(v);
            sources[activeIndex].volume = masterVolume;
        }
    }
}
