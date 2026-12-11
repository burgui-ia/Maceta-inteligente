using System.Linq;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Menú "Maceta > Probar cámara": lista las cámaras que ve Unity y prueba abrir cada una
/// (sin Play). Escribe el resultado en la Console con el prefijo [ProbarCamara].
/// </summary>
public static class ProbarCamara
{
    static WebCamTexture tex;
    static int indice;
    static double inicio;
    static WebCamDevice[] dispositivos;

    [MenuItem("Maceta/Probar cámara")]
    static void Probar()
    {
        dispositivos = WebCamTexture.devices;
        Debug.Log("[ProbarCamara] Cámaras encontradas: " +
                  string.Join(" | ", dispositivos.Select((d, i) => $"{i}: {d.name}")));
        indice = 0;
        Siguiente();
    }

    static void Siguiente()
    {
        if (indice >= dispositivos.Length) { Debug.Log("[ProbarCamara] Fin de la prueba."); return; }
        tex = new WebCamTexture(dispositivos[indice].name);
        tex.Play();
        inicio = EditorApplication.timeSinceStartup;
        EditorApplication.update += Esperar;
    }

    static void Esperar()
    {
        if (EditorApplication.timeSinceStartup - inicio < 3.0) return;
        EditorApplication.update -= Esperar;
        Debug.Log($"[ProbarCamara] {dispositivos[indice].name}: reproduciendo={tex.isPlaying}, " +
                  $"resolución={tex.width}x{tex.height}, cuadro_nuevo={tex.didUpdateThisFrame}");
        tex.Stop();
        Object.DestroyImmediate(tex);
        indice++;
        Siguiente();
    }
}
