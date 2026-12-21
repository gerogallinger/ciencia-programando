using NUnit.Framework;
using UnityEngine;

// Tests de las fórmulas de FisicaOrbital.
// Se corren en Unity: Window → General → Test Runner → EditMode → Run All.
//
// Usan las unidades de simulación del plan: G = 1, M = 1000 y r = 10,
// que dan números redondos (aceleración 10 y velocidad circular 10).
public class FisicaOrbitalTests
{
    const float Masa = 1000f;
    const float Distancia = 10f;
    const float Tolerancia = 1e-4f;

    [Test]
    public void La_aceleracion_vale_GM_sobre_r_cuadrado()
    {
        // a = GM/r² = 1 · 1000 / 10² = 10
        Assert.AreEqual(10f, FisicaOrbital.MagnitudAceleracion(Masa, Distancia), Tolerancia);
    }

    [Test]
    public void Al_doble_de_distancia_la_aceleracion_es_la_cuarta_parte()
    {
        // Ley de la inversa del cuadrado: si r se duplica, r² se cuadruplica.
        float cerca = FisicaOrbital.MagnitudAceleracion(Masa, Distancia);
        float lejos = FisicaOrbital.MagnitudAceleracion(Masa, 2f * Distancia);

        Assert.AreEqual(cerca / 4f, lejos, Tolerancia);
    }

    [Test]
    public void La_aceleracion_apunta_hacia_el_planeta()
    {
        // El planeta está en el origen. Un satélite a la derecha (+X) es atraído hacia la izquierda (−X).
        Vector3 aceleracion = FisicaOrbital.Aceleracion(new Vector3(Distancia, 0f, 0f), Masa);

        Assert.AreEqual(-10f, aceleracion.x, Tolerancia);
        Assert.AreEqual(0f, aceleracion.y, Tolerancia);
        Assert.AreEqual(0f, aceleracion.z, Tolerancia);
    }

    [Test]
    public void La_aceleracion_vectorial_funciona_en_cualquier_direccion()
    {
        // Posición (3, 4, 0): la distancia es 5 (triángulo 3-4-5), así que a = 1000/25 = 40,
        // en la dirección opuesta a la posición: −(3, 4, 0)/5 · 40 = (−24, −32, 0).
        Vector3 aceleracion = FisicaOrbital.Aceleracion(new Vector3(3f, 4f, 0f), Masa);

        Assert.AreEqual(-24f, aceleracion.x, Tolerancia);
        Assert.AreEqual(-32f, aceleracion.y, Tolerancia);
        Assert.AreEqual(0f, aceleracion.z, Tolerancia);
    }

    [Test]
    public void En_el_centro_del_planeta_la_aceleracion_es_cero_y_no_NaN()
    {
        // Con r = 0 la fórmula divide por cero. Preferimos devolver cero antes que romper la simulación.
        Assert.AreEqual(Vector3.zero, FisicaOrbital.Aceleracion(Vector3.zero, Masa));
    }

    [Test]
    public void La_velocidad_circular_vale_raiz_de_GM_sobre_r()
    {
        // v = √(GM/r) = √(1000/10) = 10
        Assert.AreEqual(10f, FisicaOrbital.VelocidadCircular(Masa, Distancia), Tolerancia);
    }

    [Test]
    public void Con_la_velocidad_circular_la_gravedad_es_justo_la_aceleracion_centripeta()
    {
        // Para girar en círculo hace falta una aceleración hacia el centro de v²/r.
        // La velocidad circular es la que hace que la gravedad dé exactamente eso.
        float v = FisicaOrbital.VelocidadCircular(Masa, Distancia);

        Assert.AreEqual(FisicaOrbital.MagnitudAceleracion(Masa, Distancia), v * v / Distancia, Tolerancia);
    }

    [Test]
    public void La_velocidad_de_escape_es_raiz_de_dos_veces_la_circular()
    {
        // v_escape = √(2GM/r) = √2 · v_circular ≈ 14,142
        float circular = FisicaOrbital.VelocidadCircular(Masa, Distancia);
        float escape = FisicaOrbital.VelocidadEscape(Masa, Distancia);

        Assert.AreEqual(Mathf.Sqrt(2f) * circular, escape, Tolerancia);
        Assert.AreEqual(14.1421f, escape, 1e-3f);
    }

    [Test]
    public void Con_la_velocidad_de_escape_la_energia_es_cero()
    {
        // Energía por unidad de masa: E = v²/2 − GM/r. Escapar "justo" es llegar al infinito con E = 0.
        float v = FisicaOrbital.VelocidadEscape(Masa, Distancia);
        float energia = v * v / 2f - FisicaOrbital.G * Masa / Distancia;

        Assert.AreEqual(0f, energia, 1e-3f);
    }
}
