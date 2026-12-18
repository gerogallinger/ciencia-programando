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

    // Energía por unidad de masa: E = v²/2 − GM/r (cinética + potencial).
    static float Energia(Vector3 posicion, Vector3 velocidad)
    {
        return velocidad.sqrMagnitude / 2f - FisicaOrbital.G * Masa / posicion.magnitude;
    }
}
