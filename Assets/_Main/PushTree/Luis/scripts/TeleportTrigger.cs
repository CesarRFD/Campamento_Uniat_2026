using UnityEngine;
using System.Collections;

public class TeleportTrigger : MonoBehaviour
{
    public Transform puntoDestino;
    [SerializeField] private new Animator animator;
    [SerializeField] private BoxCollider collider;

    private void OnTriggerEnter(Collider other)
    {

        if (other.CompareTag("Player"))
        {
            StartCoroutine(Teleport(other));
        }
    }

    IEnumerator Teleport(Collider player)
    {
        animator.SetTrigger("trigger");

        yield return new WaitForSeconds(1f); // duración del fade

        player.transform.position = puntoDestino.position;
    }


}


