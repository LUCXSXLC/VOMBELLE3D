using UnityEngine;
using UnityEngine.SceneManagement;

public class BotonRegreso : MonoBehaviour
{
    public string escenaInicio = "Inicio";

    public void RegresarAInicio()
    {
        SceneManager.LoadScene(escenaInicio);
    }
}