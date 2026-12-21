using UnityEngine;

// Panel en pantalla, arriba a la derecha, para manejar la simulación con Play en marcha:
// sliders de las condiciones de lanzamiento, escala de tiempo, integrador, presets y Reiniciar.
//
// Igual que el HUD, usa IMGUI. Cada control es una llamada que dibuja y, a la vez, devuelve
// el valor nuevo: un slider recibe el valor actual y devuelve dónde lo dejó el usuario;
// un botón devuelve true en el cuadro en que se lo aprieta. No hay eventos ni estado propio:
// el panel lee todo de Satelite y le escribe los cambios.
[RequireComponent(typeof(Satelite))]
public class PanelDeControl : MonoBehaviour
{
    const float Ancho = 300f;

    // En el mismo orden que el enum Integrador, porque el botón elegido se convierte por posición.
    static readonly string[] NombresDeIntegradores = { "Euler explícito", "Euler semi-implícito", "Velocity Verlet" };

    Satelite satelite;

    void Awake()
    {
        satelite = GetComponent<Satelite>();
    }

    void OnGUI()
    {
        GUI.skin.label.fontSize = 15;
        GUI.skin.button.fontSize = 15;

        // BeginArea delimita un rectángulo; adentro, GUILayout acomoda los controles uno debajo del otro.
        GUILayout.BeginArea(new Rect(Screen.width - Ancho - 10f, 10f, Ancho, 470f), GUI.skin.box);

        // --- Condiciones de lanzamiento: al tocarlas se relanza el satélite ---
        // Así, mientras se arrastra el slider, la línea de predicción muestra en vivo
        // cómo cambia la órbita.
        GUILayout.Label("Velocidad inicial: " + satelite.VelocidadInicial.ToString("F1"));
        float velocidad = GUILayout.HorizontalSlider(satelite.VelocidadInicial, 0f, 30f);

        GUILayout.Label("Distancia inicial: " + satelite.DistanciaInicial.ToString("F1"));
        float distancia = GUILayout.HorizontalSlider(satelite.DistanciaInicial, 4f, 16f);

        if (velocidad != satelite.VelocidadInicial || distancia != satelite.DistanciaInicial)
            Lanzar(velocidad, distancia);

        // --- Se pueden cambiar en pleno vuelo, sin relanzar ---
        GUILayout.Space(8f);
        GUILayout.Label("Escala de tiempo: x" + satelite.EscalaDeTiempo);
        satelite.EscalaDeTiempo = Mathf.RoundToInt(GUILayout.HorizontalSlider(satelite.EscalaDeTiempo, 1f, 100f));

        GUILayout.Space(8f);
        GUILayout.Label("Integrador");
        satelite.Integrador = (Integrador)GUILayout.SelectionGrid((int)satelite.Integrador, NombresDeIntegradores, 1);

        // --- Presets: ponen la velocidad que corresponde a la distancia elegida ---
        GUILayout.Space(8f);
        GUILayout.Label("Presets");
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Circular")) AplicarPreset(TipoOrbita.Circular);
        if (GUILayout.Button("Elíptica")) AplicarPreset(TipoOrbita.Eliptica);
        GUILayout.EndHorizontal();
        GUILayout.BeginHorizontal();
        if (GUILayout.Button("Escape")) AplicarPreset(TipoOrbita.Escape);
        if (GUILayout.Button("Choque")) AplicarPreset(TipoOrbita.Choque);
        GUILayout.EndHorizontal();

        GUILayout.Space(8f);
        if (GUILayout.Button("Reiniciar"))
            satelite.Reiniciar();

        GUILayout.EndArea();
    }

    // Calcula la velocidad del preset para la distancia actual y relanza.
    public void AplicarPreset(TipoOrbita tipo)
    {
        float velocidad = FisicaOrbital.VelocidadDePreset(tipo, satelite.MasaPlaneta, satelite.DistanciaInicial);
        Lanzar(velocidad, satelite.DistanciaInicial);
    }

    void Lanzar(float velocidad, float distancia)
    {
        satelite.VelocidadInicial = velocidad;
        satelite.DistanciaInicial = distancia;
        satelite.Reiniciar();
    }
}
