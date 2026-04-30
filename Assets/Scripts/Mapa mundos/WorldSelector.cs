using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class WorldSelector : MonoBehaviour
{
    // Cada portal llama a este método con su nombre de escena
    public void SelectWorld(string sceneName)
    {
        StartCoroutine(LoadWorld(sceneName));
    }

    IEnumerator LoadWorld(string sceneName)
    {
        yield return new WaitForSeconds(0.5f);
        SceneManager.LoadScene(sceneName);
    }
}