using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

/// <summary>
/// Menú "Maceta > Realidad Aumentada de la maceta (configurar todo)":
///  1. Toma una foto de la maceta (sin el patio, fondo blanco) → Assets/AR/MarcadorMaceta.png.
///     Es la imagen que se imprime o se muestra en otra pantalla para escanearla.
///  2. Crea el prefab "MacetaAR": la maceta 3D (con sus materiales) a escala de la tarjeta.
///  3. Crea la escena "Maceta_AR": AR Camera de Vuforia + Image Target de la foto + botón Volver.
///  4. Agrega el botón "Realidad Aumentada" al panel de botones de la escena principal.
///  5. Actualiza la pantalla de inicio con el logo de Maceta Inteligente.
///  6. Ordena las escenas de la compilación (la principal primero).
/// </summary>
public static class ConfigurarRAMaceta
{
    const string EscenaPrincipal = "Assets/Scenes/Maceta_inteligente.unity";
    const string EscenaAR = "Assets/Scenes/Maceta_AR.unity";
    const string RutaMarcador = "Assets/AR/MarcadorMaceta.png";
    const string RutaPrefab = "Assets/AR/MacetaAR.prefab";
    const float AnchoImpreso = 0.12f;      // metros: imprime/muestra la foto a ~12 cm de ancho
    const float AnchoMacetaEnAR = 0.10f;   // la maceta 3D mide ~10 cm sobre la foto
    const int CapaTemporal = 31;

    [MenuItem("Maceta/Realidad Aumentada de la maceta (configurar todo)")]
    static void ConfigurarTodo()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
        if (System.Type.GetType("ObjetivoLogoVuforia, MacetaVuforia") == null)
        {
            Debug.LogError("No se encontró Vuforia (script ObjetivoLogoVuforia). Revisa que Vuforia Engine esté instalado y sin errores en la Console.");
            return;
        }

        var escena = EditorSceneManager.OpenScene(EscenaPrincipal, OpenSceneMode.Single);
        var maceta = GameObject.Find("Maceta_Tarea");
        if (maceta == null) { Debug.LogError("No se encontró Maceta_Tarea en la escena principal."); return; }

        // 1-2. Foto marcador y prefab
        TomarFotoMarcador(maceta);
        var prefab = CrearPrefab(maceta);

        // 4-5. Botón y pantalla de inicio (en la escena principal)
        AgregarBotonRA();
        ActualizarPantallaInicio.Actualizar();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);

        // 3. Escena AR
        if (!CrearEscenaAR(prefab)) return;

        // 6. Escenas de la compilación
        var lista = EditorBuildSettings.scenes
            .Where(s => s.path != EscenaPrincipal && s.path != EscenaAR && File.Exists(s.path))
            .ToList();
        lista.Insert(0, new EditorBuildSettingsScene(EscenaPrincipal, true));
        lista.Insert(1, new EditorBuildSettingsScene(EscenaAR, true));
        EditorBuildSettings.scenes = lista.ToArray();

        EditorSceneManager.OpenScene(EscenaPrincipal, OpenSceneMode.Single);
        AssetDatabase.SaveAssets();
        Debug.Log("Realidad Aumentada de la maceta lista. Muestra Assets/AR/MarcadorMaceta.png en otra pantalla (o imprímela a 12 cm) y presiona el botón 'Realidad Aumentada'.");
    }

    // ───────────────────────── 1. Foto de la maceta ─────────────────────────
    static void TomarFotoMarcador(GameObject maceta)
    {
        var renderers = maceta.GetComponentsInChildren<Renderer>();
        Bounds b = renderers[0].bounds;
        foreach (var r in renderers) b.Encapsulate(r.bounds);

        // Solo la maceta: se pone en una capa temporal que ve la cámara
        var capas = renderers.ToDictionary(r => r.gameObject, r => r.gameObject.layer);
        foreach (var r in renderers) r.gameObject.layer = CapaTemporal;

        var go = new GameObject("Cam_Marcador_Temp");
        var cam = go.AddComponent<Camera>();
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = Color.white;
        cam.cullingMask = 1 << CapaTemporal;
        cam.fieldOfView = 35f;
        cam.nearClipPlane = 0.05f;
        var datos = go.AddComponent<UniversalAdditionalCameraData>();
        datos.renderPostProcessing = false;

        // Vista de frente y un poco desde arriba (se ven plantas, botones, botella y tanque)
        Vector3 frente = maceta.transform.forward; frente.y = 0;
        if (frente.sqrMagnitude < 0.01f) frente = Vector3.back;
        frente.Normalize();
        var camPrincipal = Camera.main;
        if (camPrincipal != null)
        {
            Vector3 haciaCam = camPrincipal.transform.position - b.center; haciaCam.y = 0;
            if (haciaCam.sqrMagnitude > 0.01f) frente = haciaCam.normalized;
        }
        // Foto HORIZONTAL (16:9): llena la pantalla del celular acostado
        const int ancho = 1920, alto = 1080;
        cam.aspect = (float)ancho / alto;
        Vector3 dir = (frente + Vector3.up * 0.45f).normalized;
        float tanV = Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad);
        float radio = b.extents.magnitude * 0.85f;
        float dist = Mathf.Max(radio / tanV, radio / (tanV * cam.aspect)) * 1.05f;
        go.transform.position = b.center + dir * dist;
        go.transform.LookAt(b.center);

        var rt = new RenderTexture(ancho, alto, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB) { antiAliasing = 8 };
        var tex = new Texture2D(ancho, alto, TextureFormat.RGB24, false);
        try
        {
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            tex.ReadPixels(new Rect(0, 0, ancho, alto), 0, 0);
            tex.Apply();
            File.WriteAllBytes(RutaMarcador, tex.EncodeToPNG());
        }
        finally
        {
            RenderTexture.active = null;
            cam.targetTexture = null;
            Object.DestroyImmediate(rt);
            Object.DestroyImmediate(tex);
            Object.DestroyImmediate(go);
            foreach (var kv in capas) if (kv.Key != null) kv.Key.layer = kv.Value;
        }

        AssetDatabase.ImportAsset(RutaMarcador);
        var imp = (TextureImporter)AssetImporter.GetAtPath(RutaMarcador);
        imp.isReadable = true;                                   // Vuforia lee los píxeles
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.SaveAndReimport();
    }

    // ───────────────────────── 2. Prefab de la maceta ─────────────────────────
    static GameObject CrearPrefab(GameObject maceta)
    {
        var raiz = new GameObject("MacetaAR");
        var copia = Object.Instantiate(maceta);           // copia con sus materiales y mallas actuales
        copia.name = "Modelo_Maceta";
        foreach (var c in copia.GetComponentsInChildren<Collider>()) Object.DestroyImmediate(c);

        copia.transform.SetPositionAndRotation(Vector3.zero, Quaternion.identity);
        var rs = copia.GetComponentsInChildren<Renderer>();
        Bounds b = rs[0].bounds;
        foreach (var r in rs) b.Encapsulate(r.bounds);

        float escala = AnchoMacetaEnAR / Mathf.Max(b.size.x, b.size.z);
        // Centrada en la foto y con la base apoyada sobre ella
        var pivote = new GameObject("Pivote");
        pivote.transform.SetParent(raiz.transform, false);
        copia.transform.SetParent(pivote.transform, true);
        copia.transform.localPosition = new Vector3(-b.center.x, -b.min.y, -b.center.z);
        pivote.transform.localScale = Vector3.one * escala;
        pivote.transform.localPosition = new Vector3(0f, 0.002f, 0f);

        var anim = raiz.AddComponent<LogoAnimado>();
        anim.velocidadGiro = 15f;
        anim.alturaFlotar = 0.004f;

        var prefab = PrefabUtility.SaveAsPrefabAsset(raiz, RutaPrefab);
        Object.DestroyImmediate(raiz);
        return prefab;
    }

    // ───────────────────────── 3. Escena AR ─────────────────────────
    static bool CrearEscenaAR(GameObject prefab)
    {
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        if (!EditorApplication.ExecuteMenuItem("GameObject/Vuforia Engine/AR Camera"))
        {
            Debug.LogError("No se encontró el menú de Vuforia (GameObject > Vuforia Engine > AR Camera).");
            return false;
        }

        var luz = new GameObject("Luz_Sol", typeof(Light)).GetComponent<Light>();
        luz.type = LightType.Directional;
        luz.intensity = 1.2f;
        luz.color = new Color(1f, 0.96f, 0.88f);
        luz.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        // Image Target de la foto de la maceta (mismo script que el del logo)
        var objetivoGO = new GameObject("Objetivo_Maceta");
        var tipo = System.Type.GetType("ObjetivoLogoVuforia, MacetaVuforia");
        var componente = objetivoGO.AddComponent(tipo);
        var so = new SerializedObject(componente);
        so.FindProperty("marcador").objectReferenceValue = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaMarcador);
        so.FindProperty("anchoMetros").floatValue = AnchoImpreso;
        so.FindProperty("logoPrefab").objectReferenceValue = prefab;
        so.FindProperty("rotacionLogo").floatValue = 0f;
        so.FindProperty("nombreObjetivo").stringValue = "MacetaInteligente";
        so.ApplyModifiedPropertiesWithoutUndo();

        CrearInterfaz();
        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), EscenaAR);
        return true;
    }

    static void CrearInterfaz()
    {
        var canvasGO = new GameObject("Canvas_RA", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var escalador = canvasGO.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920, 1080);
        escalador.matchWidthOrHeight = 0.5f;
        var fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");

        // Indicación arriba
        var fondo = Panel(canvasGO.transform, "Indicacion", new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(1000, 120), new Color(0.08f, 0.15f, 0.11f, 0.85f));
        var t = Texto(fondo.transform, "Maceta Inteligente · Realidad Aumentada\n<size=28>Apunta la cámara a la foto de la maceta</size>", 38, fuente);
        t.raycastTarget = false;
        fondo.GetComponent<Image>().raycastTarget = false;

        // Botón Volver abajo a la izquierda
        var volver = canvasGO.AddComponent<VolverEscena>();
        var boton = Panel(canvasGO.transform, "Boton_Volver", new Vector2(0f, 0f), new Vector2(40, 40), new Vector2(260, 80), new Color(0.40f, 0.45f, 0.55f));
        var rt = (RectTransform)boton.transform;
        rt.pivot = new Vector2(0f, 0f);
        var btn = boton.AddComponent<Button>();
        UnityEventTools.AddPersistentListener(btn.onClick, volver.Volver);
        Texto(boton.transform, "← Volver", 30, fuente).raycastTarget = false;

        new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
    }

    // ───────────────────────── 4. Botón en la escena principal ─────────────────────────
    static void AgregarBotonRA()
    {
        var control = Object.FindAnyObjectByType<ControlMaceta>();
        var panel = GameObject.Find("Canvas_Maceta")?.transform.Find("Panel_Botones");
        if (control == null || panel == null) { Debug.LogWarning("No se encontró ControlMaceta o Panel_Botones."); return; }

        var viejo = panel.Find("Boton_RA");
        if (viejo != null) Object.DestroyImmediate(viejo.gameObject);
        var modelo = panel.Find("Boton_General");
        if (modelo == null) { Debug.LogWarning("No se encontró Boton_General para copiar su estilo."); return; }

        var nuevo = Object.Instantiate(modelo.gameObject, panel);
        nuevo.name = "Boton_RA";
        nuevo.transform.SetAsLastSibling();
        var btn = nuevo.GetComponent<Button>();
        for (int i = btn.onClick.GetPersistentEventCount() - 1; i >= 0; i--)
            UnityEventTools.RemovePersistentListener(btn.onClick, i);
        UnityEventTools.AddPersistentListener(btn.onClick, control.AbrirRealidadAumentada);
        var img = nuevo.GetComponent<Image>();
        if (img != null) img.color = new Color(0.55f, 0.25f, 0.70f);
        var txt = nuevo.GetComponentInChildren<Text>();
        if (txt != null) txt.text = "Realidad Aumentada";
    }

    // ───────────────────────── Utilidades UI ─────────────────────────
    static GameObject Panel(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam, Color color)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = ancla;
        rt.pivot = new Vector2(ancla.x, ancla.y);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        go.GetComponent<Image>().color = color;
        return go;
    }

    static Text Texto(Transform padre, string texto, int tamano, Font fuente)
    {
        var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(16, 8); rt.offsetMax = new Vector2(-16, -8);
        var t = go.GetComponent<Text>();
        t.text = texto; t.font = fuente; t.fontSize = tamano; t.fontStyle = FontStyle.Bold;
        t.supportRichText = true; t.alignment = TextAnchor.MiddleCenter; t.color = new Color(0.97f, 0.96f, 0.93f);
        return t;
    }
}
