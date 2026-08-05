using UnityEngine;
using TMPro;
using System.Collections;
using UnityEngine.UI;

public class CinematicText : MonoBehaviour
{
    [System.Serializable]
    public class CinematicFrame
    {
        public Sprite image;

        [TextArea(2, 4)]
        public string message;
    }


    [Header("References")]
    [SerializeField] private TMP_Text textUI;
    [SerializeField] private Image imageUI;
    [SerializeField] private Image blackScreen;


    [Header("Scenes")]
    [SerializeField] private CinematicFrame[] frames;


    [Header("Text")]
    [SerializeField] private float letterDelay = 0.05f;


    [Header("Control")]
    [SerializeField] private KeyCode continueKey = KeyCode.Space;


    [Header("Fade")]
    [SerializeField] private float fadeSpeed = 2f;
    [SerializeField] private float textFadeDuration = 0.4f;

    [Header("Continue Text")]
    [SerializeField] private TMP_Text continueText;

    private Coroutine typingCoroutine;
    private Coroutine changeCoroutine;

    private bool isTyping;
    private bool changingScene;

    private int currentFrame = 0;



    void Start()
    {
        blackScreen.color = new Color(0, 0, 0, 1);

        continueText.gameObject.SetActive(false);

        SetAlpha(textUI, 1f);
        SetAlpha(continueText, 0f);

        ShowFrame();

        StartCoroutine(FadeBlack(0));
    }



    void Update()
    {
        if (!Input.GetKeyDown(continueKey))
            return;

        // No deja avanzar mientras escribe
        if (isTyping || changingScene)
            return;

        continueText.gameObject.SetActive(false);

        NextFrame();
    }



    void ShowFrame()
    {
        if (currentFrame >= frames.Length)
        {
            EndCinematic();
            return;
        }


        imageUI.sprite = frames[currentFrame].image;


        if (typingCoroutine != null)
            StopCoroutine(typingCoroutine);


        typingCoroutine =
            StartCoroutine(TypeText(frames[currentFrame].message));
    }



    IEnumerator TypeText(string message)
    {
        isTyping = true;


        textUI.text = message;
        textUI.ForceMeshUpdate();


        int totalCharacters = textUI.textInfo.characterCount;

        textUI.maxVisibleCharacters = 0;


        for (int i = 0; i <= totalCharacters; i++)
        {
            textUI.maxVisibleCharacters = i;

            yield return new WaitForSeconds(letterDelay);
        }


        isTyping = false;

        continueText.gameObject.SetActive(true);

        SetAlpha(continueText, 0f);

        yield return StartCoroutine(
            FadeText(continueText, 1f, textFadeDuration)
        );
    }



    void NextFrame()
    {
        if (currentFrame >= frames.Length - 1)
        {
            EndCinematic();
            return;
        }


        currentFrame++;


        if (changeCoroutine != null)
            StopCoroutine(changeCoroutine);


        changeCoroutine =
            StartCoroutine(ChangeFrame());
    }



    IEnumerator ChangeFrame()
{
    changingScene = true;

    // Desvanecer ambos textos al mismo tiempo
    Coroutine textFade = StartCoroutine(FadeText(textUI, 0f, textFadeDuration));
    Coroutine continueFade = StartCoroutine(FadeText(continueText, 0f, textFadeDuration));

    yield return textFade;
    yield return continueFade;

    continueText.gameObject.SetActive(false);

    // Ahora sí, tapa la imagen
    yield return StartCoroutine(FadeBlack(1));

    // Restaurar alpha para el siguiente mensaje
    SetAlpha(textUI, 1f);
    SetAlpha(continueText, 0f);

    // Cambiar imagen y empezar el nuevo texto
    ShowFrame();

    // Mostrar la nueva imagen
    yield return StartCoroutine(FadeBlack(0));

    changingScene = false;
}

    IEnumerator FadeText(TMP_Text text, float targetAlpha, float duration)
    {
        Color color = text.color;
        float startAlpha = color.a;
        float t = 0f;

        while (t < duration)
        {
            t += Time.deltaTime;

            color.a = Mathf.Lerp(startAlpha, targetAlpha, t / duration);
            text.color = color;

            yield return null;
        }

        color.a = targetAlpha;
        text.color = color;
    }

    void SetAlpha(TMP_Text text, float alpha)
    {
        Color c = text.color;
        c.a = alpha;
        text.color = c;
    }
    IEnumerator FadeBlack(float targetAlpha)
    {
        float alpha = blackScreen.color.a;


        while (!Mathf.Approximately(alpha, targetAlpha))
        {
            alpha = Mathf.MoveTowards(
                alpha,
                targetAlpha,
                fadeSpeed * Time.deltaTime
            );


            blackScreen.color =
                new Color(0, 0, 0, alpha);


            yield return null;
        }
    }



    void EndCinematic()
    {
        Debug.Log("Se acabó la cinemática");
    }
}