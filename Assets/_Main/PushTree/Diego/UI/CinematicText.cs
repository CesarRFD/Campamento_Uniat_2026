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


    [Header("Continue Text")] [SerializeField] private TMP_Text continueText;
    [SerializeField] private string continueTextFormat = "< [{0}] >"; // {0} se reemplaza por SPACE o A
    [SerializeField] private string keyboardLabel = "SPACE";
    [SerializeField] private string controllerLabel = "A";


    [Header("Scene Load")]
    [SerializeField] private string nextSceneName;
    [SerializeField] private float finalFadeSpeed = 1f;


    private Coroutine typingCoroutine;
    private Coroutine changeCoroutine;

    private bool isTyping;
    private bool changingScene;

    private int currentFrame = 0;

    private InputDevice lastDevice = InputDevice.Keyboard;



    void Start() {
        blackScreen.color = new Color(0, 0, 0, 1);

        continueText.gameObject.SetActive(false);

        SetAlpha(textUI, 1f);
        SetAlpha(continueText, 0f);

        UpdateContinueLabel();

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

        continueText.gameObject.SetActive(false);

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
        UpdateContinueLabel();
    }

    void UpdateContinueLabel() {
        string label = lastDevice == InputDevice.Controller ? controllerLabel : keyboardLabel;
        continueText.text = string.Format(continueTextFormat, label);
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

            yield return new WaitForSeconds(letterDelay);
        }


        isTyping = false;

        UpdateContinueLabel();
        continueText.gameObject.SetActive(true);

        SetAlpha(continueText, 0f);

        yield return StartCoroutine(
        FadeText(continueText, 1f, textFadeDuration)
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

    void SetAlpha(TMP_Text text, float alpha) {
        Color c = text.color;
        c.a = alpha;
        text.color = c;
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



    void EndCinematic() {
        Debug.Log("Se acabó la cinemática");

        StartCoroutine(FinalFadeAndLoad());
    }

    IEnumerator FinalFadeAndLoad() {
        changingScene = true;

        // Desvanece los textos por si quedó alguno visible
        yield return StartCoroutine(FadeText(textUI, 0f, textFadeDuration));

        if (continueText.gameObject.activeSelf)
            yield return StartCoroutine(FadeText(continueText, 0f, textFadeDuration));

        continueText.gameObject.SetActive(false);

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