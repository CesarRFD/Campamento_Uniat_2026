using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace _Main.PushTree.Development.Scripts {
public class MainMenuControllerT : MonoBehaviour
{
    [Header("Scene Names")]
    [SerializeField] private string gameScene = "Game";
    [SerializeField] private string creditsScene = "Credits";
    [SerializeField] private string MainMenuScene = "MainMenu";


    [Header("Menu Panels")]
    [SerializeField] private GameObject mainMenuPanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Settings UI")]
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private TMP_Dropdown resolutionDropdown;

    private readonly List<Resolution> availableResolutions =
        new List<Resolution>();

    private bool isLoadingScene;

    private const string MasterVolumeKey = "MasterVolume";

    private void Start()
    {
        ShowMainMenu();
        InitializeVolume();
        InitializeResolutions();
    }

    public void Play()
    {
        LoadScene(gameScene);
    }

    public void Credits()
    {
        LoadScene(creditsScene);
    }

    public void MainMenu1() // Es para créditos para volver al menú principal
    {
        LoadScene(MainMenuScene);
    }

    public void OpenSettings()
    {
        mainMenuPanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    public void BackToMainMenu()
    {
        settingsPanel.SetActive(false);
        mainMenuPanel.SetActive(true);
    }

    public void QuitGame()
    {
        Debug.Log("Quitting game...");
        Application.Quit();
    }

    private void ShowMainMenu()
    {
        mainMenuPanel.SetActive(true);
        settingsPanel.SetActive(false);
    }

    private void InitializeVolume()
    {
        float savedVolume = PlayerPrefs.GetFloat(MasterVolumeKey, 1f);

        AudioListener.volume = savedVolume;

        masterVolumeSlider.SetValueWithoutNotify(savedVolume);
        masterVolumeSlider.onValueChanged.AddListener(SetMasterVolume);
    }

    public void SetMasterVolume(float volume)
    {
        AudioListener.volume = volume;

        PlayerPrefs.SetFloat(MasterVolumeKey, volume);
        PlayerPrefs.Save();
    }

    private void InitializeResolutions()
    {
        resolutionDropdown.ClearOptions();
        availableResolutions.Clear();

        List<string> resolutionOptions = new List<string>();
        HashSet<string> addedResolutions = new HashSet<string>();

        Resolution[] resolutions = Screen.resolutions;
        int currentResolutionIndex = 0;

        foreach (Resolution resolution in resolutions)
        {
            string resolutionName =
                resolution.width + " x " + resolution.height;

            if (!addedResolutions.Add(resolutionName))
                continue;

            availableResolutions.Add(resolution);
            resolutionOptions.Add(resolutionName);

            if (resolution.width == Screen.width &&
                resolution.height == Screen.height)
            {
                currentResolutionIndex =
                    availableResolutions.Count - 1;
            }
        }

        if (availableResolutions.Count == 0)
        {
            Resolution currentResolution = new Resolution
            {
                width = Screen.width,
                height = Screen.height
            };

            availableResolutions.Add(currentResolution);
            resolutionOptions.Add(
            Screen.width + " x " + Screen.height
            );

            currentResolutionIndex = 0;
        }

        resolutionDropdown.AddOptions(resolutionOptions);
        resolutionDropdown.SetValueWithoutNotify(
        currentResolutionIndex
        );
        resolutionDropdown.RefreshShownValue();

        resolutionDropdown.onValueChanged.AddListener(
        SetResolution
        );
    }

    public void SetResolution(int resolutionIndex)
    {
        if (resolutionIndex < 0 ||
            resolutionIndex >= availableResolutions.Count)
        {
            Debug.LogWarning("Resolucion invalidad");
            return;
        }

        Resolution selectedResolution =
            availableResolutions[resolutionIndex];

        Screen.SetResolution(
        selectedResolution.width,
        selectedResolution.height,
        Screen.fullScreenMode
        );
    }

    private void LoadScene(string sceneName)
    {
        if (isLoadingScene)
            return;

        if (string.IsNullOrWhiteSpace(sceneName))
        {
            Debug.LogError("Escena no especificada");
            return;
        }

        isLoadingScene = true;
        SceneManager.LoadScene(sceneName);
    }
}
}