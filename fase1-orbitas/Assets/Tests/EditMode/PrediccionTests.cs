using NUnit.Framework;
using UnityEngine;

// Tests del período de la órbita y de la predicción de la trayectoria futura.
// G = 1, M = 1000, r = 10 → velocidad circular 10. El satélite arranca en (10, 0, 0) hacia arriba.
public class PrediccionTests
{
    const float Masa = 1000f;
    const float RadioPlaneta = 2f;
    const float Dt = 0.02f;

    static readonly Vector3 Posicion = new Vector3(10f, 0f, 0f);

    static Vector3 HaciaArriba(float velocidad) => new Vector3(0f, velocidad, 0f);

    // ---------- Período ----------

    [Test]
    public void Periodo_EnOrbitaCircular_EsLaVueltaDivididoLaVelocidad()
    {
        // Una vuelta mide 2π·r = 62,83 y se recorre a velocidad 10: tarda 6,283.
        float periodo = FisicaOrbital.Periodo(Posicion, HaciaArriba(10f), Masa);

        Assert.AreEqual(2f * Mathf.PI, periodo, 1e-3f);
    }

    [Test]
    public void Periodo_EnOrbitaEliptica_SigueLaTerceraLeyDeKepler()
    {
        // v = 12: E = −28, semieje a = GM/(2·28) = 17,857;  T = 2π·√(a³/GM) = 14,993
        float periodo = FisicaOrbital.Periodo(Posicion, HaciaArriba(12f), Masa);

        Assert.AreEqual(14.993f, periodo, 1e-2f);
    }

    [Test]
    public void Periodo_SiEscapa_EsInfinito()
    {
        float periodo = FisicaOrbital.Periodo(Posicion, HaciaArriba(15f), Masa);

        Assert.IsTrue(float.IsPositiveInfinity(periodo));
    }

    [Test]
    public void Periodo_SimulandoEseTiempo_ElSateliteVuelveAlPuntoDeSalida()
    {
        Vector3 posicion = Posicion;
        Vector3 velocidad = HaciaArriba(12f);
        int pasos = Mathf.RoundToInt(FisicaOrbital.Periodo(posicion, velocidad, Masa) / Dt);

        FisicaOrbital.Avanzar(Integrador.VelocityVerlet, ref posicion, ref velocidad, Masa, Dt, pasos);

        Assert.Less(Vector3.Distance(posicion, Posicion), 0.3f);
    }

    // ---------- Predicción ----------

    [Test]
    public void Predecir_EmpiezaEnLaPosicionActual_YDevuelveUnPuntoPorPaso()
    {
        var puntos = new Vector3[500];

        int cantidad = FisicaOrbital.Predecir(Integrador.VelocityVerlet, Posicion, HaciaArriba(10f), Masa, Dt, 100, RadioPlaneta, puntos);

        Assert.AreEqual(101, cantidad, "el punto de partida más uno por cada paso");
        Assert.AreEqual(Posicion, puntos[0]);
    }

    [Test]
    public void Predecir_CoincideConLoQueDespuesHaceLaSimulacion()
    {
        // La predicción no es una fórmula aparte: es la misma simulación, adelantada.
        // Por eso el punto número 100 tiene que ser donde está el satélite después de 100 pasos.
        var puntos = new Vector3[500];
        Vector3 posicion = Posicion;
        Vector3 velocidad = HaciaArriba(12f);

        FisicaOrbital.Predecir(Integrador.EulerSemiImplicito, posicion, velocidad, Masa, Dt, 100, RadioPlaneta, puntos);
        FisicaOrbital.Avanzar(Integrador.EulerSemiImplicito, ref posicion, ref velocidad, Masa, Dt, 100);

        Assert.Less(Vector3.Distance(puntos[100], posicion), 1e-4f);
    }

    [Test]
    public void Predecir_EnOrbitaCircular_DibujaUnCirculo()
    {
        var puntos = new Vector3[500];

        int cantidad = FisicaOrbital.Predecir(Integrador.VelocityVerlet, Posicion, HaciaArriba(10f), Masa, Dt, 314, RadioPlaneta, puntos);

        for (int i = 0; i < cantidad; i++)
            Assert.AreEqual(10f, puntos[i].magnitude, 0.05f, "punto " + i);
    }

    [Test]
    public void Predecir_SiVaAChocar_TerminaEnElPlaneta()
    {
        // Soltado sin velocidad cae derecho. La línea tiene que cortarse al entrar al planeta.
        var puntos = new Vector3[2000];

        int cantidad = FisicaOrbital.Predecir(Integrador.VelocityVerlet, Posicion, Vector3.zero, Masa, Dt, 1000, RadioPlaneta, puntos);

        Assert.Less(cantidad, 1001);
        Assert.Less(puntos[cantidad - 1].magnitude, RadioPlaneta, "el último punto está adentro del planeta");
        Assert.GreaterOrEqual(puntos[cantidad - 2].magnitude, RadioPlaneta, "el anterior todavía estaba afuera");
    }

    [Test]
    public void Predecir_NoSePasaDelTamanioDelArreglo()
    {
        var puntos = new Vector3[50];

        int cantidad = FisicaOrbital.Predecir(Integrador.VelocityVerlet, Posicion, HaciaArriba(10f), Masa, Dt, 1000, RadioPlaneta, puntos);

        Assert.AreEqual(50, cantidad);
    }
}
