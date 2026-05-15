using UnityEngine;
using UnityEngine.UI;
using TMPro;
using System.Collections;
using HollowPact.Companion;
using HollowPact.Core;

namespace HollowPact.Dialogue
{
    /// <summary>
    /// Handles push-to-talk voice input and text dialogue display.
    /// Companion responses come from the AI orchestration service (stubbed).
    /// </summary>
    public class DialogueManager : MonoBehaviour
    {
        [Header("UI References")]
        public GameObject subtitlePanel;
        public TextMeshProUGUI subtitleText;
        public Image micIndicator;
        public TextMeshProUGUI speakerLabel;

        [Header("Settings")]
        public KeyCode pushToTalkKey = KeyCode.V;
        public float subtitleFadeDuration = 4f;
        public Color[] companionColors;

        [Header("Runtime")]
        [SerializeField] private bool _isRecording;
        [SerializeField] private bool _inCombat;

        CompanionController _companion;
        Coroutine _fadeCoroutine;

        public static event System.Action<string> OnPlayerSpoke; // text → orchestration

        void Awake()
        {
            _companion = FindFirstObjectByType<CompanionController>();
            GameManager.OnPhaseChanged += OnPhaseChanged;
        }

        void OnDestroy() => GameManager.OnPhaseChanged -= OnPhaseChanged;

        void Update()
        {
            if (_inCombat) return; // LLM disabled mid-combat

            if (Input.GetKeyDown(pushToTalkKey)) BeginRecording();
            if (Input.GetKeyUp(pushToTalkKey)) EndRecording();
        }

        void BeginRecording()
        {
            _isRecording = true;
            if (micIndicator) micIndicator.enabled = true;
            Microphone.Start(null, false, 10, 16000);
        }

        void EndRecording()
        {
            _isRecording = false;
            if (micIndicator) micIndicator.enabled = false;
            var clip = Microphone.End(null);
            // In production: send clip to Whisper STT → orchestration service
            // For now: trigger a stub response
            StartCoroutine(StubOrchestrationResponse());
        }

        IEnumerator StubOrchestrationResponse()
        {
            yield return new WaitForSeconds(0.3f); // simulate latency
            var responses = new[]
            {
                "Right then. Let's move.",
                "I've seen worse odds. Not by much.",
                "That's... interesting. Keep going.",
                "Something about this place feels off.",
                "Agreed. For once.",
            };
            ShowDialogue(
                _companion?.personality?.displayName ?? "Companion",
                responses[Random.Range(0, responses.Length)]
            );
        }

        public void ShowDialogue(string speaker, string line)
        {
            if (_fadeCoroutine != null) StopCoroutine(_fadeCoroutine);
            if (subtitlePanel) subtitlePanel.SetActive(true);
            if (speakerLabel) speakerLabel.text = speaker;
            if (subtitleText) subtitleText.text = line;
            _fadeCoroutine = StartCoroutine(FadeOutSubtitle());
        }

        IEnumerator FadeOutSubtitle()
        {
            yield return new WaitForSeconds(subtitleFadeDuration);
            if (subtitlePanel) subtitlePanel.SetActive(false);
        }

        void OnPhaseChanged(GamePhase phase)
        {
            _inCombat = phase == GamePhase.Combat;
        }
    }
}
