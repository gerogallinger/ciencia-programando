using NUnit.Framework;
using UnityEngine;

// Tests de los integradores: las funciones que hacen avanzar la posición y la velocidad
// un pasito de tiempo dt. Arrancan siempre de una órbita circular: r = 10 y v = 10.
public class IntegradoresTests
{
    const float Masa = 1000f;
    const float Radio = 10f;
    const float Dt = 0.02f;                          // el paso por defecto del FixedUpdate de Unity

    // Una vuelta completa: T = 2πr / v = 2π·10 / 10 ≈ 6,28 → unos 314 pasos de 0,02.
    const int PasosPorVuelta = 314;

    [Test]
    public void Euler_semi_implicito_actualiza_primero_la_velocidad_y_despues_la_posicion()
    {
        Vector3 posicion = new Vector3(10f, 0f, 0f);
        Vector3 velocidad = new Vector3(0f, 10f, 0f);

        FisicaOrbital.PasoEulerSemiImplicito(ref posicion, ref velocidad, Masa, 0.1f);

        // Aceleración en (10, 0, 0): (−10, 0, 0).
        // 1) velocidad nueva = (0, 10, 0) + (−10, 0, 0)·0,1 = (−1, 10, 0)
        // 2) posición nueva  = (10, 0, 0) + (−1, 10, 0)·0,1 = (9,9; 1; 0)   ← usa la velocidad NUEVA
        Assert.AreEqual(-1f, velocidad.x, 1e-4f);
        Assert.AreEqual(10f, velocidad.y, 1e-4f);
        Assert.AreEqual(9.9f, posicion.x, 1e-4f);
        Assert.AreEqual(1f, posicion.y, 1e-4f);
    }

    [Test]
    public void Euler_semi_implicito_mantiene_la_orbita_circular_durante_10_vueltas()
    {
        Vector3 posicion = new Vector3(Radio, 0f, 0f);
        Vector3 velocidad = new Vector3(0f, FisicaOrbital.VelocidadCircular(Masa, Radio), 0f);

        float radioMinimo = Radio;
        float radioMaximo = Radio;
        for (int paso = 0; paso < 10 * PasosPorVuelta; paso++)
        {
            FisicaOrbital.PasoEulerSemiImplicito(ref posicion, ref velocidad, Masa, Dt);
            radioMinimo = Mathf.Min(radioMinimo, posicion.magnitude);
            radioMaximo = Mathf.Max(radioMaximo, posicion.magnitude);
        }

        // No es perfecto (ningún integrador lo es), pero el radio no se escapa: queda dentro del 5 %.
        Assert.Greater(radioMinimo, Radio * 0.95f);
        Assert.Less(radioMaximo, Radio * 1.05f);
    }

    [Test]
    public void Euler_semi_implicito_no_gana_ni_pierde_energia_con_el_tiempo()
    {
        Vector3 posicion = new Vector3(Radio, 0f, 0f);
        Vector3 velocidad = new Vector3(0f, FisicaOrbital.VelocidadCircular(Masa, Radio), 0f);
        float energiaInicial = Energia(posicion, velocidad);        // 10²/2 − 1000/10 = −50

        for (int paso = 0; paso < 10 * PasosPorVuelta; paso++)
            FisicaOrbital.PasoEulerSemiImplicito(ref posicion, ref velocidad, Masa, Dt);

        // La energía oscila un poquito alrededor del valor real, pero no deriva: tras 10 vueltas
        // sigue a menos del 2 % de donde empezó.
        Assert.AreEqual(energiaInicial, Energia(posicion, velocidad), Mathf.Abs(energiaInicial) * 0.02f);
    }

    [Test]
    public void Euler_explicito_mueve_la_posicion_con_la_velocidad_vieja()
    {
        Vector3 posicion = new Vector3(10f, 0f, 0f);
        Vector3 velocidad = new Vector3(0f, 10f, 0f);

        FisicaOrbital.PasoEulerExplicito(ref posicion, ref velocidad, Masa, 0.1f);

        // posición nueva  = (10, 0, 0) + (0, 10, 0)·0,1 = (10, 1, 0)   ← usa la velocidad VIEJA
        // velocidad nueva = (0, 10, 0) + (−10, 0, 0)·0,1 = (−1, 10, 0)
        Assert.AreEqual(10f, posicion.x, 1e-4f);
        Assert.AreEqual(1f, posicion.y, 1e-4f);
        Assert.AreEqual(-1f, velocidad.x, 1e-4f);
        Assert.AreEqual(10f, velocidad.y, 1e-4f);
    }

    [Test]
    public void Euler_explicito_gana_energia_y_la_orbita_se_abre_en_espiral()
    {
        Vector3 posicion = new Vector3(Radio, 0f, 0f);
        Vector3 velocidad = new Vector3(0f, FisicaOrbital.VelocidadCircular(Masa, Radio), 0f);
        float energiaInicial = Energia(posicion, velocidad);

        for (int paso = 0; paso < 10 * PasosPorVuelta; paso++)
            FisicaOrbital.PasoEulerExplicito(ref posicion, ref velocidad, Masa, Dt);

        // Este test documenta el defecto: después de 10 vueltas el satélite está bastante más lejos
        // y con más energía que al empezar, aunque nada lo empujó. Es error numérico puro.
        Assert.Greater(posicion.magnitude, Radio * 1.2f);
        Assert.Greater(Energia(posicion, velocidad), energiaInicial * 0.9f);    // −45 es "más" que −50
    }

    [Test]
    public void Velocity_Verlet_promedia_la_aceleracion_del_principio_y_del_final_del_paso()
    {
        Vector3 posicion = new Vector3(10f, 0f, 0f);
        Vector3 velocidad = new Vector3(0f, 10f, 0f);

        FisicaOrbital.PasoVelocityVerlet(ref posicion, ref velocidad, Masa, 0.1f);

        // a0 = (−10, 0, 0)
        // posición nueva = (10, 0, 0) + (0, 10, 0)·0,1 + ½·(−10, 0, 0)·0,1² = (9,95; 1; 0)
        // a1 = aceleración en la posición nueva ≈ (−9,9496; −1,0000; 0)
        // velocidad nueva = (0, 10, 0) + ½·(a0 + a1)·0,1 ≈ (−0,9975; 9,9500; 0)
        Assert.AreEqual(9.95f, posicion.x, 1e-3f);
        Assert.AreEqual(1f, posicion.y, 1e-3f);
        Assert.AreEqual(-0.9975f, velocidad.x, 1e-3f);
        Assert.AreEqual(9.95f, velocidad.y, 1e-3f);
    }

    [Test]
    public void Velocity_Verlet_es_mas_preciso_que_Euler_semi_implicito()
    {
        float desvioSemiImplicito = MayorDesvioDelRadio(Integrador.EulerSemiImplicito);
        float desvioVerlet = MayorDesvioDelRadio(Integrador.VelocityVerlet);

        // Con el mismo dt, Verlet se aparta del círculo ideal mucho menos (acá, menos del 0,5 %).
        Assert.Less(desvioVerlet, desvioSemiImplicito);
        Assert.Less(desvioVerlet, Radio * 0.005f);
    }

    [Test]
    public void Paso_usa_el_integrador_que_se_le_pide()
    {
        foreach (Integrador integrador in System.Enum.GetValues(typeof(Integrador)))
        {
            Vector3 posicion = new Vector3(10f, 0f, 0f);
            Vector3 velocidad = new Vector3(0f, 10f, 0f);
            Vector3 posicionEsperada = posicion;
            Vector3 velocidadEsperada = velocidad;

            FisicaOrbital.Paso(integrador, ref posicion, ref velocidad, Masa, 0.1f);

            if (integrador == Integrador.EulerExplicito)
                FisicaOrbital.PasoEulerExplicito(ref posicionEsperada, ref velocidadEsperada, Masa, 0.1f);
            else if (integrador == Integrador.EulerSemiImplicito)
                FisicaOrbital.PasoEulerSemiImplicito(ref posicionEsperada, ref velocidadEsperada, Masa, 0.1f);
            else
                FisicaOrbital.PasoVelocityVerlet(ref posicionEsperada, ref velocidadEsperada, Masa, 0.1f);

            Assert.AreEqual(posicionEsperada, posicion, integrador.ToString());
            Assert.AreEqual(velocidadEsperada, velocidad, integrador.ToString());
        }
    }

    [Test]
    public void Avanzar_con_N_subpasos_es_lo_mismo_que_dar_N_pasos_seguidos()
    {
        Vector3 posicion = new Vector3(Radio, 0f, 0f);
        Vector3 velocidad = new Vector3(0f, 10f, 0f);
        Vector3 posicionEsperada = posicion;
        Vector3 velocidadEsperada = velocidad;

        FisicaOrbital.Avanzar(Integrador.EulerSemiImplicito, ref posicion, ref velocidad, Masa, Dt, 10);

        for (int i = 0; i < 10; i++)
            FisicaOrbital.PasoEulerSemiImplicito(ref posicionEsperada, ref velocidadEsperada, Masa, Dt);

        Assert.AreEqual(posicionEsperada, posicion);
        Assert.AreEqual(velocidadEsperada, velocidad);
    }

    [Test]
    public void Con_escala_de_tiempo_x10_por_subpasos_la_orbita_sigue_cerrada()
    {
        Vector3 posicion = new Vector3(Radio, 0f, 0f);
        Vector3 velocidad = new Vector3(0f, FisicaOrbital.VelocidadCircular(Masa, Radio), 0f);

        // 314 "FixedUpdate" a x10 = 10 vueltas simuladas en el tiempo de una.
        float mayorDesvio = 0f;
        for (int cuadro = 0; cuadro < PasosPorVuelta; cuadro++)
        {
            FisicaOrbital.Avanzar(Integrador.EulerSemiImplicito, ref posicion, ref velocidad, Masa, Dt, 10);
            mayorDesvio = Mathf.Max(mayorDesvio, Mathf.Abs(posicion.magnitude - Radio));
        }

        Assert.Less(mayorDesvio, Radio * 0.05f);
    }

    [Test]
    public void Agrandar_el_dt_en_vez_de_usar_subpasos_deforma_la_orbita()
    {
        // La forma "fácil" de acelerar el tiempo: un solo paso 10 veces más largo (dt = 0,2).
        Vector3 posicion = new Vector3(Radio, 0f, 0f);
        Vector3 velocidad = new Vector3(0f, FisicaOrbital.VelocidadCircular(Masa, Radio), 0f);

        float desvioPasoGrande = 0f;
        for (int cuadro = 0; cuadro < PasosPorVuelta; cuadro++)
        {
            FisicaOrbital.PasoEulerSemiImplicito(ref posicion, ref velocidad, Masa, Dt * 10f);
            desvioPasoGrande = Mathf.Max(desvioPasoGrande, Mathf.Abs(posicion.magnitude - Radio));
        }

        // Recorre el mismo tiempo simulado que con subpasos, pero se aparta del círculo
        // varias veces más: el error de cada paso crece con el tamaño del dt.
        float desvioSubpasos = MayorDesvioDelRadio(Integrador.EulerSemiImplicito);
        Assert.Greater(desvioPasoGrande, desvioSubpasos * 3f);
    }

    // Simula 10 vueltas de la órbita circular y devuelve cuánto se apartó el radio de su valor ideal.
    static float MayorDesvioDelRadio(Integrador integrador)
    {
        Vector3 posicion = new Vector3(Radio, 0f, 0f);
        Vector3 velocidad = new Vector3(0f, FisicaOrbital.VelocidadCircular(Masa, Radio), 0f);

        float mayorDesvio = 0f;
        for (int paso = 0; paso < 10 * PasosPorVuelta; paso++)
        {
            FisicaOrbital.Paso(integrador, ref posicion, ref velocidad, Masa, Dt);
            mayorDesvio = Mathf.Max(mayorDesvio, Mathf.Abs(posicion.magnitude - Radio));
        }
        return mayorDesvio;
    }

    // Energía por unidad de masa: E = v²/2 − GM/r (cinética + potencial).
    static float Energia(Vector3 posicion, Vector3 velocidad)
    {
        return velocidad.sqrMagnitude / 2f - FisicaOrbital.G * Masa / posicion.magnitude;
    }
}
