/*using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class TeleportTrigger : MonoBehaviour
{
    [SerializeField] private Transform puntoDestino;
    [SerializeField] private string tagJugador = "Player";

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            other.transform.position = puntoDestino.position;
        }
    }
}*/
