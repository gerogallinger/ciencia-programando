using NUnit.Framework;
using UnityEngine;

// Tests de la energía, la excentricidad y la clasificación de la órbita.
// Mismos números de siempre: G = 1, M = 1000, r = 10 → velocidad circular 10, de escape 14,14.
// El satélite arranca en (10, 0, 0) con la velocidad hacia arriba, igual que en la escena.
public class ClasificacionTests
{
    const float Masa = 1000f;
    const float RadioPlaneta = 2f;
    const float Dt = 0.02f;

    static readonly Vector3 Posicion = new Vector3(10f, 0f, 0f);

    static Vector3 HaciaArriba(float velocidad) => new Vector3(0f, velocidad, 0f);

    // ---------- Energía ----------

    [Test]
    public void Energia_EnOrbitaCircular_EsMenosLaMitadDeLaPotencial()
    {
        // E = v²/2 − GM/r = 100/2 − 1000/10 = 50 − 100 = −50
        float energia = FisicaOrbital.Energia(Posicion, HaciaArriba(10f), Masa);

        Assert.AreEqual(-50f, energia, 1e-3f);
    }

    [Test]
    public void Energia_ALaVelocidadDeEscape_EsCero()
    {
        float escape = FisicaOrbital.VelocidadEscape(Masa, 10f);

        float energia = FisicaOrbital.Energia(Posicion, HaciaArriba(escape), Masa);

        Assert.AreEqual(0f, energia, 1e-3f);
    }

    // ---------- Excentricidad ----------

    [Test]
    public void Excentricidad_EnOrbitaCircular_EsCero()
    {
        float e = FisicaOrbital.Excentricidad(Posicion, HaciaArriba(10f), Masa);

        Assert.AreEqual(0f, e, 1e-3f);
    }

    [Test]
    public void Excentricidad_ConVelocidad12_Es044()
    {
        // Saliendo de costado desde el punto más cercano: e = r·v²/GM − 1 = 10·144/1000 − 1 = 0,44
        float e = FisicaOrbital.Excentricidad(Posicion, HaciaArriba(12f), Masa);

        Assert.AreEqual(0.44f, e, 1e-3f);
    }

    [Test]
    public void Excentricidad_NoCambiaALoLargoDeLaOrbita()
    {
        // La excentricidad describe la forma de toda la órbita, no un punto: tiene que dar
        // lo mismo en la salida que un rato después, con el satélite en otro lugar.
        Vector3 posicion = Posicion;
        Vector3 velocidad = HaciaArriba(12f);

        FisicaOrbital.Avanzar(Integrador.VelocityVerlet, ref posicion, ref velocidad, Masa, Dt, 200);

        Assert.Greater(Vector3.Distance(posicion, Posicion), 5f, "el satélite tendría que haberse movido");
        Assert.AreEqual(0.44f, FisicaOrbital.Excentricidad(posicion, velocidad, Masa), 5e-3f);
    }

    // ---------- Periapsis (el punto más cercano al planeta) ----------

    [Test]
    public void Periapsis_SaliendoMasRapidoQueLaCircular_EsElPuntoDeSalida()
    {
        float periapsis = FisicaOrbital.Periapsis(Posicion, HaciaArriba(12f), Masa);

        Assert.AreEqual(10f, periapsis, 1e-2f);
    }

    [Test]
    public void Periapsis_SaliendoMasLento_QuedaMasCerca()
    {
        // Con v = 7: e = 1 − 0,49 = 0,51 y el punto de salida es el más lejano (apoapsis, 10).
        // Semieje a = 10 / (1 + e) = 6,62;  periapsis = a·(1 − e) = 3,245
        float periapsis = FisicaOrbital.Periapsis(Posicion, HaciaArriba(7f), Masa);

        Assert.AreEqual(3.245f, periapsis, 1e-2f);
    }

    // ---------- Clasificación ----------

    [TestCase(10f, TipoOrbita.Circular)]
    [TestCase(10.02f, TipoOrbita.Circular)]   // e = 0,004: redonda a simple vista
    [TestCase(10.5f, TipoOrbita.Eliptica)]    // e = 0,10
    [TestCase(12f, TipoOrbita.Eliptica)]
    [TestCase(7f, TipoOrbita.Eliptica)]       // periapsis 3,245: pasa por afuera del planeta (radio 2)
    [TestCase(14.2f, TipoOrbita.Escape)]      // apenas arriba de 14,14
    [TestCase(20f, TipoOrbita.Escape)]
    [TestCase(3f, TipoOrbita.Choque)]         // periapsis 0,47: adentro del planeta
    [TestCase(0f, TipoOrbita.Choque)]         // soltado sin velocidad: cae derecho
    public void Clasificar_SegunLaVelocidadInicial(float velocidad, TipoOrbita esperado)
    {
        TipoOrbita tipo = FisicaOrbital.Clasificar(Posicion, HaciaArriba(velocidad), Masa, RadioPlaneta);

        Assert.AreEqual(esperado, tipo);
    }

    [Test]
    public void Clasificar_LaMismaOrbita_ChocaSiElPlanetaEsMasGrande()
    {
        // Con v = 7 el periapsis es 3,245: zafa de un planeta de radio 2, pero no de uno de radio 4.
        TipoOrbita tipo = FisicaOrbital.Clasificar(Posicion, HaciaArriba(7f), Masa, 4f);

        Assert.AreEqual(TipoOrbita.Choque, tipo);
    }

    // ---------- Choque durante la simulación ----------

    [Test]
    public void Avanzar_SiTocaElPlaneta_SeDetieneAhiYAvisa()
    {
        // Soltado sin velocidad cae derecho hacia el planeta. Tiene que frenar apenas entra,
        // no seguir de largo hasta el centro (donde la gravedad se va a infinito).
        Vector3 posicion = Posicion;
        Vector3 velocidad = Vector3.zero;

        bool choco = FisicaOrbital.Avanzar(Integrador.VelocityVerlet, ref posicion, ref velocidad, Masa, Dt, 1000, RadioPlaneta);

        Assert.IsTrue(choco);
        Assert.Less(posicion.magnitude, RadioPlaneta);
        Assert.Greater(posicion.magnitude, 1f, "siguió avanzando después de chocar");
    }

    [Test]
    public void Avanzar_EnOrbitaCircular_NoAvisaChoque()
    {
        Vector3 posicion = Posicion;
        Vector3 velocidad = HaciaArriba(10f);

        bool choco = FisicaOrbital.Avanzar(Integrador.VelocityVerlet, ref posicion, ref velocidad, Masa, Dt, 1000, RadioPlaneta);

        Assert.IsFalse(choco);
    }
}
