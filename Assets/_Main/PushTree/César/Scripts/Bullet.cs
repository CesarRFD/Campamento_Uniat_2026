namespace _Main.PushTree.César.Scripts {
using Development.Scripts;
using UnityEngine;

public class Bullet : MonoBehaviour {
    [SerializeField] private float velocity;

    private void FixedUpdate() {
        transform.Translate(velocity * Time.deltaTime, 0, 0);
    }

    private void OnTriggerEnter(Collider other) {
        if (other.CompareTag("Player")){
            other.GetComponent<PlayerHealthT>().Damage();
            Debug.Log(other.name + " Hit.");
        }
        if (!other.CompareTag("Enemy")){
            Destroy(gameObject);
        }
    }
}
}
