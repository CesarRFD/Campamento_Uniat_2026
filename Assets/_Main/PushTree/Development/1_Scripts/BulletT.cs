namespace _Main.PushTree.Development.Scripts {
using UnityEngine;

public class BulletT : MonoBehaviour {
    [SerializeField] private float velocity;

    private void FixedUpdate() {
        transform.Translate(velocity * Time.deltaTime, 0, 0);
    }

    private void OnTriggerEnter(Collider other) {
        if (other.CompareTag("Player")){
            other.GetComponent<PlayerHealthT>().Damage();
        }
        if (other.CompareTag("Wall")){
            Destroy(gameObject);
        }
    }
}
}
