# Ciencia programando

Proyecto personal para aprender física y computación cuántica escribiendo código.
Cada fase es independiente y vive en su propia carpeta.

| Fase | Carpeta | Qué se aprende | Herramientas |
|---|---|---|---|
| 1 | `fase1-orbitas/` | Gravedad, órbitas y cómo integrar el movimiento paso a paso | Unity 6 LTS, C# |
| 2 | `fase2-qsharp/` | Superposición, entrelazamiento y la prueba CHSH (Bell) | Q# con el QDK moderno de Microsoft |
| 3 (opcional) | `fase3-qiskit/` | La misma prueba de Bell en hardware cuántico real de IBM | Python, Qiskit |

La explicación de la ciencia de cada fase está en [`docs/`](docs/).

## Fase 1: simulador de órbitas

Un planeta en el centro y un satélite que se mueve con física propia (sin la gravedad de Unity).
En pantalla se puede cambiar la distancia, la velocidad, el integrador y la escala de tiempo, y se ve
si la órbita es circular o elíptica, o si el satélite escapa o choca contra el planeta.

**Cómo abrirla:** Unity Hub → *Add* → *Add project from disk* → elegir la carpeta `fase1-orbitas/`.

**La física, explicada:** [`docs/fase-1-orbitas.md`](docs/fase-1-orbitas.md).

**Probalo en el navegador:** <https://gerogallinger.github.io/ciencia-programando/> (se publica solo con cada cambio en `main`; ver [`docs/ci-cd.md`](docs/ci-cd.md)).

**Versión del editor:** Unity `6000.7.1f1` (Unity 6 LTS), plantilla *Universal 3D* (URP). Si el Hub
ofrece abrirla con otra versión, conviene instalar esta misma para no migrar el proyecto.

## Convenciones

- Todo en español: código comentado, documentación y commits.
- Un commit chico por paso, y cada paso se puede probar en el editor.
