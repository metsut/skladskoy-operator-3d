using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class MainMenu : MonoBehaviour
{
    [Header("Панели UI")]
    public GameObject mainMenuPanel;
    public GameObject settingsPanel;

    [Header("Кнопки")]
    public Button continueButton;

    void Start()
    {
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);

        if (settingsPanel != null && settingsPanel != mainMenuPanel)
        {
            settingsPanel.SetActive(false);
        }

        bool hasSave = PlayerPrefs.HasKey("LastMission");
        if (continueButton != null)
            continueButton.interactable = hasSave;
    }

    public void OnPlayClicked()
    {

        SceneManager.LoadScene("GameScene");
    }

    public void OnContinueClicked()
    {
        Debug.Log("Загрузка сохранения...");
        SceneManager.LoadScene("GameScene");
    }

    public void OnSettingsClicked()
    {
        Debug.Log("Настройки пока не готовы!");
    }

    public void OnQuitClicked()
    {
        Application.Quit();
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#endif
    }

    public void OnBackToMenuClicked()
    {
        if (settingsPanel != null) settingsPanel.SetActive(false);
        if (mainMenuPanel != null) mainMenuPanel.SetActive(true);
    }
}
