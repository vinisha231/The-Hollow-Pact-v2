using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using HollowPact.Core;
using HollowPact.Player;
using HollowPact.Companion;

namespace HollowPact.UI
{
    /// <summary>
    /// Drives all in-game HUD elements: health/stamina bars, trust indicators,
    /// dialogue subtitles, zone name flash, and contextual prompts.
    /// </summary>
    public class HUDManager : MonoBehaviour
    {
        public static HUDManager Instance { get; private set; }

        // ── Health / Stamina ─────────────────────────────────────────────────
        [Header("Player Vitals")]
        [SerializeField] Slider healthBar;
        [SerializeField] Slider staminaBar;
        [SerializeField] Image  healthFill;
        [SerializeField] Color  healthColorHigh = new Color(0.2f, 0.85f, 0.4f);
        [SerializeField] Color  healthColorLow  = new Color(0.9f, 0.15f, 0.15f);

        // ── Companion portrait ───────────────────────────────────────────────
        [Header("Companion Portrait")]
        [SerializeField] Image         companionPortrait;
        [SerializeField] Image         trustRing;          // tinted by trust band
        [SerializeField] TextMeshProUGUI companionNameText;
        [SerializeField] Color         trustColor_Devoted    = new Color(0.15f, 0.55f, 1f);
        [SerializeField] Color         trustColor_Loyal      = new Color(0.2f, 0.85f, 0.4f);
        [SerializeField] Color         trustColor_Neutral    = new Color(0.9f, 0.85f, 0.2f);
        [SerializeField] Color         trustColor_Suspicious = new Color(0.9f, 0.5f, 0.1f);
        [SerializeField] Color         trustColor_Hostile    = new Color(0.9f, 0.1f, 0.1f);

        // ── Subtitles ────────────────────────────────────────────────────────
        [Header("Dialogue")]
        [SerializeField] CanvasGroup   subtitlePanel;
        [SerializeField] TextMeshProUGUI subtitleText;
        [SerializeField] float         subtitleFadeTime = 0.2f;

        // ── Zone flash ───────────────────────────────────────────────────────
        [Header("Zone Name")]
        [SerializeField] CanvasGroup   zoneNamePanel;
        [SerializeField] TextMeshProUGUI zoneNameText;
        [SerializeField] float         zoneDisplayTime = 3f;

        // ── Interaction prompt ───────────────────────────────────────────────
        [Header("Interaction Prompt")]
        [SerializeField] CanvasGroup   promptPanel;
        [SerializeField] TextMeshProUGUI promptText;

        // ── Damage vignette ──────────────────────────────────────────────────
        [Header("Damage Vignette")]
        [SerializeField] CanvasGroup   damageVignette;
        [SerializeField] float         vignetteFadeSpeed = 3f;

        float vignetteTarget = 0f;

        // ── Unity lifecycle ──────────────────────────────────────────────────
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
        }

        void OnEnable()
        {
            PlayerCharacter.OnHealthChanged  += UpdateHealth;
            PlayerCharacter.OnStaminaChanged += UpdateStamina;
            PlayerCharacter.OnPlayerDied     += OnPlayerDied;
            TrustSystem.OnTrustBandChanged   += OnTrustBandChanged;
        }

        void OnDisable()
        {
            PlayerCharacter.OnHealthChanged  -= UpdateHealth;
            PlayerCharacter.OnStaminaChanged -= UpdateStamina;
            PlayerCharacter.OnPlayerDied     -= OnPlayerDied;
            TrustSystem.OnTrustBandChanged   -= OnTrustBandChanged;
        }

        void Update()
        {
            // Smooth vignette fade
            if (damageVignette != null)
            {
                damageVignette.alpha = Mathf.MoveTowards(
                    damageVignette.alpha, vignetteTarget, vignetteFadeSpeed * Time.deltaTime);
                if (damageVignette.alpha <= 0f) vignetteTarget = 0f;
            }
        }

        // ── Health / Stamina ─────────────────────────────────────────────────
        void UpdateHealth(float current, float max)
        {
            if (healthBar)  healthBar.value  = current / max;
            if (healthFill) healthFill.color  = Color.Lerp(healthColorLow, healthColorHigh, current / max);

            // Flash vignette on damage
            vignetteTarget = Mathf.Clamp01(1f - current / max) * 0.6f;
        }

        void UpdateStamina(float current, float max)
        {
            if (staminaBar) staminaBar.value = current / max;
        }

        // ── Trust ────────────────────────────────────────────────────────────
        void OnTrustBandChanged(TrustBand band)
        {
            if (trustRing == null) return;
            trustRing.color = band switch
            {
                TrustBand.Devoted    => trustColor_Devoted,
                TrustBand.Loyal      => trustColor_Loyal,
                TrustBand.Neutral    => trustColor_Neutral,
                TrustBand.Suspicious => trustColor_Suspicious,
                TrustBand.Hostile    => trustColor_Hostile,
                _                    => Color.white,
            };
        }

        public void SetCompanionPortrait(Sprite sprite, string companionName)
        {
            if (companionPortrait) companionPortrait.sprite = sprite;
            if (companionNameText) companionNameText.text   = companionName;
        }

        // ── Subtitles ────────────────────────────────────────────────────────
        public void ShowSubtitle(string text, float duration = 4f)
        {
            StopAllCoroutines();
            StartCoroutine(SubtitleRoutine(text, duration));
        }

        IEnumerator SubtitleRoutine(string text, float duration)
        {
            if (subtitleText)  subtitleText.text = text;
            yield return StartCoroutine(FadeCanvas(subtitlePanel, 0f, 1f, subtitleFadeTime));
            yield return new WaitForSeconds(duration);
            yield return StartCoroutine(FadeCanvas(subtitlePanel, 1f, 0f, subtitleFadeTime));
        }

        // ── Zone name flash ──────────────────────────────────────────────────
        public void ShowZoneName(string zoneName)
        {
            if (zoneNameText) zoneNameText.text = zoneName;
            StartCoroutine(ZoneNameRoutine());
        }

        IEnumerator ZoneNameRoutine()
        {
            yield return StartCoroutine(FadeCanvas(zoneNamePanel, 0f, 1f, 0.5f));
            yield return new WaitForSeconds(zoneDisplayTime);
            yield return StartCoroutine(FadeCanvas(zoneNamePanel, 1f, 0f, 0.8f));
        }

        // ── Interaction prompt ───────────────────────────────────────────────
        public void ShowPrompt(string text)
        {
            if (promptText)  promptText.text      = text;
            if (promptPanel) promptPanel.alpha     = 1f;
            if (promptPanel) promptPanel.blocksRaycasts = true;
        }

        public void HidePrompt()
        {
            if (promptPanel) promptPanel.alpha = 0f;
            if (promptPanel) promptPanel.blocksRaycasts = false;
        }

        // ── Betrayal Banner ──────────────────────────────────────────────────
        public void ShowBetrayalBanner(string companionName)
        {
            ShowSubtitle($"⚠ {companionName} has betrayed you!", 6f);
            vignetteTarget = 0.85f;          // hard vignette flash
        }

        // ── Game Over ────────────────────────────────────────────────────────
        void OnPlayerDied() => GameManager.Instance?.SetPhase(GamePhase.GameOver);

        // ── Utility ──────────────────────────────────────────────────────────
        IEnumerator FadeCanvas(CanvasGroup cg, float from, float to, float duration)
        {
            if (cg == null) yield break;
            float t = 0f;
            cg.alpha = from;
            while (t < duration)
            {
                t += Time.deltaTime;
                cg.alpha = Mathf.Lerp(from, to, t / duration);
                yield return null;
            }
            cg.alpha = to;
            cg.blocksRaycasts = to > 0.5f;
        }
    }
}
