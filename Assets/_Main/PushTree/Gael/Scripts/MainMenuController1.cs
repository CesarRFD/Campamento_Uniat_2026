using UnityEngine;
using UnityEngine.SceneManagement;

public class MainMenuController1 : MonoBehaviour
{
    [SerializeField] private string mainMenuScene = "MainMenu";

    public void MainMenu1()
    {
        SceneManager.LoadScene(mainMenuScene);
    }
}