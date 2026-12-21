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
    //
    // Si se pasa el radio del planeta, después de cada paso revisa si el satélite quedó adentro.
    // En ese caso corta ahí y devuelve true ("chocó"). Hay que revisarlo paso por paso y no al final:
    // a x100 el satélite podría atravesar el planeta entero entre una revisión y la siguiente.
    // Con radio 0 (el valor por defecto) no hay planeta contra el que chocar.
    public static bool Avanzar(Integrador integrador, ref Vector3 posicion, ref Vector3 velocidad, float masaPlaneta, float dt, int subpasos, float radioPlaneta = 0f)
    {
        for (int i = 0; i < subpasos; i++)
        {
            Paso(integrador, ref posicion, ref velocidad, masaPlaneta, dt);

            if (posicion.magnitude < radioPlaneta)
                return true;
        }

        return false;
    }

    // ---------- Qué órbita es ----------
    //
    // Con solo saber dónde está el satélite y a qué velocidad va en un instante, se puede saber
    // cómo va a ser toda su trayectoria, sin simularla. Alcanzan dos cantidades que la gravedad
    // no cambia nunca: la energía y el momento angular.

    // Energía por unidad de masa (o sea, sin multiplicar por la masa del satélite, que no influye).
    //
    //   E = v²/2 − G·M/r
    //       └ cinética: la del movimiento
    //              └ potencial: negativa, y más negativa cuanto más cerca del planeta
    //
    // A lo largo de la órbita las dos partes se intercambian (cerca del planeta va más rápido,
    // lejos va más lento), pero la suma no cambia. El signo decide el destino:
    //   E < 0  → no le alcanza para salir del pozo: queda atado, dando vueltas.
    //   E ≥ 0  → le sobra velocidad: se va y no vuelve.
    // Si en la simulación la energía cambia, es error del integrador (ver Euler explícito).
    public static float Energia(Vector3 posicion, Vector3 velocidad, float masaPlaneta)
    {
        return 0.5f * velocidad.sqrMagnitude - G * masaPlaneta / posicion.magnitude;
    }

    // Excentricidad: un número que dice qué forma tiene la órbita.
    //
    //   e = 0          círculo
    //   0 < e < 1      elipse, más estirada cuanto más cerca de 1
    //   e = 1          parábola (escapa con lo justo)
    //   e > 1          hipérbola (escapa con velocidad de sobra)
    //
    // Se calcula con la energía E y el momento angular h:
    //
    //   h = |posición × velocidad|          (producto vectorial)
    //   e = √(1 + 2·E·h² / (G·M)²)
    //
    // El momento angular mide cuánto "gira" el satélite alrededor del planeta: es la distancia
    // por la parte de la velocidad que va de costado. La gravedad tira siempre hacia el centro,
    // nunca de costado, así que no lo puede cambiar (es la segunda ley de Kepler).
    public static float Excentricidad(Vector3 posicion, Vector3 velocidad, float masaPlaneta)
    {
        float gm = G * masaPlaneta;
        float energia = Energia(posicion, velocidad, masaPlaneta);
        float h = Vector3.Cross(posicion, velocidad).magnitude;

        // En un círculo perfecto lo de adentro de la raíz da exactamente 0, y por el redondeo
        // de los float puede quedar apenas negativo. Mathf.Max evita la raíz de un negativo.
        return Mathf.Sqrt(Mathf.Max(0f, 1f + 2f * energia * h * h / (gm * gm)));
    }

    // Periapsis: la distancia mínima al centro del planeta a lo largo de toda la órbita.
    //
    //   periapsis = h² / (G·M · (1 + e))
    //
    // Sirve para saber de antemano si el satélite va a chocar: si el periapsis es menor que el
    // radio del planeta, en algún momento la órbita pasa por adentro.
    // Si cae derecho (sin nada de velocidad de costado) h = 0 y el periapsis es 0: el centro.
    public static float Periapsis(Vector3 posicion, Vector3 velocidad, float masaPlaneta)
    {
        float h = Vector3.Cross(posicion, velocidad).magnitude;
        float e = Excentricidad(posicion, velocidad, masaPlaneta);

        return h * h / (G * masaPlaneta * (1f + e));
    }

    // Por debajo de esta excentricidad llamamos "circular" a la órbita. Un círculo exacto (e = 0)
    // no existe ni en la simulación ni en la realidad: la órbita de la Tierra tiene e = 0,017.
    public const float ExcentricidadMaximaCircular = 0.01f;

    // Dice en cuál de los cuatro casos cae la órbita, mirando solo un instante.
    public static TipoOrbita Clasificar(Vector3 posicion, Vector3 velocidad, float masaPlaneta, float radioPlaneta)
    {
        // Energía positiva o cero: se va. (Simplificación: no miramos si antes de irse pasa por
        // adentro del planeta; saliendo de costado, como en la escena, eso no ocurre.)
        if (Energia(posicion, velocidad, masaPlaneta) >= 0f)
            return TipoOrbita.Escape;

        // Queda atado, pero la órbita atraviesa el planeta.
        if (Periapsis(posicion, velocidad, masaPlaneta) < radioPlaneta)
            return TipoOrbita.Choque;

        if (Excentricidad(posicion, velocidad, masaPlaneta) < ExcentricidadMaximaCircular)
            return TipoOrbita.Circular;

        return TipoOrbita.Eliptica;
    }

    // Velocidad inicial que da cada tipo de órbita, saliendo de costado desde una distancia r.
    // Todas se expresan como múltiplos de la velocidad circular a esa distancia (vc):
    //
    //   circular   1,0 · vc    justo lo que pide el círculo
    //   elíptica   1,2 · vc    sobra un poco: se aleja y vuelve (e = 1,2² − 1 = 0,44)
    //   escape     1,6 · vc    por encima de √2 = 1,41 · vc, que es la de escape
    //   choque     0,3 · vc    falta mucho: cae, y el periapsis queda en apenas 0,05 · r
    //
    // Al ser proporciones, el preset sirve para cualquier distancia y cualquier masa.
    public static float VelocidadDePreset(TipoOrbita tipo, float masaPlaneta, float distancia)
    {
        float circular = VelocidadCircular(masaPlaneta, distancia);

        switch (tipo)
        {
            case TipoOrbita.Eliptica: return 1.2f * circular;
            case TipoOrbita.Escape: return 1.6f * circular;
            case TipoOrbita.Choque: return 0.3f * circular;
            default: return circular;
        }
    }

    // ---------- Mirar hacia adelante ----------

    // Cuánto tarda en dar una vuelta completa. Es la tercera ley de Kepler:
    //
    //   T = 2π · √(a³ / (G·M))
    //
    // "a" es el semieje mayor: la mitad del largo de la elipse (en un círculo, el radio).
    // Sale directo de la energía:  a = −G·M / (2·E).  Cuanta más energía, más grande la órbita.
    //
    // Lo notable: el período depende solo del tamaño (a), no de la forma. Una elipse muy
    // estirada y un círculo con el mismo semieje tardan exactamente lo mismo.
    //
    // Si la energía no es negativa el satélite se escapa y nunca completa una vuelta: infinito.
    public static float Periodo(Vector3 posicion, Vector3 velocidad, float masaPlaneta)
    {
        float gm = G * masaPlaneta;
        float energia = Energia(posicion, velocidad, masaPlaneta);

        if (energia >= 0f)
            return float.PositiveInfinity;

        float semieje = -gm / (2f * energia);
        return 2f * Mathf.PI * Mathf.Sqrt(semieje * semieje * semieje / gm);
    }

    // Calcula por dónde va a pasar el satélite en los próximos pasos, sin moverlo.
    //
    // No usa ninguna fórmula nueva: es la misma simulación, corrida por adelantado sobre una
    // copia de la posición y la velocidad (acá no llevan "ref", así que las originales no cambian).
    // Usa el mismo integrador y el mismo dt, de modo que predice exactamente lo que va a
    // pasar en pantalla, con los errores del integrador incluidos.
    //
    // Guarda la posición actual en puntos[0] y después una por paso. Devuelve cuántos puntos
    // escribió. Corta antes si el satélite entra al planeta o si se llena el arreglo.
    public static int Predecir(Integrador integrador, Vector3 posicion, Vector3 velocidad, float masaPlaneta, float dt, int pasos, float radioPlaneta, Vector3[] puntos)
    {
        puntos[0] = posicion;
        int cantidad = 1;

        while (cantidad <= pasos && cantidad < puntos.Length)
        {
            Paso(integrador, ref posicion, ref velocidad, masaPlaneta, dt);
            puntos[cantidad] = posicion;
            cantidad++;

            if (posicion.magnitude < radioPlaneta)
                break;
        }

        return cantidad;
    }
}

// Los cuatro destinos posibles de un satélite según cómo se lo lanza.
public enum TipoOrbita
{
    Circular,
    Eliptica,
    Escape,
    Choque,
}

// Las tres maneras de avanzar un paso de tiempo. Unity lo muestra como un desplegable en el Inspector.
public enum Integrador
{
    EulerExplicito,
    EulerSemiImplicito,
    VelocityVerlet,
}
