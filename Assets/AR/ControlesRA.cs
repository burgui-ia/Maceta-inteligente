using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Interfaz interactiva de la cámara de Realidad Aumentada (escenas Maceta_AR y Logo_Vuforia).
/// Se crea sola al cargar la escena:
///  - Indicador de estado: "Buscando la foto..." / "¡Maceta detectada!".
///  - Botones: Acercar, Alejar, Girar izquierda/derecha, Pausar/Reanudar giro, Reiniciar.
///  - Botón "Info" con las partes de la maceta.
/// Los botones se activan cuando aparece el modelo 3D (cuando la cámara ve la imagen).
/// </summary>
public class ControlesRA : MonoBehaviour
{
    static readonly Color Oscuro = new Color(0.08f, 0.15f, 0.11f, 0.88f);
    static readonly Color Verde = new Color(0.18f, 0.62f, 0.30f);
    static readonly Color Amarillo = new Color(0.91f, 0.73f, 0.18f);
    static readonly Color Crema = new Color(0.97f, 0.96f, 0.93f);

    Font fuente;
    Image fondoEstado;
    Text textoEstado, textoGiro;
    GameObject panelControles, panelInfo, indicacionOriginal;
    Button[] botones;
    LogoAnimado modelo;
    bool esMaceta, detectadoAntes;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Registrar() => SceneManager.sceneLoaded += AlCargarEscena;

    static void AlCargarEscena(Scene escena, LoadSceneMode modo)
    {
        if (escena.name != "Maceta_AR" && escena.name != "Logo_Vuforia") return;
        if (FindAnyObjectByType<ControlesRA>() != null) return;
        var go = new GameObject("Controles_RA");
        go.AddComponent<ControlesRA>().esMaceta = escena.name == "Maceta_AR";
    }

    void Start()
    {
        fuente = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        // El letrero anterior lo reemplaza el indicador de estado
        indicacionOriginal = GameObject.Find("Indicacion");
        if (indicacionOriginal == null) indicacionOriginal = GameObject.Find("Canvas_Indicacion");
        if (indicacionOriginal != null) indicacionOriginal.SetActive(false);
        if (FindAnyObjectByType<EventSystem>() == null)
            new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        ConstruirInterfaz();
    }

    void Update()
    {
        // ¿Está visible el modelo? (ObjetivoLogoVuforia lo activa solo mientras la cámara ve la imagen)
        if (modelo == null || !modelo) modelo = FindAnyObjectByType<LogoAnimado>();
        bool detectado = modelo != null && modelo.isActiveAndEnabled;
        if (detectado == detectadoAntes) return;
        detectadoAntes = detectado;

        string que = esMaceta ? "Maceta" : "Logo";
        fondoEstado.color = detectado ? Verde : Amarillo;
        textoEstado.color = detectado ? Crema : Oscuro;
        textoEstado.text = detectado ? $"¡{que} detectada! Usa los botones para explorarla" : (esMaceta ? "Buscando la foto de la maceta..." : "Buscando la imagen del logo...");
        if (!esMaceta && detectado) textoEstado.text = "¡Logo detectado! Usa los botones para explorarlo";
        foreach (var b in botones) b.interactable = detectado;
        if (detectado) ActualizarTextoGiro();
    }

    // ───────────────────────── Acciones ─────────────────────────
    void Acercar() { if (modelo) modelo.Escalar(1.2f); }
    void Alejar() { if (modelo) modelo.Escalar(1f / 1.2f); }
    void GirarIzquierda() { if (modelo) modelo.Girar(-45f); }
    void GirarDerecha() { if (modelo) modelo.Girar(45f); }
    void Reiniciar() { if (modelo) { modelo.Restablecer(); ActualizarTextoGiro(); } }
    void AlternarGiro()
    {
        if (!modelo) return;
        modelo.girando = !modelo.girando;
        ActualizarTextoGiro();
    }
    void AlternarInfo() => panelInfo.SetActive(!panelInfo.activeSelf);
    void ActualizarTextoGiro() { if (modelo) textoGiro.text = modelo.girando ? "Pausar giro" : "Reanudar giro"; }

    // ───────────────────────── Interfaz ─────────────────────────
    void ConstruirInterfaz()
    {
        var canvasGO = new GameObject("Canvas_Controles_RA", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvasGO.transform.SetParent(transform, false);
        var canvas = canvasGO.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 50;
        var esc = canvasGO.GetComponent<CanvasScaler>();
        esc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        esc.referenceResolution = new Vector2(1920, 1080);
        esc.matchWidthOrHeight = 0.5f;
        var raiz = canvasGO.transform;

        // Indicador de estado (arriba al centro)
        var estado = Caja(raiz, "Estado", new Vector2(0.5f, 1f), new Vector2(0, -40), new Vector2(900, 90), Amarillo);
        fondoEstado = estado.GetComponent<Image>();
        textoEstado = Etiqueta(estado.transform, "", 32, Oscuro);

        // Panel de controles (derecha)
        panelControles = Caja(raiz, "Panel_Controles", new Vector2(1f, 0.5f), new Vector2(-30, 0), new Vector2(260, 620), Oscuro);
        var lista = panelControles.AddComponent<VerticalLayoutGroup>();
        lista.padding = new RectOffset(16, 16, 16, 16);
        lista.spacing = 12;
        lista.childControlWidth = lista.childControlHeight = true;
        lista.childForceExpandWidth = lista.childForceExpandHeight = true;
        var titulo = Etiqueta(panelControles.transform, "Controles", 30, Amarillo);
        titulo.gameObject.AddComponent<LayoutElement>().preferredHeight = 50;

        botones = new[]
        {
            Boton(panelControles.transform, "Acercar  +", Verde, Acercar, out _),
            Boton(panelControles.transform, "Alejar  −", Verde, Alejar, out _),
            Boton(panelControles.transform, "«  Girar", new Color(0.13f, 0.45f, 0.75f), GirarIzquierda, out _),
            Boton(panelControles.transform, "Girar  »", new Color(0.13f, 0.45f, 0.75f), GirarDerecha, out _),
            Boton(panelControles.transform, "Pausar giro", new Color(0.55f, 0.25f, 0.70f), AlternarGiro, out textoGiro),
            Boton(panelControles.transform, "Reiniciar", new Color(0.40f, 0.45f, 0.55f), Reiniciar, out _),
            Boton(raiz, "Info", Amarillo, AlternarInfo, out var textoInfo),
        };
        // El botón Info va abajo a la derecha
        var rtInfo = (RectTransform)botones[6].transform;
        rtInfo.anchorMin = rtInfo.anchorMax = rtInfo.pivot = new Vector2(1f, 0f);
        rtInfo.anchoredPosition = new Vector2(-30, 40);
        rtInfo.sizeDelta = new Vector2(260, 80);
        textoInfo.color = Oscuro;

        // Panel de información (izquierda)
        panelInfo = Caja(raiz, "Panel_Info", new Vector2(0f, 0.5f), new Vector2(30, 30), new Vector2(560, 560), Oscuro);
        var info = Etiqueta(panelInfo.transform,
            esMaceta
                ? "<size=36><color=#E9B92F><b>Maceta Inteligente</b></color></size>\n\n" +
                  "<b>Panel solar:</b> le da energía a todo el sistema.\n\n" +
                  "<b>Luz de crecimiento:</b> ayuda a la fotosíntesis cuando falta sol.\n\n" +
                  "<b>Riego automático:</b> lleva agua del tanque a cada planta.\n\n" +
                  "<b>Tanque NPK:</b> guarda los nutrientes.\n\n" +
                  "<b>Tres botones:</b> luz, riego y nutrientes."
                : "<size=36><color=#E9B92F><b>Logo Maceta Inteligente</b></color></size>\n\n" +
                  "Modelado en Blender con un script de Python.\n\n" +
                  "Incluye la maceta con su panel solar, las plantas, la botella de agua, el tanque de nutrientes y los tres botones.",
            26, Crema);
        info.alignment = TextAnchor.UpperLeft;
        var rtTexto = info.rectTransform;
        rtTexto.offsetMin = new Vector2(30, 30); rtTexto.offsetMax = new Vector2(-30, -30);
        panelInfo.SetActive(false);

        // Estado inicial: buscando
        detectadoAntes = true; // fuerza la primera actualización en Update
    }

    GameObject Caja(Transform padre, string nombre, Vector2 ancla, Vector2 pos, Vector2 tam, Color color)
    {
        var go = new GameObject(nombre, typeof(RectTransform), typeof(Image));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = rt.pivot = ancla;
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        var img = go.GetComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        return go;
    }

    Text Etiqueta(Transform padre, string texto, int tamano, Color color)
    {
        var go = new GameObject("Texto", typeof(RectTransform), typeof(Text));
        go.transform.SetParent(padre, false);
        var rt = (RectTransform)go.transform;
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = new Vector2(10, 4); rt.offsetMax = new Vector2(-10, -4);
        var t = go.GetComponent<Text>();
        t.text = texto; t.font = fuente; t.fontSize = tamano; t.fontStyle = FontStyle.Bold;
        t.color = color; t.alignment = TextAnchor.MiddleCenter; t.supportRichText = true;
        t.raycastTarget = false;
        return t;
    }

    Button Boton(Transform padre, string texto, Color color, UnityEngine.Events.UnityAction accion, out Text etiqueta)
    {
        var go = new GameObject("Boton_" + texto.Trim(), typeof(RectTransform), typeof(Image), typeof(Button));
        go.transform.SetParent(padre, false);
        go.GetComponent<Image>().color = color;
        var b = go.GetComponent<Button>();
        var colores = b.colors;
        colores.disabledColor = new Color(0.5f, 0.5f, 0.5f, 0.45f);
        colores.pressedColor = new Color(0.75f, 0.75f, 0.75f);
        b.colors = colores;
        b.onClick.AddListener(accion);
        etiqueta = Etiqueta(go.transform, texto, 26, Crema);
        return b;
    }
}
