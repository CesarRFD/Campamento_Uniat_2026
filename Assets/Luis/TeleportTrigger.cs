using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
using System.Collections;

public class TeleportTrigger : MonoBehaviour
{

    public Image image;

    public void LoadFade()
    {

    }


    public Transform puntoDestino;
    public string tagJugador = "Player";

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag(tagJugador))
        {
            other.transform.position = puntoDestino.position;
        }
    }
}
