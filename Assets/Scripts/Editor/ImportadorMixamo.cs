using System.IO;
using UnityEditor;
using UnityEngine;

// Configura solos los FBX de Mixamo de los estudiantes (Saldaña):
//  · Resources/Estudiantes/Skins/       → cada FBX es un diseño de estudiante (Mixamo, "With Skin").
//  · Resources/Estudiantes/Animaciones/ → Quieto.fbx y Caminar.fbx (sirven para todos los diseños).
// A todos les pone rig Humanoid, así cualquier animación sirve para cualquier diseño.
// A las animaciones además: en bucle, en el sitio y con el nombre del archivo.
// El tamaño no importa: PielEstudiante escala cada modelo a la altura de una persona.
public class ImportadorMixamo : AssetPostprocessor
{
    const string Skins = "Assets/Resources/Estudiantes/Skins/";
    const string Animaciones = "Assets/Resources/Estudiantes/Animaciones/";

    // Subir este número vuelve a importar los FBX de Mixamo con las reglas nuevas.
    public override uint GetVersion() => 2;

    string Ruta => assetPath.Replace('\\', '/');
    bool EsFbx => Ruta.ToLower().EndsWith(".fbx");
    bool EsSkin => EsFbx && Ruta.StartsWith(Skins);
    bool EsAnimacion => EsFbx && Ruta.StartsWith(Animaciones);

    void OnPreprocessModel()
    {
        if (!EsSkin && !EsAnimacion) return;
        var imp = (ModelImporter)assetImporter;
        imp.animationType = ModelImporterAnimationType.Human;
        imp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
        if (EsAnimacion) imp.materialImportMode = ModelImporterMaterialImportMode.None;
    }

    // Los diseños nuevos traen la textura metida dentro del FBX: se saca a Skins/Texturas/<diseño>/
    // para que el material la encuentre siempre (PielEstudiante la busca ahí).
    static void OnPostprocessAllAssets(string[] importados, string[] borrados, string[] movidos, string[] desde)
    {
        foreach (string a in importados)
        {
            string ruta = a.Replace('\\', '/');
            if (!ruta.StartsWith(Skins) || !ruta.ToLower().EndsWith(".fbx") || ruta.Substring(Skins.Length).Contains("/")) continue;
            string carpeta = Skins + "Texturas/" + Path.GetFileNameWithoutExtension(ruta);
            if (Directory.Exists(carpeta) && Directory.GetFiles(carpeta).Length > 0) continue;
            EditorApplication.delayCall += () =>
            {
                if (AssetImporter.GetAtPath(ruta) is ModelImporter imp)
                {
                    Directory.CreateDirectory(carpeta);
                    if (imp.ExtractTextures(carpeta)) AssetDatabase.Refresh();
                }
            };
        }
    }

    void OnPreprocessAnimation()
    {
        if (!EsAnimacion) return;
        var imp = (ModelImporter)assetImporter;
        string nombre = Path.GetFileNameWithoutExtension(Ruta);
        var clips = imp.defaultClipAnimations;
        for (int i = 0; i < clips.Length; i++)
        {
            clips[i].name = clips.Length == 1 ? nombre : nombre + "_" + i;
            clips[i].loopTime = true;
            clips[i].lockRootRotation = true;
            clips[i].lockRootHeightY = true;
            clips[i].lockRootPositionXZ = true;
            clips[i].keepOriginalOrientation = true;
            clips[i].keepOriginalPositionY = false;   // altura según los pies: no flota
            clips[i].heightFromFeet = true;
            clips[i].keepOriginalPositionXZ = true;
        }
        imp.clipAnimations = clips;
    }
}
