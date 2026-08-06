using System.Collections;
using UnityEngine;

public class FadePanelOnTrigger : MonoBehaviour
{
    [Header("Referencias")]
    [SerializeField] private CanvasGroup panel;
    [SerializeField] private Transform destino;

    [Header("Configuración")]
    [SerializeField] private float fadeDuration = 1f;
    [SerializeField] private float tiempoPantallaNegra = 0.5f;

    private bool activado;

    private void Start()
    {
        panel.alpha = 0f;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (activado) return;

        if (other.CompareTag("Player"))
        {
            activado = true;
            StartCoroutine(FadeAndTeleport(other.GetComponent<Rigidbody>()));
        }
    }

    private IEnumerator FadeAndTeleport(Rigidbody rb)
    {
        if (rb == null)
        {
            Debug.LogError("El Player no tiene un Rigidbody.");
            yield break;
        }

        // Fade In
        float tiempo = 0f;

        while (tiempo < fadeDuration)
        {
            tiempo += Time.deltaTime;
            panel.alpha = Mathf.Lerp(0f, 1f, tiempo / fadeDuration);
            yield return null;
        }

        panel.alpha = 1f;

        // Detener el movimiento
        rb.linearVelocity = Vector3.zero; // Si da error, usa rb.velocity = Vector3.zero;
        rb.angularVelocity = Vector3.zero;

        // Teletransportar
        rb.position = destino.position;
        rb.rotation = destino.rotation;

        yield return new WaitForSeconds(tiempoPantallaNegra);

        // Fade Out
        tiempo = 0f;

        while (tiempo < fadeDuration)
        {
            tiempo += Time.deltaTime;
            panel.alpha = Mathf.Lerp(1f, 0f, tiempo / fadeDuration);
            yield return null;
        }

        panel.alpha = 0f;

        activado = false;
    }
}