using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Menú "Maceta > Vuforia > Crear escena del logo AR":
///  - Prepara MarcadorLogo.png para Vuforia (Read/Write, sin compresión).
///  - Crea el prefab "LogoAR" con el modelo 3D y su animación, al tamaño de la tarjeta.
///  - Crea la escena "Logo_Vuforia" con AR Camera de Vuforia, luz, indicación en pantalla
///    y el objeto que crea el Image Target del logo.
///  - Pone la escena primero en la compilación.
/// </summary>
public static class CrearEscenaVuforia
{
    const string RutaEscena = "Assets/Scenes/Logo_Vuforia.unity";
    const string RutaMarcador = "Assets/AR/MarcadorLogo.png";
    const string RutaFBX = "Assets/AR/Modelos/LogoMacetaInteligente.fbx";
    const string RutaPrefab = "Assets/AR/LogoAR.prefab";
    const float AnchoImpreso = 0.10f;  // metros
    const float DiametroLogo = 2.1f;   // medida del logo en Blender

    [MenuItem("Maceta/Vuforia/Crear escena del logo AR")]
    static void Crear()
    {
        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        // 1. Marcador legible por Vuforia
        var imp = (TextureImporter)AssetImporter.GetAtPath(RutaMarcador);
        if (imp == null) { Debug.LogError("Falta " + RutaMarcador); return; }
        imp.isReadable = true;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.mipmapEnabled = false;
        imp.npotScale = TextureImporterNPOTScale.None;
        imp.SaveAndReimport();
        var marcador = AssetDatabase.LoadAssetAtPath<Texture2D>(RutaMarcador);

        // 2. Prefab del logo
        var fbx = AssetDatabase.LoadAssetAtPath<GameObject>(RutaFBX);
        if (fbx == null) { Debug.LogError("Falta " + RutaFBX); return; }
        var raiz = new GameObject("LogoAR");
        var modelo = (GameObject)PrefabUtility.InstantiatePrefab(fbx);
        modelo.transform.SetParent(raiz.transform, false);
        modelo.transform.localPosition = new Vector3(0f, 0.004f, 0f);
        modelo.transform.localScale = Vector3.one * (AnchoImpreso / DiametroLogo);
        var tipoAnimacion = System.Type.GetType("LogoAnimado, Assembly-CSharp");
        if (tipoAnimacion != null) raiz.AddComponent(tipoAnimacion);
        var prefab = PrefabUtility.SaveAsPrefabAsset(raiz, RutaPrefab);
        Object.DestroyImmediate(raiz);

        // 3. Escena
        EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        if (!EditorApplication.ExecuteMenuItem("GameObject/Vuforia Engine/AR Camera"))
        {
            Debug.LogError("No se encontró el menú de Vuforia. ¿Importaste el paquete de Vuforia Engine?");
            return;
        }

        var luz = new GameObject("Luz_Sol", typeof(Light)).GetComponent<Light>();
        luz.type = LightType.Directional;
        luz.intensity = 1.2f;
        luz.color = new Color(1f, 0.96f, 0.88f);
        luz.transform.rotation = Quaternion.Euler(50f, -30f, 0f);

        var objetivo = new GameObject("Objetivo_Logo").AddComponent<ObjetivoLogoVuforia>();
        objetivo.marcador = marcador;
        objetivo.anchoMetros = AnchoImpreso;
        objetivo.logoPrefab = prefab;
        CrearVistaPrevia(objetivo, marcador, prefab);

        CrearIndicacion();

        EditorSceneManager.SaveScene(EditorSceneManager.GetActiveScene(), RutaEscena);
        var escenas = EditorBuildSettings.scenes.Where(s => s.path != RutaEscena).ToList();
        escenas.Insert(0, new EditorBuildSettingsScene(RutaEscena, true));
        EditorBuildSettings.scenes = escenas.ToArray();

        AssetDatabase.SaveAssets();
        Debug.Log("Escena Logo_Vuforia lista. Pon tu License Key en Vuforia Configuration, imprime MarcadorLogo.png a 10 x 10 cm y compila.");
    }

    [MenuItem("Maceta/Vuforia/Mostrar logo en la escena (vista previa)")]
    static void AgregarVistaPrevia()
    {
        var objetivo = Object.FindAnyObjectByType<ObjetivoLogoVuforia>();
        if (objetivo == null) { Debug.LogError("Abre la escena Logo_Vuforia primero."); return; }
        CrearVistaPrevia(objetivo, objetivo.marcador, objetivo.logoPrefab);
        EditorSceneManager.MarkSceneDirty(objetivo.gameObject.scene);
        Debug.Log("Vista previa del logo agregada. Guarda la escena con Ctrl+S.");
    }

    /// Tarjeta con el marcador y el logo 3D encima, solo para verlos en el editor.
    /// ObjetivoLogoVuforia la borra al dar Play (Vuforia crea el objetivo real).
    static void CrearVistaPrevia(ObjetivoLogoVuforia objetivo, Texture2D marcador, GameObject prefab)
    {
        var vieja = objetivo.transform.Find("Vista_Previa");
        if (vieja != null) Object.DestroyImmediate(vieja.gameObject);

        var vista = new GameObject("Vista_Previa");
        vista.transform.SetParent(objetivo.transform, false);
        vista.tag = "EditorOnly";

        const string rutaMat = "Assets/AR/MarcadorPreview.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(rutaMat);
        if (mat == null)
        {
            mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            AssetDatabase.CreateAsset(mat, rutaMat);
        }
        mat.SetTexture("_BaseMap", marcador);

        var tarjeta = GameObject.CreatePrimitive(PrimitiveType.Quad);
        tarjeta.name = "Tarjeta_Marcador";
        Object.DestroyImmediate(tarjeta.GetComponent<Collider>());
        tarjeta.transform.SetParent(vista.transform, false);
        tarjeta.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        tarjeta.transform.localScale = Vector3.one * AnchoImpreso;
        tarjeta.GetComponent<MeshRenderer>().sharedMaterial = mat;

        var logo = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
        logo.transform.SetParent(vista.transform, false);

        Selection.activeGameObject = vista;
        SceneView.lastActiveSceneView?.FrameSelected();
    }

    static void CrearIndicacion()
    {
        var canvasGO = new GameObject("Canvas_Indicacion", typeof(Canvas), typeof(CanvasScaler));
        canvasGO.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var escalador = canvasGO.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1080, 1920);
        escalador.matchWidthOrHeight = 0.5f;

        var fondo = new GameObject("Fondo", typeof(RectTransform), typeof(Image));
        fondo.transform.SetParent(canvasGO.transform, false);
        var rt = (RectTransform)fondo.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = new Vector2(0.5f, 1f);
        rt.anchoredPosition = new Vector2(0, -80);
        rt.sizeDelta = new Vector2(900, 150);
        var img = fondo.GetComponent<Image>();
        img.color = new Color(0.08f, 0.15f, 0.11f, 0.85f);
        img.raycastTarget = false;

        var texto = new GameObject("Texto", typeof(RectTransform), typeof(Text));
        texto.transform.SetParent(fondo.transform, false);
        var rtt = (RectTransform)texto.transform;
        rtt.anchorMin = Vector2.zero; rtt.anchorMax = Vector2.one;
        rtt.offsetMin = new Vector2(30, 10); rtt.offsetMax = new Vector2(-30, -10);
        var t = texto.GetComponent<Text>();
        t.text = "Maceta Inteligente · Realidad Aumentada\n<size=34>Apunta la cámara al logo de la tarjeta</size>";
        t.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 42; t.fontStyle = FontStyle.Bold; t.supportRichText = true;
        t.alignment = TextAnchor.MiddleCenter; t.color = new Color(0.97f, 0.96f, 0.93f);
        t.raycastTarget = false;
    }
}
