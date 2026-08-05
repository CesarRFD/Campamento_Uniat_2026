namespace _Main.PushTree.Development.Scripts {
using UnityEngine;

public class PlayerHealth : MonoBehaviour {
    [SerializeField] private SceneMaster sceneMaster;
    private float _health = 100f;

    public void Damage() {
        _health -= 100;
        CheckDeath();
    }
    private void CheckDeath() {
        if (_health <= 0f){
            Debug.Log("Player death");
            sceneMaster.ResetSceneDelayed();
            Destroy(gameObject);
        }
    }
}
}
