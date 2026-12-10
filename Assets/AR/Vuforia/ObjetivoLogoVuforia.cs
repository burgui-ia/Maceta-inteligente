using UnityEngine;
using Vuforia;

/// <summary>
/// Crea el Image Target de Vuforia a partir de la imagen del logo (MarcadorLogo.png)
/// y pone encima el modelo 3D del logo. Cuando la cámara detecta la tarjeta,
/// el logo aparece con su animación; al perderla, se oculta.
/// </summary>
public class ObjetivoLogoVuforia : MonoBehaviour
{
    [Tooltip("Imagen del logo que se imprime (debe estar marcada como Read/Write).")]
    public Texture2D marcador;
    [Tooltip("Ancho real de la imagen impresa, en metros (10 cm = 0.1).")]
    public float anchoMetros = 0.1f;
    [Tooltip("Prefab con el modelo 3D del logo.")]
    public GameObject logoPrefab;
    [Tooltip("Giro del logo sobre la tarjeta, en grados. 180 = derecho con la tarjeta en posición normal.")]
    public float rotacionLogo = 180f;
    [Tooltip("Nombre del Image Target dentro de Vuforia.")]
    public string nombreObjetivo = "LogoMacetaInteligente";

    GameObject logo;
    bool visible;

    void Start()
    {
        // La vista previa del editor (tarjeta + logo) no se usa al correr: Vuforia crea el real
        var vista = transform.Find("Vista_Previa");
        if (vista != null) Destroy(vista.gameObject);

        if (VuforiaApplication.Instance.IsRunning) CrearObjetivo();
        else VuforiaApplication.Instance.OnVuforiaStarted += CrearObjetivo;
    }

    void CrearObjetivo()
    {
        VuforiaApplication.Instance.OnVuforiaStarted -= CrearObjetivo;

        var objetivo = VuforiaBehaviour.Instance.ObserverFactory.CreateImageTarget(marcador, anchoMetros, nombreObjetivo);
        logo = Instantiate(logoPrefab, objetivo.transform, false);
        // El logo salía volteado 180° respecto a la tarjeta: se gira para que se lea derecho
        logo.transform.localRotation = Quaternion.Euler(0f, rotacionLogo, 0f);
        logo.SetActive(false); // oculto hasta que se detecte la tarjeta
        objetivo.OnTargetStatusChanged += CambioDeEstado;
        Debug.Log("Vuforia: Image Target del logo creado.");
    }

    void CambioDeEstado(ObserverBehaviour objetivo, TargetStatus estado)
    {
        // Solo mientras la cámara VE la imagen. EXTENDED_TRACKED (Vuforia "recuerda" dónde estaba)
        // dejaba el modelo flotando aunque ya se hubiera quitado la imagen.
        bool ahora = estado.Status == Status.TRACKED;
        if (logo == null) return;
        logo.SetActive(ahora); // mostrar al encontrar la tarjeta, ocultar al perderla
        if (ahora && !visible) logo.SendMessage("Reiniciar", SendMessageOptions.DontRequireReceiver);
        visible = ahora;
    }
}
