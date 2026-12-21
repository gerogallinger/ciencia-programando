using NUnit.Framework;
using UnityEngine;

// Tests de los presets del panel: cada botón tiene que dar el tipo de órbita que promete,
// no solo a distancia 10 sino a cualquier distancia que permita el slider.
public class PresetsTests
{
    const float Masa = 1000f;
    const float RadioPlaneta = 2f;

    [Test]
    public void Preset_CadaUnoDaElCasoQuePromete(
        [Values(TipoOrbita.Circular, TipoOrbita.Eliptica, TipoOrbita.Escape, TipoOrbita.Choque)] TipoOrbita tipo,
        [Values(4f, 7f, 10f, 13f, 16f)] float distancia)
    {
        float velocidad = FisicaOrbital.VelocidadDePreset(tipo, Masa, distancia);

        // Igual que en la escena: a la derecha del planeta y saliendo hacia arriba.
        var posicion = new Vector3(distancia, 0f, 0f);
        var haciaArriba = new Vector3(0f, velocidad, 0f);

        Assert.AreEqual(tipo, FisicaOrbital.Clasificar(posicion, haciaArriba, Masa, RadioPlaneta));
    }

    [Test]
    public void Preset_Circular_EsLaVelocidadCircular()
    {
        Assert.AreEqual(10f, FisicaOrbital.VelocidadDePreset(TipoOrbita.Circular, Masa, 10f), 1e-4f);
    }

    [Test]
    public void Preset_Escape_SuperaLaVelocidadDeEscape()
    {
        float velocidad = FisicaOrbital.VelocidadDePreset(TipoOrbita.Escape, Masa, 10f);

        Assert.Greater(velocidad, FisicaOrbital.VelocidadEscape(Masa, 10f));
    }
}
