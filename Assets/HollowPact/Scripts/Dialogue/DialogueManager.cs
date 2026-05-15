using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using UnityEngine.UI;
using HollowPact.Companion;
using HollowPact.Core;
using HollowPact.Audio;

namespace HollowPact.Dialogue
{
    /// <summary>
    /// Episode-style choice dialogue system.
    ///
    /// Flow:
    ///   1. Call BeginConversation(DialogueConversation) from any trigger.
    ///   2. Manager shows the companion's line and up to 4 choice buttons.
    ///   3. Player clicks a button → trust delta applied, next node loaded.
    ///   4. Conversation ends when a node has no next node (or no choices + autoAdvance).
    ///
    /// No API key needed — all content lives in DialogueNode ScriptableObjects.
    /// </summary>
    public class DialogueManager : MonoBehaviour
    {
        public static DialogueManager Instance { get; private set; }

        // ── Inspector ────────────────────────────────────────────────────────
        [Header("Dialogue Panel")]
        [SerializeField] CanvasGroup   dialoguePanel;
        [SerializeField] TextMeshProUGUI companionLineText;
        [SerializeField] TextMeshProUGUI companionNameText;
        [SerializeField] Image          companionPortrait;
        [SerializeField] float          panelFadeDuration = 0.25f;
        [SerializeField] float          textRevealSpeed   = 30f;    // chars / second

        [Header("Choice Buttons (assign 4 in Inspector)")]
        [SerializeField] Button[]            choiceButtons;
        [SerializeField] TextMeshProUGUI[]   choiceTexts;
        [SerializeField] Image[]             choiceHighlights;  // optional tint on hover

        [Header("Trust Reaction")]
        [SerializeField] Color trustUpColor   = new Color(0.3f, 0.9f, 0.4f);
        [SerializeField] Color trustDownColor = new Color(0.9f, 0.3f, 0.3f);
        [SerializeField] Color neutralColor   = Color.white;
        [SerializeField] CanvasGroup trustFeedbackGroup;
        [SerializeField] TextMeshProUGUI trustFeedbackText;

        [Header("Companion Expressions")]
        [SerializeField] Sprite neutralSprite;
        [SerializeField] Sprite happySprite;
        [SerializeField] Sprite suspiciousSprite;
        [SerializeField] Sprite angrySprite;
        [SerializeField] Sprite hurtSprite;
        [SerializeField] Sprite gratefulSprite;
        [SerializeField] Sprite guardedSprite;

        // ── Events ───────────────────────────────────────────────────────────
        public static event Action<DialogueChoice>    OnChoiceMade;
        public static event Action<DialogueConversation> OnConversationEnded;

        // ── State ────────────────────────────────────────────────────────────
        public  bool IsOpen { get; private set; }

        DialogueNode        _currentNode;
        DialogueConversation _currentConversation;
        CompanionController  _companion;
        TrustSystem          _trust;
        BarkPlayer           _bark;
        Coroutine            _revealCoroutine;
        bool                 _skipReveal;

        // ── Unity lifecycle ──────────────────────────────────────────────────
        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;

            // Start with panel hidden
            if (dialoguePanel) { dialoguePanel.alpha = 0f; dialoguePanel.blocksRaycasts = false; }
            HideAllChoices();
        }

        void OnEnable()  => GameManager.OnPhaseChanged += OnPhaseChanged;
        void OnDisable() => GameManager.OnPhaseChanged -= OnPhaseChanged;

        void Update()
        {
            // Click or Space skips text reveal mid-animation
            if (IsOpen && _revealCoroutine != null)
            {
                if (Input.GetMouseButtonDown(0) || Input.GetKeyDown(KeyCode.Space))
                    _skipReveal = true;
            }
        }

        // ── Public API ────────────────────────────────────────────────────────
        public void BeginConversation(DialogueConversation conversation)
        {
            if (IsOpen) return;
            if (conversation?.entryNode == null)
            {
                Debug.LogWarning("[DialogueManager] Conversation has no entry node.");
                return;
            }

            // Cache companion references
            _companion = TrustSystem.ActiveInstance?.GetComponent<CompanionController>()
                      ?? FindAnyObjectByType<CompanionController>();
            _trust = TrustSystem.ActiveInstance;
            _bark  = _companion?.GetComponent<BarkPlayer>();

            // Trust gate check
            int trust = _trust?.TrustValue ?? 50;
            if (!conversation.IsAvailable(trust))
            {
                Debug.Log($"[DialogueManager] Conversation '{conversation.conversationId}' gated by trust ({trust}).");
                return;
            }

            _currentConversation = conversation;
            conversation.HasPlayed = true;

            GameManager.Instance?.SetPhase(GamePhase.Dialogue);
            StartCoroutine(OpenPanelThenShow(conversation.entryNode));
        }

        /// <summary>Show a one-off node without a full conversation wrapper.</summary>
        public void ShowNode(DialogueNode node)
        {
            if (IsOpen) return;
            _currentConversation = null;
            GameManager.Instance?.SetPhase(GamePhase.Dialogue);
            StartCoroutine(OpenPanelThenShow(node));
        }

        // ── Core flow ─────────────────────────────────────────────────────────
        IEnumerator OpenPanelThenShow(DialogueNode node)
        {
            IsOpen = true;
            yield return StartCoroutine(FadePanel(0f, 1f));
            ShowDialogueNode(node);
        }

        void ShowDialogueNode(DialogueNode node)
        {
            if (node == null) { StartCoroutine(ClosePanel()); return; }
            _currentNode = node;

            // Portrait + name
            SetExpression(node.expression);
            if (companionNameText)
                companionNameText.text = _companion?.personality?.displayName
                                       ?? _trust?.CompanionId ?? "???";

            // Reveal companion line char-by-char
            if (_revealCoroutine != null) StopCoroutine(_revealCoroutine);
            _skipReveal = false;
            _revealCoroutine = StartCoroutine(RevealText(node.companionLine, ShowChoices));
        }

        IEnumerator RevealText(string fullText, Action onComplete)
        {
            if (companionLineText) companionLineText.text = "";
            int index = 0;
            float charTime = 1f / Mathf.Max(1f, textRevealSpeed);

            while (index < fullText.Length)
            {
                if (_skipReveal) { index = fullText.Length; break; }
                index++;
                if (companionLineText) companionLineText.text = fullText[..index];
                yield return new WaitForSeconds(charTime);
            }

            if (companionLineText) companionLineText.text = fullText;
            _revealCoroutine = null;
            onComplete?.Invoke();
        }

        void ShowChoices()
        {
            HideAllChoices();

            if (_currentNode.choices == null || _currentNode.choices.Length == 0)
            {
                // Auto-advance
                if (_currentNode.autoAdvance)
                    StartCoroutine(AutoAdvance(_currentNode.autoAdvanceDelay, _currentNode.autoNextNode));
                else
                    StartCoroutine(ClosePanel());
                return;
            }

            int count = Mathf.Min(_currentNode.choices.Length, choiceButtons.Length);
            for (int i = 0; i < count; i++)
            {
                int idx = i;                          // capture for lambda
                var choice = _currentNode.choices[i];

                if (i < choiceButtons.Length && choiceButtons[i] != null)
                {
                    choiceButtons[i].gameObject.SetActive(true);
                    choiceButtons[i].onClick.RemoveAllListeners();
                    choiceButtons[i].onClick.AddListener(() => OnChoiceSelected(choice));
                }
                if (i < choiceTexts.Length && choiceTexts[i] != null)
                    choiceTexts[i].text = choice.choiceText;

                // Colour-hint trust direction
                if (i < choiceHighlights.Length && choiceHighlights[i] != null)
                {
                    choiceHighlights[i].color = choice.trustDelta > 0  ? trustUpColor
                                              : choice.trustDelta < 0  ? trustDownColor
                                              : neutralColor;
                }
            }
        }

        void OnChoiceSelected(DialogueChoice choice)
        {
            HideAllChoices();
            OnChoiceMade?.Invoke(choice);

            // Apply trust change
            if (_trust != null)
            {
                if (!string.IsNullOrEmpty(choice.trustEventTag))
                    _trust.RecordEvent(choice.trustEventTag);
                else if (choice.trustDelta != 0)
                    _trust.RecordEvent("__direct__", choice.trustDelta);
            }

            // Trust feedback flash
            StartCoroutine(ShowTrustFeedback(choice.trustDelta));

            // Companion reaction bark
            if (_bark != null)
                PlayReactionBark(choice.companionReaction);

            // Advance to next node
            StartCoroutine(WaitThenAdvance(0.6f, choice.nextNode));
        }

        IEnumerator WaitThenAdvance(float delay, DialogueNode next)
        {
            yield return new WaitForSeconds(delay);
            if (next != null)
                ShowDialogueNode(next);
            else
                StartCoroutine(ClosePanel());
        }

        IEnumerator AutoAdvance(float delay, DialogueNode next)
        {
            yield return new WaitForSeconds(delay);
            if (next != null)
                ShowDialogueNode(next);
            else
                StartCoroutine(ClosePanel());
        }

        IEnumerator ClosePanel()
        {
            yield return StartCoroutine(FadePanel(1f, 0f));
            IsOpen = false;
            OnConversationEnded?.Invoke(_currentConversation);
            _currentConversation = null;
            _currentNode = null;
            if (GameManager.Instance?.currentPhase == GamePhase.Dialogue)
                GameManager.Instance.SetPhase(GamePhase.Hub);
        }

        // ── Trust feedback ────────────────────────────────────────────────────
        IEnumerator ShowTrustFeedback(int delta)
        {
            if (trustFeedbackGroup == null || trustFeedbackText == null) yield break;
            trustFeedbackText.text  = delta > 0 ? $"+{delta} trust" : delta < 0 ? $"{delta} trust" : "";
            trustFeedbackText.color = delta > 0 ? trustUpColor : delta < 0 ? trustDownColor : neutralColor;
            trustFeedbackGroup.alpha = 1f;
            yield return new WaitForSeconds(1.2f);
            float t = 0f;
            while (t < 0.4f) { t += Time.deltaTime; trustFeedbackGroup.alpha = 1f - t / 0.4f; yield return null; }
            trustFeedbackGroup.alpha = 0f;
        }

        // ── Expression portraits ──────────────────────────────────────────────
        void SetExpression(CompanionExpression expr)
        {
            if (companionPortrait == null) return;
            Sprite s = expr switch
            {
                CompanionExpression.Happy      => happySprite,
                CompanionExpression.Suspicious => suspiciousSprite,
                CompanionExpression.Angry      => angrySprite,
                CompanionExpression.Hurt       => hurtSprite,
                CompanionExpression.Grateful   => gratefulSprite,
                CompanionExpression.Guarded    => guardedSprite,
                _                              => neutralSprite,
            };
            if (s != null) companionPortrait.sprite = s;

            // Fallback to personality portrait asset
            if (s == null && _companion?.personality?.Portrait != null)
                companionPortrait.sprite = _companion.personality.Portrait;
        }

        // ── Reaction barks ────────────────────────────────────────────────────
        void PlayReactionBark(CompanionReaction reaction)
        {
            if (_bark == null) return;
            var barkType = reaction switch
            {
                CompanionReaction.Pleased    => BarkPlayer.BarkType.Victory,
                CompanionReaction.Displeased => BarkPlayer.BarkType.LowTrust,
                CompanionReaction.Warm       => BarkPlayer.BarkType.Greet,
                CompanionReaction.Withdrawn  => BarkPlayer.BarkType.Idle,
                _ => (BarkPlayer.BarkType?)null,
            };
            if (barkType.HasValue) _bark.PlayBark(barkType.Value);
        }

        // ── Helpers ───────────────────────────────────────────────────────────
        void HideAllChoices()
        {
            if (choiceButtons == null) return;
            foreach (var btn in choiceButtons)
                if (btn != null) btn.gameObject.SetActive(false);
        }

        IEnumerator FadePanel(float from, float to)
        {
            if (dialoguePanel == null) yield break;
            float t = 0f;
            dialoguePanel.alpha = from;
            dialoguePanel.blocksRaycasts = true;
            while (t < panelFadeDuration)
            {
                t += Time.deltaTime;
                dialoguePanel.alpha = Mathf.Lerp(from, to, t / panelFadeDuration);
                yield return null;
            }
            dialoguePanel.alpha = to;
            dialoguePanel.blocksRaycasts = to > 0.5f;
        }

        void OnPhaseChanged(GamePhase phase)
        {
            // If phase exits Dialogue externally (e.g., combat starts), close panel immediately
            if (IsOpen && phase != GamePhase.Dialogue)
            {
                StopAllCoroutines();
                HideAllChoices();
                if (dialoguePanel) { dialoguePanel.alpha = 0f; dialoguePanel.blocksRaycasts = false; }
                IsOpen = false;
            }
        }
    }
}
