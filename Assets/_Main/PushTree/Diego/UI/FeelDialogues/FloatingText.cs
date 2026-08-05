using TMPro;
using UnityEngine;
using MoreMountains.Feedbacks;
using System.Collections;

public class FloatingText : MonoBehaviour
{
    [SerializeField] private TMP_Text text;
    [SerializeField] private MMF_Player feedbacks;

    [Header("Typing")]
    [SerializeField] private float typingSpeed = 0.05f;

    public Coroutine typingCoroutine;


    public void Show(string message)
    {
        if (typingCoroutine != null)
        {
            StopCoroutine(typingCoroutine);
            typingCoroutine = null;
        }

        StopAllCoroutines();

        feedbacks.StopFeedbacks();
        feedbacks.PlayFeedbacks();

        typingCoroutine = StartCoroutine(TypeText(message));
    }


    private IEnumerator TypeText(string message)
    {
        text.text = "";

        foreach (char letter in message)
        {
            text.text += letter;

            yield return new WaitForSeconds(typingSpeed);
        }

        typingCoroutine = null;
    }
}