# CI/CD del repo

Dos workflows de GitHub Actions, en `.github/workflows/`:

| Archivo | Cuándo corre | Qué hace |
|---|---|---|
| `ci.yml` | En cada pull request y en cada push a `main` | Corre los tests EditMode dentro de Unity |
| `publicar.yml` | En cada push a `main` que toque `fase1-orbitas/`, o a mano | Compila el simulador para WebGL y lo publica en GitHub Pages |

La versión web queda en <https://gerogallinger.github.io/ciencia-programando/>.

El repo es público, así que Actions y Pages no tienen costo.

## Configuración inicial (una sola vez)

Unity necesita una licencia para correr en los servidores de GitHub. Se le pasa con tres secretos del repo.

### 1. Generar el archivo de licencia

Que Unity Hub muestre una licencia activa no alcanza: el archivo `.ulf` solo se crea al completar este flujo.

Unity Hub → engranaje (*Preferences*) → *Licenses* → *Add* → *Get a free personal license*.

Después buscar `Unity_lic.ulf` en:

```
C:\ProgramData\Unity\Unity_lic.ulf
```

`ProgramData` es una carpeta oculta. Si Unity Hub se instaló con winget o desde la Microsoft Store y el archivo no aparece ahí, buscarlo dentro de:

```
%LOCALAPPDATA%\Packages\UnityTechnologies.UnityHub_2vrhnee42bhxm\LocalCache
```

### 2. Cargar los secretos

En GitHub: *Settings → Secrets and variables → Actions → New repository secret*. Crear estos tres:

| Nombre | Valor |
|---|---|
| `UNITY_LICENSE` | El contenido completo de `Unity_lic.ulf` (abrirlo con el Bloc de notas y copiar todo) |
| `UNITY_EMAIL` | El email de la cuenta de Unity |
| `UNITY_PASSWORD` | La contraseña de la cuenta de Unity |

Los secretos no se pueden volver a leer desde GitHub ni aparecen en los logs. Los pull requests que vengan de forks no los reciben, así que en esos el CI falla por falta de licencia: es esperable.

### 3. Activar GitHub Pages

*Settings → Pages → Build and deployment → Source*: elegir **GitHub Actions**.

### 4. Probar

Pestaña *Actions* → elegir **CI** o **Publicar** → *Run workflow*.

La primera corrida tarda más (descarga la imagen de Unity e importa el proyecto). Las siguientes usan la caché de `Library`.

## Detalles

- **Versión de Unity:** está fija en `6000.7.1f1` en los dos workflows. Si se actualiza el editor, hay que cambiarla ahí también.
- **Compresión WebGL:** el proyecto usa Gzip con *Decompression Fallback* activado (`ProjectSettings.asset`). GitHub Pages no manda las cabeceras que necesitan los archivos precomprimidos, y sin el fallback el navegador no carga el build.
- **Error "no available seats":** la licencia Personal tiene puestos limitados por organización. Si una corrida se corta a la mitad puede dejar un puesto tomado; se libera desde <https://id.unity.com/>.
- **Falla en el paso de activación:** volver a generar `Unity_lic.ulf` y actualizar el secreto `UNITY_LICENSE`.
