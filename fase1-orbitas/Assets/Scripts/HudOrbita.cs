using UnityEngine;

// Escribe en pantalla, arriba a la izquierda, qué órbita es y cómo viene la simulación.
//
// Usa IMGUI, la interfaz "inmediata" de Unity: no hay objetos de UI en la escena. Unity llama
// a OnGUI varias veces por cuadro y ahí mismo se dibuja todo, con llamadas como GUI.Label.
// Es poco eficiente para un juego de verdad, pero ideal para mostrar números de depuración.
//
// Va en el mismo objeto que Satelite (RequireComponent lo garantiza) y solo lee sus datos.
[RequireComponent(typeof(Satelite))]
public class HudOrbita : MonoBehaviour
{
    Satelite satelite;
    GUIStyle estilo;

    void Awake()
    {
        satelite = GetComponent<Satelite>();
    }

    void OnGUI()
    {
        // El estilo se arma acá adentro porque GUI.skin solo existe durante OnGUI.
        if (estilo == null)
        {
            estilo = new GUIStyle(GUI.skin.label) { fontSize = 20 };
            estilo.normal.textColor = Color.white;
        }

        GUI.Label(new Rect(15, 10, 600, 200), Texto(), estilo);
    }

    string Texto()
    {
        Vector3 posicion = satelite.Posicion;
        Vector3 velocidad = satelite.Velocidad;
        float masa = satelite.MasaPlaneta;

        // El tipo de órbita sale de las condiciones de lanzamiento: es lo que la física dice que
        // tiene que pasar. La energía y la excentricidad, en cambio, se recalculan en cada cuadro
        // con el estado actual: en una simulación perfecta no cambiarían nunca, así que lo que
        // se muevan muestra el error del integrador.
        string texto = "Órbita: " + Nombre(satelite.TipoDeOrbita);

        if (satelite.Choco)
            texto += "  —  chocó contra el planeta";

        texto += "\nEnergía: " + FisicaOrbital.Energia(posicion, velocidad, masa).ToString("F2")
               + "  (inicial: " + satelite.EnergiaInicial.ToString("F2") + ")";
        texto += "\nExcentricidad: " + FisicaOrbital.Excentricidad(posicion, velocidad, masa).ToString("F3");
        texto += "\nDistancia: " + posicion.magnitude.ToString("F2")
               + "    Velocidad: " + velocidad.magnitude.ToString("F2");

        return texto;
    }

    static string Nombre(TipoOrbita tipo)
    {
        switch (tipo)
        {
            case TipoOrbita.Circular: return "circular";
            case TipoOrbita.Eliptica: return "elíptica";
            case TipoOrbita.Escape: return "escape";
            default: return "choque";
        }
    }
}
