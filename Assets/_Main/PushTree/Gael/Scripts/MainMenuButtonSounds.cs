using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class MainMenuButtonSounds : MonoBehaviour,
    IPointerEnterHandler,
    IPointerDownHandler
{
    [Header("Audio Clips")]
    [SerializeField] private AudioClip hoverSound;
    [SerializeField] private AudioClip clickSound;

    [Header("Volume")]
    [SerializeField, Range(0f, 1f)]
    private float hoverVolume = 1f;

    [SerializeField, Range(0f, 1f)]
    private float clickVolume = 1f;

    private static AudioSource sharedAudioSource;
    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();
        CreateAudioSourceIfNecessary();
    }

    private static void CreateAudioSourceIfNecessary()
    {
        if (sharedAudioSource != null)
            return;

        GameObject audioObject = new GameObject(
            "Persistent UI Audio"
        );

        DontDestroyOnLoad(audioObject);

        sharedAudioSource =
            audioObject.AddComponent<AudioSource>();

        sharedAudioSource.playOnAwake = false;
        sharedAudioSource.loop = false;
        sharedAudioSource.spatialBlend = 0f;
    }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (!button.interactable || hoverSound == null)
            return;

        CreateAudioSourceIfNecessary();

        sharedAudioSource.PlayOneShot(
            hoverSound,
            hoverVolume
        );
    }

    public void OnPointerDown(PointerEventData eventData)
    {
        if (eventData.button !=
            PointerEventData.InputButton.Left)
        {
            return;
        }

        if (!button.interactable || clickSound == null)
            return;

        CreateAudioSourceIfNecessary();

        sharedAudioSource.PlayOneShot(
            clickSound,
            clickVolume
        );
    }
}