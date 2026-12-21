using UnityEngine;

// Mueve el satélite alrededor del planeta con nuestra propia física (no la de Unity).
//
// Es un MonoBehaviour: un componente que se le pega a un objeto de la escena. Unity llama
// solo a sus métodos: Awake una vez al arrancar, y FixedUpdate a intervalos fijos de tiempo.
//
// Los campos [SerializeField] aparecen en el Inspector (seleccionando "Satelite" en la escena)
// y se pueden cambiar ahí sin tocar el código. Con Play en marcha se manejan desde el panel
// en pantalla (PanelDeControl), que usa las propiedades públicas de más abajo.
public class Satelite : MonoBehaviour
{
    [Tooltip("Masa del planeta, M. Con G = 1 y M = 1000, a distancia 10 la velocidad circular es 10.")]
    [SerializeField] float masaPlaneta = 1000f;

    [Tooltip("Distancia inicial al centro del planeta, r. El satélite arranca a la derecha, sobre el eje X.")]
    [SerializeField] float distanciaInicial = 10f;

    [Tooltip("Velocidad inicial, hacia arriba (eje Y). 10 = circular; entre 10 y 14,14 = elíptica; 14,14 o más = escape.")]
    [SerializeField] float velocidadInicial = 10f;

    [Tooltip("Cómo se calcula cada paso. El Euler explícito se abre en espiral; los otros dos mantienen la órbita.")]
    [SerializeField] Integrador integrador = Integrador.EulerSemiImplicito;

    [Tooltip("Radio del planeta. Tiene que coincidir con el tamaño de la esfera Planeta (escala 4 = radio 2).")]
    [SerializeField] float radioPlaneta = 2f;

    [Tooltip("Cuántas veces más rápido corre el tiempo. Se logra dando esa cantidad de pasos chicos por cada FixedUpdate.")]
    [Range(1, 100)]
    [SerializeField] int escalaDeTiempo = 1;

    // Estado de la simulación: dónde está el satélite y a qué velocidad va.
    // El planeta está en el origen, así que la posición también es el vector planeta → satélite.
    Vector3 posicion;
    Vector3 velocidad;

    public Vector3 Posicion => posicion;
    public Vector3 Velocidad => velocidad;
    public float MasaPlaneta => masaPlaneta;
    public float RadioPlaneta => radioPlaneta;

    // Condiciones de lanzamiento. Cambiarlas no mueve al satélite: valen recién al llamar a Reiniciar.
    public float DistanciaInicial { get => distanciaInicial; set => distanciaInicial = value; }
    public float VelocidadInicial { get => velocidadInicial; set => velocidadInicial = value; }

    // Estos dos se pueden cambiar en pleno vuelo: se leen en cada FixedUpdate.
    public Integrador Integrador { get => integrador; set => integrador = value; }
    public int EscalaDeTiempo { get => escalaDeTiempo; set => escalaDeTiempo = Mathf.Clamp(value, 1, 100); }

    // Evento: una lista de métodos de otros componentes a los que avisar cuando el satélite
    // vuelve al punto de salida. Lo usa la estela, que tiene que borrarse en ese momento.
    public event System.Action Reiniciado;

    // Qué órbita corresponde a las condiciones de lanzamiento, y con cuánta energía salió.
    // Se calculan una sola vez, al arrancar: son el "pronóstico" contra el que comparar la simulación.
    public TipoOrbita TipoDeOrbita { get; private set; }
    public float EnergiaInicial { get; private set; }

    // Pasa a true cuando el satélite toca el planeta. Desde ahí queda quieto.
    public bool Choco { get; private set; }

    // Awake corre antes que el Start de cualquier otro componente. Así, cuando la estela y el HUD
    // arrancan, el satélite ya está en su lugar de salida.
    void Awake()
    {
        Reiniciar();
    }

    // Vuelve a lanzar el satélite con las condiciones iniciales que haya en ese momento.
    public void Reiniciar()
    {
        // Condiciones iniciales: a la derecha del planeta y moviéndose hacia arriba.
        // La velocidad es perpendicular a la línea que une planeta y satélite; con el valor
        // justo (la velocidad circular) eso da un círculo, que se recorre en sentido antihorario.
        posicion = new Vector3(distanciaInicial, 0f, 0f);
        velocidad = new Vector3(0f, velocidadInicial, 0f);
        transform.position = posicion;

        TipoDeOrbita = FisicaOrbital.Clasificar(posicion, velocidad, masaPlaneta, radioPlaneta);
        EnergiaInicial = FisicaOrbital.Energia(posicion, velocidad, masaPlaneta);
        Choco = false;

        Reiniciado?.Invoke();   // el "?." evita el error si nadie se anotó en el evento
    }

    // FixedUpdate corre siempre con el mismo paso de tiempo (Time.fixedDeltaTime, 0,02 s por defecto),
    // sin importar a cuántos cuadros por segundo se dibuje. Para simular física conviene eso:
    // con un paso que cambia de cuadro a cuadro, el error del integrador también cambiaría.
    //
    // La escala de tiempo no agranda el paso: repite el mismo paso chico varias veces (subpasos).
    // A diferencia de los valores iniciales, se puede cambiar con Play en marcha.
    void FixedUpdate()
    {
        if (Choco)
            return;

        Choco = FisicaOrbital.Avanzar(integrador, ref posicion, ref velocidad, masaPlaneta, Time.fixedDeltaTime, escalaDeTiempo, radioPlaneta);
        transform.position = posicion;
    }
}
