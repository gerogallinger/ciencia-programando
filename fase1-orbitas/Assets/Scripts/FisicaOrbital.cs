using UnityEngine;

// Las fórmulas de la gravedad, sin nada de Unity alrededor (no es un MonoBehaviour):
// son funciones puras, que reciben números y devuelven números. Por eso se pueden
// probar con tests sin abrir ninguna escena.
//
// Suposiciones de toda la Fase 1:
// - El planeta está quieto en el origen (0, 0, 0) y es muchísimo más pesado que el satélite,
//   así que el satélite no lo mueve.
// - Unidades de simulación: G = 1. Con M = 1000 y r = 10 salen números cómodos.
public static class FisicaOrbital
{
    // Constante de gravitación universal. En el mundo real vale 6,674 × 10⁻¹¹ m³/(kg·s²);
    // acá la fijamos en 1 y elegimos las masas y distancias a nuestra conveniencia.
    public const float G = 1f;

    // Cuánto acelera la gravedad a un cuerpo que está a una distancia r del centro del planeta.
    //
    //   Ley de gravitación de Newton:  F = G·M·m / r²   (fuerza entre el planeta M y el satélite m)
    //   Segunda ley de Newton:         F = m·a
    //   Igualando y simplificando m:   a = G·M / r²
    //
    // La masa del satélite se cancela: una pluma y un martillo caen igual (si no hay aire).
    public static float MagnitudAceleracion(float masaPlaneta, float distancia)
    {
        return G * masaPlaneta / (distancia * distancia);
    }

    // La misma aceleración, pero como vector: además del tamaño, dice hacia dónde empuja.
    // Siempre apunta desde el satélite hacia el planeta (el origen), o sea, en la dirección −posición.
    //
    //   a = −(G·M / r²) · (posición / r)
    //        └ tamaño ┘   └ dirección: vector de largo 1 que apunta hacia afuera ┘
    public static Vector3 Aceleracion(Vector3 posicion, float masaPlaneta)
    {
        float distancia = posicion.magnitude;

        // En el centro exacto del planeta la fórmula divide por cero. Devolvemos cero
        // para que un caso raro no llene la simulación de NaN ("no es un número").
        if (distancia < 1e-6f)
            return Vector3.zero;

        Vector3 haciaAfuera = posicion / distancia;
        return -MagnitudAceleracion(masaPlaneta, distancia) * haciaAfuera;
    }

    // Velocidad que hay que tener, de costado, para dar vueltas en un círculo de radio r.
    //
    // Girar en círculo exige una aceleración hacia el centro de v²/r (aceleración centrípeta).
    // Si justo la gravedad aporta eso, el satélite "cae" todo el tiempo pero nunca se acerca:
    //
    //   v²/r = G·M / r²   →   v = √(G·M / r)
    //
    // Más lejos del planeta, la velocidad circular es menor.
    public static float VelocidadCircular(float masaPlaneta, float distancia)
    {
        return Mathf.Sqrt(G * masaPlaneta / distancia);
    }

    // Velocidad mínima para irse y no volver nunca, partiendo de una distancia r.
    //
    // Sale de la energía por unidad de masa:  E = v²/2 − G·M/r
    //   v²/2    es la energía cinética (la del movimiento)
    //   −G·M/r  es la energía potencial (negativa: estamos "dentro del pozo" del planeta)
    // Escapar es salir del pozo con lo justo, es decir, E = 0:
    //
    //   v²/2 = G·M/r   →   v = √(2·G·M / r) = √2 · v_circular
    //
    // No importa hacia dónde apunte la velocidad (mientras no choque con el planeta).
    public static float VelocidadEscape(float masaPlaneta, float distancia)
    {
        return Mathf.Sqrt(2f * G * masaPlaneta / distancia);
    }

    // ---------- Integradores ----------
    //
    // La gravedad nos da la aceleración en cada punto, pero lo que queremos es la trayectoria.
    // No hay que resolver ninguna ecuación: avanzamos de a pasitos de tiempo dt, suponiendo que
    // durante cada pasito la aceleración casi no cambia. Eso es "integrar numéricamente".
    // Cuanto más chico el dt, más se parece el resultado a la órbita real.

    // Euler semi-implícito (o "simpléctico"): un paso de tiempo dt.
    //
    //   1) velocidad += aceleración · dt     (la gravedad cambia la velocidad)
    //   2) posición  += velocidad · dt       (con la velocidad NUEVA, recién calculada)
    //
    // El orden importa. Si la posición usara la velocidad vieja sería el Euler "explícito",
    // que en cada paso gana un poquito de energía y hace que la órbita se abra en espiral.
    // Con este orden el error de energía oscila pero no se acumula, y la órbita queda cerrada.
    public static void PasoEulerSemiImplicito(ref Vector3 posicion, ref Vector3 velocidad, float masaPlaneta, float dt)
    {
        velocidad += Aceleracion(posicion, masaPlaneta) * dt;
        posicion += velocidad * dt;
    }

    // Euler explícito: el más intuitivo y el peor de los tres.
    //
    //   1) posición  += velocidad · dt       (con la velocidad VIEJA)
    //   2) velocidad += aceleración · dt     (con la aceleración del punto de partida)
    //
    // Durante todo el paso avanza en línea recta, por la tangente. Como la órbita real se curva
    // hacia el planeta, cada paso termina un poquito más afuera de donde debería, y ese error
    // siempre va para el mismo lado: la energía crece paso a paso y la órbita se abre en espiral.
    // Está acá para ver el problema, no para usarlo.
    public static void PasoEulerExplicito(ref Vector3 posicion, ref Vector3 velocidad, float masaPlaneta, float dt)
    {
        Vector3 aceleracion = Aceleracion(posicion, masaPlaneta);
        posicion += velocidad * dt;
        velocidad += aceleracion * dt;
    }

    // Velocity Verlet: el más preciso de los tres, y casi igual de simple.
    //
    //   1) posición  += velocidad · dt + ½ · a0 · dt²    (a0 = aceleración donde estaba)
    //   2) a1 = aceleración en la posición nueva
    //   3) velocidad += ½ · (a0 + a1) · dt               (promedio del principio y del final)
    //
    // El término ½·a·dt² es el de la caída libre del colegio (x = x0 + v·t + ½·a·t²): tiene en cuenta
    // que la trayectoria se curva dentro del paso. Y la velocidad usa el promedio de las dos
    // aceleraciones en vez de una sola. Resultado: si el dt se achica a la mitad, el error baja
    // a la cuarta parte (en los Euler, solo a la mitad). Tampoco acumula energía.
    public static void PasoVelocityVerlet(ref Vector3 posicion, ref Vector3 velocidad, float masaPlaneta, float dt)
    {
        Vector3 aceleracionInicial = Aceleracion(posicion, masaPlaneta);
        posicion += velocidad * dt + 0.5f * aceleracionInicial * dt * dt;

        Vector3 aceleracionFinal = Aceleracion(posicion, masaPlaneta);
        velocidad += 0.5f * (aceleracionInicial + aceleracionFinal) * dt;
    }

    // Da un paso con el integrador elegido. Lo usa Satelite, que deja elegirlo en el Inspector.
    public static void Paso(Integrador integrador, ref Vector3 posicion, ref Vector3 velocidad, float masaPlaneta, float dt)
    {
        switch (integrador)
        {
            case Integrador.EulerExplicito:
                PasoEulerExplicito(ref posicion, ref velocidad, masaPlaneta, dt);
                break;
            case Integrador.VelocityVerlet:
                PasoVelocityVerlet(ref posicion, ref velocidad, masaPlaneta, dt);
                break;
            default:
                PasoEulerSemiImplicito(ref posicion, ref velocidad, masaPlaneta, dt);
                break;
        }
    }

    // Da varios pasos seguidos, todos del mismo tamaño dt. Sirve para acelerar el tiempo.
    //
    // Para que la simulación vaya 10 veces más rápido hay dos caminos:
    //   a) un solo paso con dt 10 veces más grande: barato, pero el error de cada paso crece con el dt
    //      (el satélite "corta camino" por tramos rectos más largos) y la órbita se deforma;
    //   b) 10 pasos con el dt de siempre: cuesta 10 veces más cuentas, pero la precisión no cambia.
    // Usamos (b). El costo es insignificante: cada paso son unas pocas sumas y multiplicaciones.
    public static void Avanzar(Integrador integrador, ref Vector3 posicion, ref Vector3 velocidad, float masaPlaneta, float dt, int subpasos)
    {
        for (int i = 0; i < subpasos; i++)
            Paso(integrador, ref posicion, ref velocidad, masaPlaneta, dt);
    }
}

// Las tres maneras de avanzar un paso de tiempo. Unity lo muestra como un desplegable en el Inspector.
public enum Integrador
{
    EulerExplicito,
    EulerSemiImplicito,
    VelocityVerlet,
}
