using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using TMPro;
using System.Collections;

public class LoadingScreen : MonoBehaviour
{
    public Slider progressBar;
    public TextMeshProUGUI tipText;

    [Header("Настройки загрузки")]
    public float fakeLoadingTime = 3f;

    [TextArea] public string[] tips;

    void Start()
    {
        if (tips != null && tips.Length > 0 && tipText != null)
            tipText.text = tips[Random.Range(0, tips.Length)];

        StartCoroutine(LoadAsyncScene());
    }

    IEnumerator LoadAsyncScene()
    {

        string sceneToLoad = PlayerPrefs.GetString("SceneToLoad", "MainMenuScene");

        AsyncOperation operation = SceneManager.LoadSceneAsync(sceneToLoad);
        operation.allowSceneActivation = false;

        yield return new WaitForSeconds(1f);

        float timer = 0f;
        while (timer < fakeLoadingTime)
        {
            timer += Time.deltaTime;
            float progress = Mathf.Clamp01(timer / fakeLoadingTime);

            if (progressBar != null)
                progressBar.value = progress;

            yield return null;
        }

        while (operation.progress < 0.9f)
        {
            yield return null;
        }

        operation.allowSceneActivation = true;
    }
}
