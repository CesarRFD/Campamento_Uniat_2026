namespace _Main.PushTree.César.Scripts {
using UnityEngine;

public class PlayerHealth : MonoBehaviour {
    private float _health = 100f;

    public void Damage() {
        _health -= 100;
        CheckDeath();
    }
    private void CheckDeath() {
        if (_health <= 0f){
            Debug.Log("Player death");
            Destroy(gameObject);
        }
    }
}
}
