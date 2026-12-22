using UnityEngine;

namespace ProjectAffliction.MainMenu
{
    /// <summary>
    /// Coordinates navigation between the 6 Main Menu panels and toggles
    /// the 3D Character Preview Stage when Character Select is active.
    /// </summary>
    public class MainMenuManager : MonoBehaviour
    {
        [Header("Panels")]
        [SerializeField] private GameObject panelHome;
        [SerializeField] private GameObject panelCharacterSelect;
        [SerializeField] private GameObject panelMultiplayerLobby;
        [SerializeField] private GameObject panelShop;
        [SerializeField] private GameObject panelTopUp;
        [SerializeField] private GameObject panelSettings;

        [Header("3D Preview Stage")]
        [SerializeField] private GameObject characterPreviewStage;
        [SerializeField] private CharacterSelectController characterSelectController;
        [SerializeField] private ShopUIController shopUIController;

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;

            ShowHomePanel();
        }

        public void ShowHomePanel()
        {
            Debug.Log("[MainMenuManager] Navigating to Panel_Home.");
            SetActivePanel(panelHome, showPreviewStage: false);
        }

        public void ShowCharacterSelectPanel()
        {
            Debug.Log("[MainMenuManager] Navigating to Panel_CharacterSelect (Single Player).");
            SetActivePanel(panelCharacterSelect, showPreviewStage: true);

            if (characterSelectController != null)
            {
                characterSelectController.RefreshPreview();
            }
        }

        public void ShowMultiplayerLobbyPanel()
        {
            Debug.Log("[MainMenuManager] Navigating to Panel_MultiplayerLobby (Multiplayer).");
            SetActivePanel(panelMultiplayerLobby, showPreviewStage: false);
        }

        public void ShowShopPanel()
        {
            Debug.Log("[MainMenuManager] Navigating to Panel_Shop (Shops).");
            SetActivePanel(panelShop, showPreviewStage: false);

            if (shopUIController != null)
            {
                shopUIController.RefreshUI();
            }
        }

        public void ShowTopUpPanel()
        {
            Debug.Log("[MainMenuManager] Navigating to Panel_TopUp.");
            SetActivePanel(panelTopUp, showPreviewStage: false);

            if (shopUIController != null)
            {
                shopUIController.RefreshUI();
            }
        }

        public void ShowSettingsPanel()
        {
            Debug.Log("[MainMenuManager] Navigating to Panel_Settings (Settings).");
            SetActivePanel(panelSettings, showPreviewStage: false);
        }

        private void SetActivePanel(GameObject activePanel, bool showPreviewStage)
        {
            if (panelHome != null) panelHome.SetActive(panelHome == activePanel);
            if (panelCharacterSelect != null) panelCharacterSelect.SetActive(panelCharacterSelect == activePanel);
            if (panelMultiplayerLobby != null) panelMultiplayerLobby.SetActive(panelMultiplayerLobby == activePanel);
            if (panelShop != null) panelShop.SetActive(panelShop == activePanel);
            if (panelTopUp != null) panelTopUp.SetActive(panelTopUp == activePanel);
            if (panelSettings != null) panelSettings.SetActive(panelSettings == activePanel);

            if (characterPreviewStage != null)
            {
                characterPreviewStage.SetActive(showPreviewStage);
            }
        }
    }
}
