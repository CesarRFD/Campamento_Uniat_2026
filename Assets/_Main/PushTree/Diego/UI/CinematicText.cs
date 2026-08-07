namespace _Main.PushTree.Diego.UI {
using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;

public class CinematicText : MonoBehaviour {
    [System.Serializable]
    public class CinematicFrame {
        public Sprite image;

        [TextArea(2, 4)] public string message;
    }

    private enum InputDevice { Keyboard, Controller }


    [Header("References")] [SerializeField] private TMP_Text textUI;
    [SerializeField] private Image imageUI;
    [SerializeField] private Image blackScreen;


    [Header("Scenes")] [SerializeField] private CinematicFrame[] frames;


    [Header("Text")] [SerializeField] private float letterDelay = 0.05f;


    [Header("Control")] [SerializeField] private KeyCode continueKey = KeyCode.Space;
    [SerializeField] private KeyCode controllerContinueKey = KeyCode.JoystickButton0; // Botón A (Xbox)


    [Header("Fade")] [SerializeField] private float fadeSpeed = 2f;
    [SerializeField] private float textFadeDuration = 0.4f;


    [Header("Continue Icon")]
    [SerializeField] private Image continueImage;
    [SerializeField] private Sprite spaceSprite; // Icono de SPACE (teclado)
    [SerializeField] private Sprite aSprite;      // Icono de A (Xbox)
    [SerializeField] private Vector2 spaceSize = new Vector2(120f, 40f);
    [SerializeField] private Vector2 aSize = new Vector2(50f, 50f);
    [SerializeField] private float resizeDuration = 0.2f;


    [Header("Audio - Type Sfx")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip typeSfx;        // Sonido de "blip" por letra
    [SerializeField] [Range(0.1f, 2f)] private float typeSfxBasePitch = 1f;
    [SerializeField] [Range(0f, 0.3f)] private float typeSfxPitchVariance = 0.1f;
    [SerializeField] [Range(0f, 1f)] private float typeSfxVolume = 0.6f;
    [SerializeField] private bool skipTypeSfxOnSpaces = true;


    [Header("Audio - Continue Sfx")]
    [SerializeField] private AudioClip continueSfx;    // Sonido al presionar Space/A
    [SerializeField] [Range(0.1f, 2f)] private float continueSfxPitch = 1f;
    [SerializeField] [Range(0f, 1f)] private float continueSfxVolume = 1f;


    [Header("Scene Load")]
    [SerializeField] private string nextSceneName;
    [SerializeField] private float finalFadeSpeed = 1f;


    private Coroutine typingCoroutine;
    private Coroutine changeCoroutine;
    private Coroutine resizeCoroutine;

    private bool isTyping;
    private bool changingScene;

    private int currentFrame = 0;

    private InputDevice lastDevice = InputDevice.Keyboard;



    void Start() {
        blackScreen.color = new Color(0, 0, 0, 1);

        continueImage.gameObject.SetActive(false);

        SetAlpha(textUI, 1f);
        SetAlpha(continueImage, 0f);

        // Al arrancar, setea sprite y tamaño directo, sin animar
        continueImage.sprite = spaceSprite;
        continueImage.rectTransform.sizeDelta = spaceSize;

        ShowFrame();

        StartCoroutine(FadeBlack(0));
    }



    void Update() {
        DetectInputDevice();

        bool pressedContinue =
            Input.GetKeyDown(continueKey) ||
            Input.GetKeyDown(controllerContinueKey);

        if (!pressedContinue)
            return;

        // No deja avanzar mientras escribe
        if (isTyping || changingScene)
            return;

        PlayContinueSfx();

        continueImage.gameObject.SetActive(false);

        NextFrame();
    }



    void DetectInputDevice() {
        // Prioridad al mando: si se presiona el botón A, marcamos como Controller
        if (Input.GetKeyDown(controllerContinueKey)){
            SetDevice(InputDevice.Controller);
            return;
        }

        // Cualquier tecla de teclado (o mouse) que no sea joystick marca Keyboard
        if (Input.anyKeyDown && !Input.GetKeyDown(controllerContinueKey)){
            SetDevice(InputDevice.Keyboard);
        }
    }

    void SetDevice(InputDevice device) {
        if (lastDevice == device)
            return;

        lastDevice = device;
        UpdateContinueSprite();
    }

    void UpdateContinueSprite() {
        Sprite targetSprite = lastDevice == InputDevice.Controller ? aSprite : spaceSprite;
        Vector2 targetSize = lastDevice == InputDevice.Controller ? aSize : spaceSize;

        continueImage.sprite = targetSprite;

        if (resizeCoroutine != null)
            StopCoroutine(resizeCoroutine);

        resizeCoroutine = StartCoroutine(ResizeImage(continueImage.rectTransform, targetSize, resizeDuration));
    }

    IEnumerator ResizeImage(RectTransform rect, Vector2 targetSize, float duration) {
        Vector2 startSize = rect.sizeDelta;
        float t = 0f;

        while (t < duration){
            t += Time.deltaTime;

            rect.sizeDelta = Vector2.Lerp(startSize, targetSize, t / duration);

            yield return null;
        }

        rect.sizeDelta = targetSize;
    }



    void ShowFrame() {
        if (currentFrame >= frames.Length){
            EndCinematic();
            return;
        }


        imageUI.sprite = frames[currentFrame].image;


        if (typingCoroutine != null)
            StopCoroutine(typingCoroutine);


        typingCoroutine =
            StartCoroutine(TypeText(frames[currentFrame].message));
    }



    IEnumerator TypeText(string message) {
        isTyping = true;


        textUI.text = message;
        textUI.ForceMeshUpdate();


        int totalCharacters = textUI.textInfo.characterCount;

        textUI.maxVisibleCharacters = 0;


        for (int i = 0; i <= totalCharacters; i++){
            textUI.maxVisibleCharacters = i;

            // Sonido de "blip" por cada letra que aparece (i=0 es antes de la primera letra)
            if (i > 0 && i <= message.Length){
                char c = message[i - 1];

                bool isWhitespace = char.IsWhiteSpace(c);

                if (!(skipTypeSfxOnSpaces && isWhitespace)){
                    PlayTypeSfx();
                }
            }

            yield return new WaitForSeconds(letterDelay);
        }


        isTyping = false;

        continueImage.gameObject.SetActive(true);

        SetAlpha(continueImage, 0f);

        yield return StartCoroutine(
        FadeImage(continueImage, 1f, textFadeDuration)
        );
    }



    void NextFrame() {
        if (currentFrame >= frames.Length - 1){
            EndCinematic();
            return;
        }


        currentFrame++;


        if (changeCoroutine != null)
            StopCoroutine(changeCoroutine);


        changeCoroutine =
            StartCoroutine(ChangeFrame());
    }



    IEnumerator ChangeFrame() {
        changingScene = true;

        // Desvanecer texto e icono al mismo tiempo
        Coroutine textFade = StartCoroutine(FadeText(textUI, 0f, textFadeDuration));
        Coroutine iconFade = StartCoroutine(FadeImage(continueImage, 0f, textFadeDuration));

        yield return textFade;
        yield return iconFade;

        continueImage.gameObject.SetActive(false);

        // Ahora sí, tapa la imagen
        yield return StartCoroutine(FadeBlack(1));

        // Restaurar alpha para el siguiente mensaje
        SetAlpha(textUI, 1f);
        SetAlpha(continueImage, 0f);

        // Cambiar imagen y empezar el nuevo texto
        ShowFrame();

        // Mostrar la nueva imagen
        yield return StartCoroutine(FadeBlack(0));

        changingScene = false;
    }

    IEnumerator FadeText(TMP_Text text, float targetAlpha, float duration) {
        Color color = text.color;
        float startAlpha = color.a;
        float t = 0f;

        while (t < duration){
            t += Time.deltaTime;

            color.a = Mathf.Lerp(startAlpha, targetAlpha, t / duration);
            text.color = color;

            yield return null;
        }

        color.a = targetAlpha;
        text.color = color;
    }

    IEnumerator FadeImage(Image img, float targetAlpha, float duration) {
        Color color = img.color;
        float startAlpha = color.a;
        float t = 0f;

        while (t < duration){
            t += Time.deltaTime;

            color.a = Mathf.Lerp(startAlpha, targetAlpha, t / duration);
            img.color = color;

            yield return null;
        }

        color.a = targetAlpha;
        img.color = color;
    }

    void SetAlpha(TMP_Text text, float alpha) {
        Color c = text.color;
        c.a = alpha;
        text.color = c;
    }

    void SetAlpha(Image img, float alpha) {
        Color c = img.color;
        c.a = alpha;
        img.color = c;
    }

    IEnumerator FadeBlack(float targetAlpha) {
        float alpha = blackScreen.color.a;


        while (!Mathf.Approximately(alpha, targetAlpha)){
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



    void PlayTypeSfx() {
        if (audioSource == null || typeSfx == null)
            return;

        // Pitch base + variación aleatoria, estilo retro
        float pitch = typeSfxBasePitch + Random.Range(-typeSfxPitchVariance, typeSfxPitchVariance);

        audioSource.pitch = pitch;
        audioSource.PlayOneShot(typeSfx, typeSfxVolume);
        audioSource.pitch = 1f;
    }

    void PlayContinueSfx() {
        if (audioSource == null || continueSfx == null)
            return;

        audioSource.pitch = continueSfxPitch;
        audioSource.PlayOneShot(continueSfx, continueSfxVolume);
        audioSource.pitch = 1f;
    }



    void EndCinematic() {
        Debug.Log("Se acabó la cinemática");

        StartCoroutine(FinalFadeAndLoad());
    }

    IEnumerator FinalFadeAndLoad() {
        changingScene = true;

        // Desvanece el texto por si quedó visible
        yield return StartCoroutine(FadeText(textUI, 0f, textFadeDuration));

        if (continueImage.gameObject.activeSelf)
            yield return StartCoroutine(FadeImage(continueImage, 0f, textFadeDuration));

        continueImage.gameObject.SetActive(false);

        // Fade out final a negro
        yield return StartCoroutine(FadeBlackFinal(1));

        if (!string.IsNullOrEmpty(nextSceneName)){
            SceneManager.LoadScene(nextSceneName);
        } else {
            Debug.LogWarning("No se asignó un nextSceneName en el Inspector.");
        }
    }

    IEnumerator FadeBlackFinal(float targetAlpha) {
        float alpha = blackScreen.color.a;

        while (!Mathf.Approximately(alpha, targetAlpha)){
            alpha = Mathf.MoveTowards(
            alpha,
            targetAlpha,
            finalFadeSpeed * Time.deltaTime
            );

            blackScreen.color = new Color(0, 0, 0, alpha);

            yield return null;
        }
    }
}
}