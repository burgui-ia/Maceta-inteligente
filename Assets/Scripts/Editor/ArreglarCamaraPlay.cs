using UnityEditor;
using UnityEngine;

/// <summary>
/// Desactiva "Enter Play Mode Options" (Reload Domain deshabilitado).
/// Con esa opción, al detener Play la cámara web de Vuforia no se libera y en el
/// siguiente Play la cámara se ve negra ("Could not connect pins - RenderStream()").
/// Se aplica solo al abrir/compilar el proyecto.
/// </summary>
[InitializeOnLoad]
public static class ArreglarCamaraPlay
{
    static ArreglarCamaraPlay()
    {
        if (!EditorSettings.enterPlayModeOptionsEnabled) return;
        EditorSettings.enterPlayModeOptionsEnabled = false;
        AssetDatabase.SaveAssets();
        Debug.Log("ArreglarCamaraPlay: se activó 'Reload Domain and Scene' al entrar a Play. " +
                  "Cierra y vuelve a abrir Unity una vez para liberar la cámara.");
    }
}
