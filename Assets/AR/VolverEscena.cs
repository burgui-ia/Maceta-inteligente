using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>Botón "Volver" de la escena de Realidad Aumentada: regresa a la escena principal.</summary>
public class VolverEscena : MonoBehaviour
{
    public string escenaPrincipal = "Maceta_inteligente";

    public void Volver() => SceneManager.LoadScene(escenaPrincipal);
}
