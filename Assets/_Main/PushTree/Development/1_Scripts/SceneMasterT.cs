using UnityEngine;

namespace _Main.PushTree.Development.Scripts {
using UnityEngine.SceneManagement;

public class SceneMasterT : MonoBehaviour {
    public void ResetSceneDelayed() {
        Invoke(nameof(ResetScene), 1.5f);
    }
    private void ResetScene() {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}
}
