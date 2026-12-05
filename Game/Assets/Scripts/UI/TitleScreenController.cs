using ExpertParkmaster.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace ExpertParkmaster.UI
{
    /// <summary>
    /// Title page: startup logos, Start, Options (haptics PlayerPrefs), rotating testimonials.
    /// </summary>
    public class TitleScreenController : MonoBehaviour
    {
        [SerializeField] private StartupLogoSequence logoSequence;
        [SerializeField] private GameObject mainMenuRoot;
        [SerializeField] private GameObject optionsPanel;
        [SerializeField] private string vehicleSelectSceneName = SceneFlow.VehicleSelectScene;

        private OptionsMenuController optionsMenu;

        private void Awake()
        {
            if (mainMenuRoot != null)
            {
                mainMenuRoot.SetActive(false);
            }

            if (optionsPanel != null)
            {
                optionsPanel.SetActive(false);
            }

            optionsMenu = GetComponent<OptionsMenuController>() ?? gameObject.AddComponent<OptionsMenuController>();
            optionsMenu.Configure(optionsPanel);
        }

        private void Start()
        {
            if (logoSequence != null)
            {
                logoSequence.Play(ShowMainMenu);
            }
            else
            {
                ShowMainMenu();
            }
        }

        private void ShowMainMenu()
        {
            if (mainMenuRoot != null)
            {
                mainMenuRoot.SetActive(true);
            }
        }

        public void OnStartPressed()
        {
            SceneManager.LoadScene(vehicleSelectSceneName);
        }

        public void OnOptionsPressed()
        {
            optionsMenu ??= GetComponent<OptionsMenuController>() ?? gameObject.AddComponent<OptionsMenuController>();
            optionsMenu.Configure(optionsPanel);
            optionsMenu.ShowAndBuild();
        }

        public void OnOptionsClosePressed()
        {
            optionsMenu?.Hide();
            if (optionsPanel != null)
            {
                optionsPanel.SetActive(false);
            }
        }
    }
}