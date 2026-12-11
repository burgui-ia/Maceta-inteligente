using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Animación del logo 3D cuando aparece sobre la imagen escaneada (Realidad Aumentada):
///  1. "Brota" de la tarjeta con un pequeño rebote.
///  2. Flota suavemente y gira despacio.
///  3. La barra de luz y los tres botones laten como LEDs encendidos.
/// No usa tipos de AR Foundation: solo anima su propio objeto.
/// </summary>
public class LogoAnimado : MonoBehaviour
{
    public float duracionAparicion = 0.8f;
    public float velocidadGiro = 25f;           // grados por segundo
    public float alturaFlotar = 0.006f;         // metros (la tarjeta mide ~10 cm)
    public float velocidadFlotar = 1.6f;
    public float velocidadLatido = 3f;

    [Header("Controles (los usa la interfaz de RA)")]
    public bool girando = true;
    [Range(0.4f, 3f)] public float escalaUsuario = 1f;

    Transform modelo;
    Vector3 escalaFinal, posicionBase;
    Quaternion rotacionInicial;
    float tiempo;
    readonly List<(Material mat, Color color)> leds = new List<(Material, Color)>();

    void Start()
    {
        modelo = transform.childCount > 0 ? transform.GetChild(0) : transform;
        escalaFinal = modelo.localScale;
        posicionBase = modelo.localPosition;
        rotacionInicial = modelo.localRotation;
        modelo.localScale = Vector3.zero;

        foreach (var r in GetComponentsInChildren<Renderer>())
        {
            if (!r.name.Contains("Barra_Luz") && !r.name.Contains("Btn_")) continue;
            var m = r.material; // copia solo para este logo
            leds.Add((m, m.HasProperty("_BaseColor") ? m.GetColor("_BaseColor") : m.color));
        }
    }

    /// Vuelve a reproducir la aparición (se llama cada vez que se detecta la tarjeta).
    public void Reiniciar() => tiempo = 0f;

    /// Gira el modelo a mano (grados, positivo = a la derecha).
    public void Girar(float grados)
    {
        if (modelo != null) modelo.Rotate(Vector3.up, -grados, Space.Self);
    }

    /// Cambia el tamaño (factor sobre el actual), dentro de un rango razonable.
    public void Escalar(float factor) => escalaUsuario = Mathf.Clamp(escalaUsuario * factor, 0.4f, 3f);

    /// Vuelve a la posición, tamaño y giro originales.
    public void Restablecer()
    {
        escalaUsuario = 1f;
        girando = true;
        if (modelo != null) modelo.localRotation = rotacionInicial;
        tiempo = 0f;
    }

    void Update()
    {
        tiempo += Time.deltaTime;

        // 1. Aparición con rebote (ease-out-back)
        float t = Mathf.Clamp01(tiempo / duracionAparicion);
        const float c1 = 1.70158f, c3 = c1 + 1f;
        float rebote = 1f + c3 * Mathf.Pow(t - 1f, 3) + c1 * Mathf.Pow(t - 1f, 2);
        modelo.localScale = escalaFinal * rebote * escalaUsuario;

        // 2. Flotar y girar
        modelo.localPosition = posicionBase + Vector3.up * (Mathf.Sin(tiempo * velocidadFlotar) * 0.5f + 0.5f) * alturaFlotar;
        if (girando) modelo.Rotate(Vector3.up, velocidadGiro * Time.deltaTime, Space.Self);

        // 3. LEDs que laten
        float brillo = 0.75f + 0.35f * (Mathf.Sin(tiempo * velocidadLatido) * 0.5f + 0.5f);
        foreach (var (mat, color) in leds)
        {
            var c = color * brillo; c.a = color.a;
            if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", c); else mat.color = c;
        }
    }
}
