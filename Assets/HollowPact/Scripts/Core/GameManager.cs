using System;
using UnityEngine;
using UnityEngine.SceneManagement;
using HollowPact.Companion;
using HollowPact.Quest;
using HollowPact.UI;
using HollowPact.Save;

namespace HollowPact.Core
{
    /// <summary>
    /// Singleton game manager — owns phase transitions and top-level state.
    /// </summary>
    public class GameManager : MonoBehaviour
    {
        public static GameManager Instance { get; private set; }

        [Header("References")]
        public CompanionController companion;
        public QuestManager questManager;
        public HUDManager hud;

        [Header("State")]
        [SerializeField] CampaignState _campaign = new CampaignState();
        public CampaignState Campaign => _campaign;
        public GamePhase currentPhase = GamePhase.Hub;

        public static event Action<GamePhase> OnPhaseChanged;

        void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }

        void Start()
        {
            _campaign.sessionNumber++;
            Debug.Log($"[HollowPact] Session {_campaign.sessionNumber} started. Act {_campaign.act}.");
        }

        public void SetPhase(GamePhase newPhase)
        {
            if (currentPhase == newPhase) return;
            currentPhase = newPhase;
            OnPhaseChanged?.Invoke(newPhase);
            Debug.Log($"[HollowPact] Phase -> {newPhase}");
        }

        public void LoadZone(string sceneName)
        {
            SetPhase(GamePhase.Quest);
            SceneManager.LoadScene(sceneName);
        }

        public void ReturnToHub()
        {
            SetPhase(GamePhase.Hub);
            SceneManager.LoadScene("HubScene");
        }

        public void TriggerBetrayalScene(string companionId)
        {
            SetPhase(GamePhase.Betrayal);
            hud?.ShowBetrayalBanner(companionId);
        }

        // ── Campaign lifecycle ───────────────────────────────────────────────
        public void StartNewCampaign()
        {
            _campaign = new CampaignState
            {
                campaignId    = Guid.NewGuid().ToString(),
                playerName    = "Wanderer",
                act           = 1,
                sessionNumber = 0,
            };
            SetPhase(GamePhase.Hub);
            SceneManager.LoadScene("HubScene");
        }

        public void LoadSavedCampaign()
        {
            var data = SaveSystem.LoadLatest();
            if (data == null) { StartNewCampaign(); return; }
            _campaign = new CampaignState
            {
                campaignId    = data.campaignId,
                playerName    = data.playerName,
                act           = data.act,
                sessionNumber = data.sessionNumber,
                currentZone   = data.currentZone,
                playtimeHours = data.playtimeHours,
            };
            SetPhase(GamePhase.Hub);
            SceneManager.LoadScene("HubScene");
        }

        public void SaveGame()
        {
            var data = SaveSystem.BuildFromCurrentState();
            SaveSystem.Save(data);
        }
    }
}
