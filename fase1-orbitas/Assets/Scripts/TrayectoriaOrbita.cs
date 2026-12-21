using UnityEngine;

// Dibuja dos líneas para el satélite:
//   - la estela: por dónde ya pasó (amarilla, se va borrando);
//   - la predicción: por dónde va a pasar (blanca, tenue).
//
// Si el integrador es bueno, el satélite recorre la línea blanca y la estela queda encima.
// Con Euler explícito la predicción ya muestra la espiral antes de que ocurra.
//
// Los dos componentes de dibujo se crean por código al arrancar, así no hay nada que
// configurar a mano en el editor.
[RequireComponent(typeof(Satelite))]
public class TrayectoriaOrbita : MonoBehaviour
{
    // Tope de puntos de la predicción. Con el paso de 0,02 son 60 unidades de tiempo:
    // casi 10 vueltas de la órbita circular. Solo se usa entero si la órbita no se cierra antes.
    const int MaximoDePuntos = 3000;

    Satelite satelite;
    TrailRenderer estela;
    LineRenderer prediccion;
    readonly Vector3[] puntos = new Vector3[MaximoDePuntos];

    void Start()
    {
        satelite = GetComponent<Satelite>();

        // Un material sin luces ni sombras, que respeta el color y la transparencia de cada línea.
        var material = new Material(Shader.Find("Sprites/Default"));
        Color amarillo = new Color(0.95f, 0.75f, 0.2f);

        // TrailRenderer: Unity va guardando las posiciones por las que pasa el objeto y las une.
        // "time" es cuántos segundos (reales, no de simulación) tarda en borrarse cada tramo.
        estela = gameObject.AddComponent<TrailRenderer>();
        estela.material = material;
        estela.time = 15f;
        estela.startWidth = 0.15f;
        estela.endWidth = 0f;
        estela.startColor = amarillo;
        estela.endColor = new Color(amarillo.r, amarillo.g, amarillo.b, 0f);   // se desvanece hacia la cola

        // LineRenderer: une con segmentos una lista de puntos que le pasamos nosotros.
        // useWorldSpace = true: los puntos son posiciones del mundo, no relativas al satélite.
        prediccion = gameObject.AddComponent<LineRenderer>();
        prediccion.material = material;
        prediccion.useWorldSpace = true;
        prediccion.startWidth = 0.06f;
        prediccion.endWidth = 0.06f;
        prediccion.startColor = new Color(1f, 1f, 1f, 0.45f);
        prediccion.endColor = new Color(1f, 1f, 1f, 0.45f);

        satelite.Reiniciado += BorrarEstela;
    }

    void OnDestroy()
    {
        // Quien se anota en un evento tiene que desanotarse al irse.
        if (satelite != null)
            satelite.Reiniciado -= BorrarEstela;
    }

    // Al reiniciar, el satélite salta de golpe al punto de salida. Sin esto, la estela
    // uniría con una recta el lugar donde estaba y el lugar nuevo.
    void BorrarEstela()
    {
        estela.Clear();
    }

    // Update corre una vez por cuadro dibujado. La predicción se recalcula entera cada vez,
    // desde donde está el satélite ahora: son a lo sumo 3000 pasos, nada para una PC.
    void Update()
    {
        if (satelite.Choco)
        {
            prediccion.positionCount = 0;   // ya no hay futuro que mostrar
            return;
        }

        float dt = Time.fixedDeltaTime;

        // Si la órbita es cerrada alcanza con dibujar una vuelta: el resto se repite.
        // Si escapa, el período es infinito y se usa el tope.
        int pasos = MaximoDePuntos - 1;
        float periodo = FisicaOrbital.Periodo(satelite.Posicion, satelite.Velocidad, satelite.MasaPlaneta);
        if (periodo < pasos * dt)
            pasos = Mathf.CeilToInt(periodo / dt);

        int cantidad = FisicaOrbital.Predecir(satelite.Integrador, satelite.Posicion, satelite.Velocidad,
            satelite.MasaPlaneta, dt, pasos, satelite.RadioPlaneta, puntos);

        prediccion.positionCount = cantidad;
        prediccion.SetPositions(puntos);
    }
}
