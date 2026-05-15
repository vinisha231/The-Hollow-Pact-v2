using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using HollowPact.Core;

namespace HollowPact.World
{
    /// <summary>
    /// Handles zone transitions with loading screens.
    /// Each zone maps to a Unity scene name.
    /// </summary>
    public class ZoneManager : MonoBehaviour
    {
        public static ZoneManager Instance { get; private set; }

        [Header("Loading Screen")]
        [SerializeField] CanvasGroup loadingScreen;
        [SerializeField] UnityEngine.UI.Slider loadingBar;
        [SerializeField] float minLoadTime = 0.8f;   // prevent flash for fast loads

        [Header("Zone Definitions")]
        [SerializeField] ZoneDefinition[] zones;

        public string CurrentZoneId { get; private set; } = "saltmere_hub";

        // Events
        public static event Action<string> OnZoneEntered;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (loadingScreen) loadingScreen.alpha = 0f;
        }

        public void TravelToZone(string zoneId)
        {
            var def = System.Array.Find(zones, z => z.id == zoneId);
            if (def == null) { Debug.LogWarning($"Zone '{zoneId}' undefined."); return; }
            StartCoroutine(LoadZoneRoutine(def));
        }

        IEnumerator LoadZoneRoutine(ZoneDefinition def)
        {
            // Fade in loading screen
            yield return StartCoroutine(FadeCanvas(loadingScreen, 0f, 1f, 0.3f));

            var op = SceneManager.LoadSceneAsync(def.sceneName);
            op.allowSceneActivation = false;

            float elapsed = 0f;
            while (!op.isDone)
            {
                elapsed += Time.deltaTime;
                float progress = Mathf.Clamp01(op.progress / 0.9f);
                if (loadingBar) loadingBar.value = progress;
                if (op.progress >= 0.9f && elapsed >= minLoadTime)
                    op.allowSceneActivation = true;
                yield return null;
            }

            CurrentZoneId = def.id;
            OnZoneEntered?.Invoke(def.id);
            UI.HUDManager.Instance?.ShowZoneName(def.displayName);

            yield return StartCoroutine(FadeCanvas(loadingScreen, 1f, 0f, 0.4f));
        }

        static IEnumerator FadeCanvas(CanvasGroup cg, float from, float to, float dur)
        {
            if (cg == null) yield break;
            float t = 0f;
            cg.alpha = from;
            while (t < dur) { t += Time.deltaTime; cg.alpha = Mathf.Lerp(from, to, t / dur); yield return null; }
            cg.alpha = to;
        }
    }

    [Serializable]
    public class ZoneDefinition
    {
        public string id;
        public string displayName;
        public string sceneName;
        [TextArea(1, 3)]
        public string loreBlurb;
    }
}
