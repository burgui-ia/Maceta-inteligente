using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

/// <summary>
/// Menú "Maceta > Compilar APK": genera el APK de Android con las escenas
/// Maceta_inteligente y Maceta_AR, en Documentos/Uni/Graficas/APK_FINAL.
/// </summary>
public static class CompilarAPK
{
    [MenuItem("Maceta/Compilar APK")]
    static void Compilar()
    {
        string carpeta = Path.Combine(System.Environment.GetFolderPath(System.Environment.SpecialFolder.MyDocuments), "Uni", "Graficas", "Proyecto final");
        Directory.CreateDirectory(carpeta);
        string ruta = Path.Combine(carpeta, "MacetaInteligente.apk");

        string[] escenas = { "Assets/Scenes/Maceta_inteligente.unity", "Assets/Scenes/Maceta_AR.unity" };
        escenas = escenas.Where(File.Exists).ToArray();
        EditorUserBuildSettings.buildAppBundle = false;
        // Vuforia exige Android 10 (API 29) como mínimo
        if (PlayerSettings.Android.minSdkVersion < AndroidSdkVersions.AndroidApiLevel29)
            PlayerSettings.Android.minSdkVersion = AndroidSdkVersions.AndroidApiLevel29;
        // Vuforia solo funciona en ARM64 (64 bits) con IL2CPP
        PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
        PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;

        Debug.Log("[CompilarAPK] Iniciando: " + string.Join(", ", escenas) + " -> " + ruta);
        var reporte = BuildPipeline.BuildPlayer(new BuildPlayerOptions
        {
            scenes = escenas,
            locationPathName = ruta,
            target = BuildTarget.Android,
            options = BuildOptions.None
        });

        var r = reporte.summary;
        if (r.result == BuildResult.Succeeded)
        {
            Debug.Log($"[CompilarAPK] LISTO: {ruta} ({r.totalSize / (1024f * 1024f):0.0} MB)");
            EditorUtility.RevealInFinder(ruta);
        }
        else
        {
            Debug.LogError($"[CompilarAPK] FALLÓ ({r.result}), errores: {r.totalErrors}");
            foreach (var paso in reporte.steps)
                foreach (var m in paso.messages)
                    if (m.type == LogType.Error || m.type == LogType.Exception)
                        Debug.LogError("[CompilarAPK] " + m.content);
        }
    }
}
