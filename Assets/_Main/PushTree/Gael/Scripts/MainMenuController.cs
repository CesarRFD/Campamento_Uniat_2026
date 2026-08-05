using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using MoreMountains.Feedbacks;
using System.Collections;
using MoreMountains.Feedbacks;


public class MainMenuController : MonoBehaviour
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

    [Header("Main Menu Animation")]
    [SerializeField] private MMF_Player openMainMenuFeedbacks;
    [SerializeField] private CanvasGroup playButtonCanvasGroup;
    [SerializeField] private CanvasGroup creditsButtonCanvasGroup;
    [SerializeField] private CanvasGroup settingsButtonCanvasGroup;
    [SerializeField] private CanvasGroup quitButtonCanvasGroup;

    [Header("Loading Screen")]
    [SerializeField] private GameObject loadingPanel;
    [SerializeField] private CanvasGroup loadingCanvasGroup;
    [SerializeField] private MMF_Player openLoadingFeedbacks;

    [SerializeField, Min(0f)]
    private float minimumLoadingTime = 0.75f;

    private bool isLoading;

    private bool isAnimatingMainMenu;

    private readonly List<Resolution> availableResolutions =    
        new List<Resolution>();

    private bool isLoadingScene;

    private const string MasterVolumeKey = "MasterVolume";

    private void Awake()
    {
        Time.timeScale = 1f;

        if (loadingPanel != null)
        {
            loadingPanel.SetActive(false);
        }

        if (loadingCanvasGroup != null)
        {
            loadingCanvasGroup.alpha = 0f;
            loadingCanvasGroup.interactable = false;
            loadingCanvasGroup.blocksRaycasts = false;
        }
    }

    private void Start()
    {
        Time.timeScale = 1f;

        ShowMainMenu();
        InitializeVolume();
        InitializeResolutions();

        PlayMainMenuAnimation();
    }

    private void PlayMainMenuAnimation()
    {
        isAnimatingMainMenu = true;

        PrepareButtonForAnimation(playButtonCanvasGroup);
        PrepareButtonForAnimation(creditsButtonCanvasGroup);
        PrepareButtonForAnimation(settingsButtonCanvasGroup);
        PrepareButtonForAnimation(quitButtonCanvasGroup);

        openMainMenuFeedbacks.PlayFeedbacks();
    }

    private void PrepareButtonForAnimation(CanvasGroup buttonCanvasGroup)
    {
        if (buttonCanvasGroup == null)
            return;

        buttonCanvasGroup.alpha = 0f;
        buttonCanvasGroup.interactable = false;
        buttonCanvasGroup.blocksRaycasts = false;
    }

    public void FinishOpeningMainMenu()
    {
        EnableButton(playButtonCanvasGroup);
        EnableButton(creditsButtonCanvasGroup);
        EnableButton(settingsButtonCanvasGroup);
        EnableButton(quitButtonCanvasGroup);

        isAnimatingMainMenu = false;
    }

    private void EnableButton(CanvasGroup buttonCanvasGroup)
    {
        if (buttonCanvasGroup == null)
            return;

        buttonCanvasGroup.alpha = 1f;
        buttonCanvasGroup.interactable = true;
        buttonCanvasGroup.blocksRaycasts = true;
    }

    public void Play()
    {
        if (isAnimatingMainMenu || isLoading)
            return;

        StartCoroutine(LoadGameScene());
    }

    public void Credits()
    {
        if (isAnimatingMainMenu)
            return;

        LoadScene(creditsScene);
    }

    public void MainMenu1() // Es para créditos para volver al menú principal
    {
        LoadScene(MainMenuScene);
    }

    public void OpenSettings()
    {
        if (isAnimatingMainMenu)
            return;

        mainMenuPanel.SetActive(false);
        settingsPanel.SetActive(true);
    }

    public void BackToMainMenu()
    {
        settingsPanel.SetActive(false);
        mainMenuPanel.SetActive(true);

        PlayMainMenuAnimation();
    }

    public void QuitGame()
    {
        if (isAnimatingMainMenu)
            return;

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

        private IEnumerator LoadGameScene()
    {
        isLoading = true;

        loadingCanvasGroup.alpha = 0f;
        loadingCanvasGroup.interactable = false;
        loadingCanvasGroup.blocksRaycasts = true;

        loadingPanel.SetActive(true);

        if (openLoadingFeedbacks != null)
        {
            openLoadingFeedbacks.PlayFeedbacks();
        }

        AsyncOperation loadingOperation =
            SceneManager.LoadSceneAsync(gameScene);

        loadingOperation.allowSceneActivation = false;

        float elapsedTime = 0f;

        while (loadingOperation.progress < 0.9f ||
            elapsedTime < minimumLoadingTime)
        {
            elapsedTime += Time.unscaledDeltaTime;
            yield return null;
        }

        loadingOperation.allowSceneActivation = true;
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