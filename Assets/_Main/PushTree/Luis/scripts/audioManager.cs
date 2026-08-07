using UnityEngine;

public class audioManager : MonoBehaviour
{

    [Header("---audio source--")]
    [SerializeField] AudioSource musicSource;


    [Header("---audio clip--")]
    public AudioClip background;


    private void Start()
    {
        musicSource.clip = background;
        musicSource.Play();
    }
}
