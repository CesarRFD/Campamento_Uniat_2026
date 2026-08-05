namespace _Main.PushTree.Development.Scripts {
using UnityEngine;
using UnityEngine.Serialization;

public class PlayerHealthT : MonoBehaviour {
    [FormerlySerializedAs("sceneMaster")] [SerializeField] private SceneMasterT sceneMasterT;
    private float _health = 100f;

    public void Damage() {
        _health -= 100;
        CheckDeath();
    }
    private void CheckDeath() {
        if (_health <= 0f){
            Debug.Log("Player death");
            sceneMasterT.ResetSceneDelayed();
            Destroy(gameObject);
        }
    }
}
}
