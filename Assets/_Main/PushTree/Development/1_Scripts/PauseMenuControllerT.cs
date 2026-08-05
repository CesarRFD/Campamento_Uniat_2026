using System.Collections.Generic;
using MoreMountains.Feedbacks;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace _Main.PushTree.Development.Scripts {
public class PauseMenuControllerT : MonoBehaviour
{
    [Header("Scene")]
    [SerializeField] private string mainMenuScene = "MainMenu";

    [Header("Panels")]
    [SerializeField] private GameObject pausePanel;
    [SerializeField] private GameObject settingsPanel;

    [Header("Settings UI")]
    [SerializeField] private Slider masterVolumeSlider;
    [SerializeField] private TMP_Dropdown resolutionDropdown;

    [Header("Pause Root")]
    [SerializeField] private GameObject pauseRoot;

    [Header("Pause Feedbacks")]
    [SerializeField] private MMF_Player openPauseFeedbacks;
    [SerializeField] private MMF_Player closePauseFeedbacks;

    [Header("Settings Animation")]
    [SerializeField] private CanvasGroup settingsCanvasGroup;
    [SerializeField] private MMF_Player openSettingsFeedbacks;
    [SerializeField] private MMF_Player closeSettingsFeedbacks;

    private bool isChangingPanel;
    private bool isTransitioning;

    private readonly List<Vector2Int> availableResolutions =
        new List<Vector2Int>();

    private const string MasterVolumeKey = "MasterVolume";

    private bool isPaused;

    private CursorLockMode previousCursorLockMode;
    private bool previousCursorVisible;

    private void Start()
    {
        Time.timeScale = 1f;

        pausePanel.SetActive(false);
        settingsPanel.SetActive(false);

        settingsCanvasGroup.alpha = 0f;
        settingsCanvasGroup.interactable = false;
        settingsCanvasGroup.blocksRaycasts = false;

        InitializeVolume();
        InitializeResolutions();
    }

    private void Update()
    {
        bool pauseKeyPressed =
            Input.GetKeyDown(KeyCode.Escape) ||
            Input.GetKeyDown(KeyCode.Tab);

        if (!pauseKeyPressed || isTransitioning)
            return;

        if (settingsPanel.activeSelf)
        {
            BackToPauseMenu();
        }
        else if (isPaused)
        {
            ResumeGame();
        }
        else
        {
            PauseGame();
        }
    }

    public void PauseGame()
    {
        if (isPaused || isTransitioning)
            return;

        isPaused = true;
        isTransitioning = true;

        previousCursorLockMode = Cursor.lockState;
        previousCursorVisible = Cursor.visible;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        pausePanel.SetActive(true);
        settingsPanel.SetActive(false);
        pauseRoot.SetActive(true);

        Time.timeScale = 0f;

        openPauseFeedbacks.PlayFeedbacks();
    }

    public void FinishOpeningPause()
    {
        isTransitioning = false;
    }

    public void ResumeGame()
    {
        if (!isPaused || isTransitioning)
            return;

        isTransitioning = true;

        closePauseFeedbacks.PlayFeedbacks();
    }

    public void FinishClosingPause()
    {
        pauseRoot.SetActive(false);

        isPaused = false;
        isTransitioning = false;

        Time.timeScale = 1f;

        Cursor.lockState = previousCursorLockMode;
        Cursor.visible = previousCursorVisible;
    }

    public void OpenSettings()
    {
        if (isChangingPanel)
            return;

        isChangingPanel = true;

        settingsPanel.SetActive(true);

        settingsCanvasGroup.alpha = 0f;
        settingsCanvasGroup.interactable = true;
        settingsCanvasGroup.blocksRaycasts = true;

        openSettingsFeedbacks.PlayFeedbacks();
    }

    public void FinishOpeningSettings()
    {
        isChangingPanel = false;
    }

    public void BackToPauseMenu()
    {
        if (isChangingPanel)
            return;

        isChangingPanel = true;

        settingsCanvasGroup.interactable = false;
        settingsCanvasGroup.blocksRaycasts = false;

        closeSettingsFeedbacks.PlayFeedbacks();
    }

    public void FinishClosingSettings()
    {
        settingsCanvasGroup.alpha = 0f;
        settingsPanel.SetActive(false);

        isChangingPanel = false;
    }

    public void ReturnToMainMenu()
    {
        Time.timeScale = 1f;
        SceneManager.LoadScene(mainMenuScene);
    }

    private void InitializeVolume()
    {
        float savedVolume =
            PlayerPrefs.GetFloat(MasterVolumeKey, 1f);

        AudioListener.volume = savedVolume;

        masterVolumeSlider.SetValueWithoutNotify(savedVolume);
        masterVolumeSlider.onValueChanged.AddListener(
        SetMasterVolume
        );
    }

    public void SetMasterVolume(float volume)
    {
        AudioListener.volume = volume;

        PlayerPrefs.SetFloat(MasterVolumeKey, volume);
        PlayerPrefs.Save();
    }

    private void InitializeResolutions()
    {
        availableResolutions.Clear();
        resolutionDropdown.ClearOptions();

        List<string> options = new List<string>();
        HashSet<string> addedResolutions = new HashSet<string>();

        int currentResolutionIndex = 0;

        foreach (Resolution resolution in Screen.resolutions)
        {
            string option =
                resolution.width + " x " + resolution.height;

            if (!addedResolutions.Add(option))
                continue;

            availableResolutions.Add(
            new Vector2Int(
            resolution.width,
            resolution.height
            )
            );

            options.Add(option);

            if (resolution.width == Screen.width &&
                resolution.height == Screen.height)
            {
                currentResolutionIndex =
                    availableResolutions.Count - 1;
            }
        }

        if (availableResolutions.Count == 0)
        {
            availableResolutions.Add(
            new Vector2Int(Screen.width, Screen.height)
            );

            options.Add(Screen.width + " x " + Screen.height);
            currentResolutionIndex = 0;
        }

        resolutionDropdown.AddOptions(options);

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

        Vector2Int selectedResolution =
            availableResolutions[resolutionIndex];

        Screen.SetResolution(
        selectedResolution.x,
        selectedResolution.y,
        Screen.fullScreenMode
        );
    }

    private void OnDestroy()
    {
        if (masterVolumeSlider != null)
        {
            masterVolumeSlider.onValueChanged.RemoveListener(
            SetMasterVolume
            );
        }

        if (resolutionDropdown != null)
        {
            resolutionDropdown.onValueChanged.RemoveListener(
            SetResolution
            );
        }

        Time.timeScale = 1f;
    }
}
}