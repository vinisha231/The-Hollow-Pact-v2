using UnityEngine;
using UnityEngine.UI;
using TMPro;
using HollowPact.Core;

namespace HollowPact.UI
{
    /// <summary>
    /// Main menu screen – New Game, Continue, Settings, Quit.
    /// Wired up in the MainMenu scene via the Inspector.
    /// </summary>
    public class MainMenuUI : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] CanvasGroup mainPanel;
        [SerializeField] CanvasGroup settingsPanel;

        [Header("Buttons")]
        [SerializeField] Button newGameButton;
        [SerializeField] Button continueButton;
        [SerializeField] Button settingsButton;
        [SerializeField] Button quitButton;
        [SerializeField] Button settingsBackButton;

        [Header("Version")]
        [SerializeField] TextMeshProUGUI versionLabel;

        void Awake()
        {
            if (versionLabel) versionLabel.text = $"v{Application.version}";
            newGameButton   ?.onClick.AddListener(OnNewGame);
            continueButton  ?.onClick.AddListener(OnContinue);
            settingsButton  ?.onClick.AddListener(OnSettings);
            quitButton      ?.onClick.AddListener(OnQuit);
            settingsBackButton?.onClick.AddListener(OnSettingsBack);

            // Grey out Continue if no save exists
            if (continueButton)
                continueButton.interactable = Save.SaveSystem.HasSave();

            ShowMain();
        }

        void OnNewGame()
        {
            GameManager.Instance?.StartNewCampaign();
        }

        void OnContinue()
        {
            GameManager.Instance?.LoadSavedCampaign();
        }

        void OnSettings()
        {
            SetPanel(mainPanel, false);
            SetPanel(settingsPanel, true);
        }

        void OnSettingsBack()
        {
            SetPanel(settingsPanel, false);
            SetPanel(mainPanel, true);
        }

        void OnQuit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        void ShowMain()
        {
            SetPanel(mainPanel, true);
            SetPanel(settingsPanel, false);
        }

        static void SetPanel(CanvasGroup cg, bool visible)
        {
            if (cg == null) return;
            cg.alpha          = visible ? 1f : 0f;
            cg.interactable   = visible;
            cg.blocksRaycasts = visible;
        }
    }
}
