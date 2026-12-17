# Plan de la Fase 1: simulador de órbitas

## Qué instalar

1. **Unity Hub** (unity.com/download) con una cuenta Unity y la licencia gratuita *Personal*.
2. **Editor Unity 6 LTS**: en el Hub, *Installs → Install Editor*, la versión más nueva marcada **LTS**.
3. **IDE**: Visual Studio 2022 con la carga de trabajo **"Desarrollo de juegos con Unity"**
   (Visual Studio Installer → Modificar). En Unity: *Edit → Preferences → External Tools* → Visual Studio 2022.
   Alternativa: VS Code con la extensión **Unity** de Microsoft.

## Decisiones

- **Física en C# puro.** `FisicaOrbital` no depende de `MonoBehaviour`: tiene las fórmulas, los
  integradores y la clasificación. Así se prueba con NUnit en el Test Runner de Unity.
- **Unidades de simulación.** G = 1. Con M = 1000 y r = 10, la velocidad circular es √(GM/r) = 10.
  Las unidades reales (m, kg, s) dan números enormes y la escena se vuelve incómoda.
- **Clasificación de la órbita** con la energía específica E = v²/2 − GM/r:
  - E ≥ 0 → **escape** (la velocidad supera la de escape √(2GM/r)).
  - E < 0 y el periapsis (punto más cercano) queda dentro del planeta → **choque**.
  - E < 0, excentricidad e < 0,01 → **circular**; si no → **elíptica**.
- **Escala de tiempo con subpasos.** Acelerar el tiempo agrandando el paso `dt` desarma la órbita;
  en cambio, se hacen varios pasos chicos por cada `FixedUpdate`.
- **UI con IMGUI (`OnGUI`)**: todo en código, sin cablear objetos en el editor.

## Pasos (un commit cada uno)

| # | Paso | Cómo se prueba en el editor |
|---|---|---|
| 0 | Repo: README, `.gitignore`, `.gitattributes` y este plan | `git log` muestra el commit |
| 1 | Crear el proyecto Unity (plantilla *Universal 3D*) en `fase1-orbitas/` | Se abre desde el Hub sin errores en la consola |
| 2 | Escena `Orbitas`: planeta (esfera), satélite (esfera chica), cámara y luz | *Play* muestra los dos cuerpos |
| 3 | `FisicaOrbital`: aceleración a = GM/r², v circular y v de escape, con tests | *Window → General → Test Runner → EditMode*: todo en verde |
| 4 | `Satelite`: movimiento con **Euler semi-implícito** en `FixedUpdate`; parámetros en el Inspector | Con v = v circular da vueltas en círculo |
| 5 | Integradores a elección: Euler explícito, semi-implícito y **Velocity Verlet** (con tests) | Cambiar el integrador en el Inspector: el Euler explícito se va abriendo en espiral; los otros dos, no |
| 6 | Escala de tiempo con subpasos | Con x10 la órbita sigue cerrada |
| 7 | Energía, excentricidad y clasificación en 4 casos (con tests), y un HUD con texto | El HUD dice "circular", "elíptica", "escape" o "choque" y la energía se mantiene casi constante |
| 8 | Trayectoria (`TrailRenderer`) y predicción (`LineRenderer`, simulando hacia adelante) | Se ven la estela y la órbita futura |
| 9 | Panel en pantalla: sliders, botón **Reiniciar** y presets (circular, elíptica, escape, choque) | Cada preset da el caso que promete |
| 10 | `docs/fase-1-orbitas.md`: la física explicada en palabras simples | Leerlo |

**Opcionales, después:** varios satélites, un segundo cuerpo tipo Luna (todos se atraen entre sí) y
un gráfico de la energía total para ver que se conserva.
