using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenu : MonoBehaviour
{
    [Header("Scene Names")]
    [SerializeField] private string gameScene = "Game";
    [SerializeField] private string creditsScene = "Credits";
    [SerializeField] private string MainMenuScene = "MainMenu";

    private bool isLoadingScene;

    public void Play()
    {
        LoadScene(gameScene);
    }

    public void Credits()
    {
        LoadScene(creditsScene);
    }


    public void QuitGame()
    {
        Debug.Log("Saliendo del juego...");
        Application.Quit();
    }

    public void MainMenu1() // Es para créditos para volver al menú principal
    {
        LoadScene(MainMenuScene);
    }

    private void LoadScene(string sceneName)
    {
        if (isLoadingScene)
            return;

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("No hay escena especificada.");
            return;
        }

        isLoadingScene = true;
        SceneManager.LoadScene(sceneName);
    }
}