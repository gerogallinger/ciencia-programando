using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Arma la escena "Orbitas" desde código, para no tener que crear y acomodar los objetos a mano.
// Se ejecuta desde el menú del editor: Ciencia → Crear escena Orbitas.
//
// Este archivo vive en una carpeta llamada "Editor": Unity compila esas carpetas aparte y
// solo las usa dentro del editor (no forman parte del juego final).
public static class CrearEscenaOrbitas
{
    const string RutaEscena = "Assets/Scenes/Orbitas.unity";
    const string CarpetaMateriales = "Assets/Materiales";

    // Unidades de simulación (ver docs/plan-fase-1.md): el satélite arranca a distancia r = 10
    // del centro del planeta. Los radios son solo para que se vean bien; la física usa
    // el planeta como un punto en el origen.
    const float RadioPlaneta = 2f;
    const float RadioSatelite = 0.4f;
    const float DistanciaInicial = 10f;

    [MenuItem("Ciencia/Crear escena Orbitas")]
    public static void Crear()
    {
        // Si hay cambios sin guardar en la escena abierta, Unity pregunta antes de pisarla.
        if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        // Escena nueva con lo básico: "Main Camera" y "Directional Light".
        var escena = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);

        // El planeta queda fijo en el origen. La órbita va a estar en el plano XY
        // (X hacia la derecha, Y hacia arriba), así se ve de frente como en un dibujo.
        CrearCuerpo("Planeta", Vector3.zero, RadioPlaneta, new Color(0.2f, 0.45f, 0.9f));
        var satelite = CrearCuerpo("Satelite", new Vector3(DistanciaInicial, 0f, 0f), RadioSatelite, new Color(0.95f, 0.75f, 0.2f));

        // El componente que lo mueve (Assets/Scripts/Satelite.cs).
        satelite.AddComponent<Satelite>();
        satelite.AddComponent<HudOrbita>();
        satelite.AddComponent<TrayectoriaOrbita>();
        satelite.AddComponent<PanelDeControl>();

        // Cámara: mira de frente al plano XY desde atrás (Z negativo).
        // Ortográfica = sin perspectiva: una órbita circular se ve como un círculo perfecto.
        var camara = GameObject.Find("Main Camera").GetComponent<Camera>();
        camara.transform.SetPositionAndRotation(new Vector3(0f, 0f, -50f), Quaternion.identity);
        camara.orthographic = true;
        camara.orthographicSize = 18f;              // mitad del alto visible, en unidades de la escena
        camara.clearFlags = CameraClearFlags.SolidColor;
        camara.backgroundColor = Color.black;        // fondo negro: el espacio

        // Luz direccional (el "sol"): viene de atrás de la cámara, un poco de costado,
        // para que las esferas tengan un lado iluminado y otro en sombra.
        var luz = GameObject.Find("Directional Light");
        luz.transform.rotation = Quaternion.Euler(25f, -35f, 0f);

        // URP guarda sus opciones de cámara y de luz en un componente extra. Unity lo agrega solo
        // al abrir la escena; lo pedimos acá para que el archivo no cambie después por su cuenta.
        camara.GetUniversalAdditionalCameraData();
        luz.GetComponent<Light>().GetUniversalAdditionalLightData();

        EditorSceneManager.SaveScene(escena, RutaEscena);

        // "Orbitas" pasa a ser la única escena del juego compilado.
        EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(RutaEscena, true) };
        AssetDatabase.SaveAssets();

        Debug.Log("Escena creada en " + RutaEscena);
    }

    // Crea una esfera con su color. No lleva collider ni Rigidbody: el movimiento
    // lo vamos a calcular nosotros, sin el motor de física de Unity.
    static GameObject CrearCuerpo(string nombre, Vector3 posicion, float radio, Color color)
    {
        var cuerpo = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        cuerpo.name = nombre;
        cuerpo.transform.position = posicion;
        cuerpo.transform.localScale = Vector3.one * (radio * 2f);   // la esfera de Unity mide 1 de diámetro

        Object.DestroyImmediate(cuerpo.GetComponent<Collider>());
        cuerpo.GetComponent<MeshRenderer>().sharedMaterial = ObtenerMaterial(nombre, color);
        return cuerpo;
    }

    // Devuelve el material Assets/Materiales/<nombre>.mat; si no existe, lo crea.
    static Material ObtenerMaterial(string nombre, Color color)
    {
        if (!AssetDatabase.IsValidFolder(CarpetaMateriales))
            AssetDatabase.CreateFolder("Assets", "Materiales");

        string ruta = CarpetaMateriales + "/" + nombre + ".mat";
        var material = AssetDatabase.LoadAssetAtPath<Material>(ruta);
        if (material == null)
        {
            // "Lit" es el shader estándar de URP (el que reacciona a la luz).
            material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            AssetDatabase.CreateAsset(material, ruta);
        }

        material.SetColor("_BaseColor", color);
        EditorUtility.SetDirty(material);
        return material;
    }
}
