using UnityEngine;

public class TeleportTrigger2 : MonoBehaviour
{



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
