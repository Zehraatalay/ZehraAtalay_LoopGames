using UnityEngine;
using UnityEngine.SceneManagement;

public sealed class RestartSceneAction : MonoBehaviour
{
    public void Execute()
    {
        SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
    }
}