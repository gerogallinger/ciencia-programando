# Fase 1: la física del simulador de órbitas

Qué hay detrás de lo que se ve en pantalla, explicado sin dar nada por sabido.
Cada sección dice al final en qué parte del código está.

## 1. Qué se simula

Un planeta quieto en el centro y un satélite que se mueve a su alrededor. Sobre el satélite
actúa una sola cosa: la gravedad del planeta. No hay aire, ni motores, ni otros cuerpos.

Dos simplificaciones:

- **El planeta no se mueve.** En la realidad el satélite también tira del planeta, pero si el
  planeta es muchísimo más pesado ese tirón no se nota. Es el caso de un satélite artificial
  y la Tierra.
- **Las unidades son inventadas.** La constante de gravitación vale G = 1, el planeta tiene
  masa M = 1000 y el satélite arranca a distancia r = 10. Con las unidades reales (metros,
  kilos, segundos) los números serían enormes; con estas, la velocidad de una órbita circular
  da justo 10. Las leyes son las mismas: solo cambia la escala.

Todos los ejemplos de este documento usan esos valores.

## 2. La gravedad

Newton: dos cuerpos se atraen con una fuerza que crece con sus masas y cae con el cuadrado
de la distancia.

```
F = G · M · m / r²
```

Y la fuerza produce aceleración: `F = m · a`. Igualando las dos, la masa del satélite `m`
aparece de los dos lados y se cancela:

```
a = G · M / r²
```

Tres cosas que salen de esa fórmula:

- **La masa del satélite no importa.** Una pluma y un martillo caen igual si no hay aire.
  Por eso el simulador ni siquiera tiene un parámetro para la masa del satélite.
- **Al doble de distancia, la cuarta parte de la gravedad.** A r = 10 la aceleración es 10;
  a r = 20 es 2,5.
- **Siempre apunta al centro del planeta.** Nunca empuja de costado. Esto vuelve a aparecer
  en la sección 5.

*En el código: `FisicaOrbital.MagnitudAceleracion` y `FisicaOrbital.Aceleracion`.*

## 3. Por qué el satélite no se cae

Sí se cae. Todo el tiempo. Lo que pasa es que además avanza de costado, tan rápido que
cuando cayó un poco el suelo ya se curvó debajo. Estar en órbita es caer sin llegar nunca.

Para moverse en un círculo de radio r a velocidad v hace falta una aceleración hacia el
centro de `v²/r`. Si la gravedad aporta exactamente eso, el círculo se mantiene solo:

```
v²/r = G·M / r²      →      v circular = √(G·M / r)
```

Con nuestros números: √(1000 / 10) = **10**.

Más lejos del planeta la velocidad circular es *menor*: a r = 16 es 7,9 y a r = 4 es 15,8.
En la realidad pasa lo mismo: la Estación Espacial, a 400 km de altura, va a 7,7 km/s y da
una vuelta en una hora y media; la Luna, mucho más lejos, va a 1 km/s y tarda un mes.

*En el código: `FisicaOrbital.VelocidadCircular`.*

## 4. Energía y velocidad de escape

El satélite tiene dos clases de energía (las dos por unidad de masa, porque la masa del
satélite no influye):

- **Cinética**, la del movimiento: `v²/2`.
- **Potencial**, la de la posición: `−G·M/r`. Es negativa, y más negativa cuanto más cerca
  del planeta. Sirve imaginar al planeta en el fondo de un pozo: estar cerca es estar hondo.

```
E = v²/2 − G·M/r
```

A lo largo de la órbita las dos se van intercambiando: cuando el satélite se acerca gana
velocidad y pierde altura en el pozo; cuando se aleja, al revés. La suma **no cambia nunca**.

El signo de E decide todo:

- **E < 0:** no le alcanza para salir del pozo. Queda atado al planeta, dando vueltas.
- **E ≥ 0:** le sobra. Se va y no vuelve.

La velocidad de escape es la que deja E justo en cero:

```
v²/2 = G·M/r      →      v escape = √(2·G·M / r) = √2 · v circular
```

Con nuestros números: **14,14**. Siempre es 1,41 veces la circular, a cualquier distancia y
para cualquier planeta. Desde la superficie de la Tierra son 11,2 km/s.

*En el código: `FisicaOrbital.Energia` y `FisicaOrbital.VelocidadEscape`.*

## 5. Las cuatro órbitas

Saliendo siempre del mismo lugar (r = 10) y de costado, la velocidad inicial decide qué pasa:

| Velocidad inicial | Qué pasa | Energía | Excentricidad |
|---|---|---|---|
| menos de 5,77 | **Choque**: la órbita pasa por adentro del planeta | negativa | más de 0,67 |
| entre 5,77 y 10 | **Elíptica**, hacia adentro: sale del punto más lejano | negativa | entre 0 y 0,67 |
| 10 | **Circular** | −50 | 0 |
| entre 10 y 14,14 | **Elíptica**, hacia afuera: sale del punto más cercano | negativa | entre 0 y 1 |
| 14,14 o más | **Escape** | cero o positiva | 1 o más |

### Excentricidad: la forma de la órbita

Es un número que dice cuán estirada está: 0 es un círculo, entre 0 y 1 es una elipse (más
estirada cuanto más cerca de 1), y de 1 para arriba la curva ya no cierra. Un círculo perfecto
no existe: la órbita de la Tierra alrededor del Sol tiene excentricidad 0,017. El simulador
llama "circular" a todo lo que esté por debajo de 0,01.

Para calcularla hace falta una segunda cantidad que tampoco cambia nunca: el **momento
angular** `h`, que mide cuánto gira el satélite alrededor del planeta (la distancia por la
parte de la velocidad que va de costado). No cambia porque la gravedad tira siempre hacia
el centro, nunca de costado. Es la segunda ley de Kepler.

```
e = √(1 + 2·E·h² / (G·M)²)
```

### Periapsis: el punto más cercano

Para saber si va a chocar no hace falta simular: alcanza con calcular la distancia mínima
de la órbita y compararla con el radio del planeta (2).

```
periapsis = h² / (G·M · (1 + e))
```

Con velocidad 7 el periapsis es 3,25: pasa por afuera. Con velocidad 3 es 0,47: choca.

### Lo que hace el simulador

Clasifica **una sola vez**, con las condiciones de lanzamiento, y lo muestra en el HUD.
El orden de las preguntas es: ¿E ≥ 0? escape. ¿Periapsis dentro del planeta? choque.
¿Excentricidad menor a 0,01? circular. Si no, elíptica.

*En el código: `FisicaOrbital.Excentricidad`, `Periapsis` y `Clasificar`; el texto lo dibuja `HudOrbita`.*

## 6. Cuánto tarda una vuelta

Tercera ley de Kepler:

```
T = 2π · √(a³ / (G·M))
```

`a` es el **semieje mayor**: la mitad del largo de la elipse (en un círculo, el radio).
Sale directo de la energía: `a = −G·M / (2·E)`.

Lo curioso es que el período depende solo del tamaño, no de la forma: una elipse muy
estirada y un círculo con el mismo semieje tardan lo mismo.

| Velocidad inicial | Semieje | Período |
|---|---|---|
| 10 (circular) | 10 | 6,28 |
| 12 (elíptica) | 17,86 | 15,0 |
| 7 (elíptica hacia adentro) | 6,62 | 3,39 |

*En el código: `FisicaOrbital.Periodo`. Se usa para que la línea de predicción dibuje exactamente una vuelta.*

## 7. Cómo se mueve el satélite: integrar paso a paso

Hasta acá, fórmulas que dicen cómo es la órbita. Pero el satélite en pantalla no las usa
para moverse. Hace algo más bruto y más general:

1. Mira dónde está y calcula la aceleración de la gravedad en ese punto.
2. Supone que durante un instante muy corto (`dt` = 0,02) esa aceleración no cambia.
3. Actualiza la velocidad y la posición.
4. Repite, 50 veces por segundo.

Eso se llama **integrar numéricamente**. La ventaja es que funciona aunque no exista una
fórmula para la trayectoria (con tres cuerpos, por ejemplo, no existe). La desventaja es que
cada paso comete un error chiquito, y lo que importa es qué pasa con ese error al acumularse.

El simulador trae tres maneras de dar el paso. Mismo punto de partida, misma velocidad
circular, 10 vueltas:

| Integrador | Cómo da el paso | Radio durante 10 vueltas |
|---|---|---|
| **Euler explícito** | Mueve la posición con la velocidad vieja; después actualiza la velocidad | de 10 a **20,9**: espiral |
| **Euler semi-implícito** | Primero actualiza la velocidad; mueve la posición con la nueva | entre 9,90 y 10,10 |
| **Velocity Verlet** | Tiene en cuenta que la trayectoria se curva dentro del paso y promedia la aceleración del principio y del final | entre 10,000 y 10,002 |

- **Euler explícito** avanza en línea recta por la tangente. Como la órbita real se curva
  hacia adentro, cada paso termina un poquito afuera, siempre para el mismo lado. La energía
  sube sin parar (de −50 a −24 en esas 10 vueltas) y la órbita se abre.
- **Euler semi-implícito** cambia solo el orden de dos líneas de código, y con eso el error
  deja de acumularse: oscila, pero no crece.
- **Velocity Verlet** cuesta una evaluación más de la gravedad por paso y es 50 veces más
  preciso.

La energía que muestra el HUD es el termómetro: en una simulación perfecta no se movería,
así que todo lo que cambie es error del integrador.

*En el código: `FisicaOrbital.PasoEulerExplicito`, `PasoEulerSemiImplicito` y `PasoVelocityVerlet`; el que los llama es `Satelite.FixedUpdate`.*

## 8. Acelerar el tiempo

Para ir 10 veces más rápido hay dos caminos:

- **Un paso 10 veces más grande.** Barato, pero el error de cada paso crece y la órbita se
  deforma.
- **10 pasos del tamaño de siempre.** Diez veces más cuentas, misma precisión.

El simulador usa el segundo (subpasos). Las cuentas son tan pocas que a x100 no se nota.

*En el código: `FisicaOrbital.Avanzar`.*

## 9. La línea de predicción

La línea blanca no sale de ninguna fórmula de elipses: es **la misma simulación, corrida por
adelantado** sobre una copia de la posición y la velocidad. Por eso predice lo que realmente
va a pasar en pantalla, errores incluidos: con Euler explícito dibuja la espiral antes de
que ocurra.

*En el código: `FisicaOrbital.Predecir`; la dibuja `TrayectoriaOrbita`.*

## 10. Experimentos para hacer en el panel

1. **Circular → escape.** Arrastrar *Velocidad inicial* de 10 hacia arriba. La línea se
   estira en una elipse cada vez más larga y, al pasar 14,1, deja de cerrar.
2. **El borde del choque.** Bajar la velocidad hasta que la línea toque el planeta: pasa
   cerca de 5,8.
3. **Más lejos es más lento.** Poner *Distancia inicial* en 16 y apretar *Circular*; después
   en 4 y *Circular* de nuevo. Comparar cuánto tarda cada vuelta.
4. **Ver al integrador equivocarse.** Preset *Circular*, integrador *Euler explícito*, escala
   x20. Mirar la energía del HUD: sube sola. Cambiar a *Velocity Verlet* en pleno vuelo: deja
   de subir, pero no vuelve a −50. El daño ya hecho no se arregla.
5. **Kepler.** Preset *Elíptica*: el satélite va rápido cerca del planeta y lento lejos.
   La velocidad del HUD pasa de 12 a 4,7.

## 11. Mapa del código

| Archivo | Qué hace |
|---|---|
| `Assets/Scripts/FisicaOrbital.cs` | Toda la física: fórmulas, integradores, clasificación, período y predicción. Funciones puras, sin nada de Unity alrededor |
| `Assets/Scripts/Satelite.cs` | Guarda la posición y la velocidad, y avanza la simulación en cada `FixedUpdate` |
| `Assets/Scripts/HudOrbita.cs` | El texto de arriba a la izquierda |
| `Assets/Scripts/TrayectoriaOrbita.cs` | La estela y la línea de predicción |
| `Assets/Scripts/PanelDeControl.cs` | Los sliders, los presets y el botón *Reiniciar* |
| `Assets/Tests/EditMode/` | 70 tests de `FisicaOrbital`. Se corren en *Window → General → Test Runner* |
| `Assets/Editor/CrearEscenaOrbitas.cs` | Arma la escena desde cero (menú *Ciencia → Crear escena Orbitas*) |

## 12. Lo que el simulador no hace

- **El planeta no siente al satélite.** Con dos cuerpos de masa parecida, los dos giran
  alrededor de un punto intermedio.
- **Un solo satélite.** Con un tercer cuerpo ya no hay elipses ni fórmulas: solo queda
  integrar. Es el famoso problema de los tres cuerpos.
- **Todo pasa en un plano.** Las órbitas reales tienen inclinación.
- **Al chocar, el satélite simplemente se frena.** No hay atmósfera, ni rebote, ni aterrizaje.
- **La clasificación mira solo el lanzamiento.** Si el integrador deforma la órbita con el
  tiempo, el cartel no cambia; hay que mirar la energía.
