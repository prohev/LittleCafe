using System.IO;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Turns the code-built models (oven, tables, chairs...) into real prefabs you can open and edit in Unity.
///
/// Menu: Little Café > Export Model Prefabs  (skips prefabs that already exist, so your edits are safe)
///       Little Café > Export Model Prefabs (overwrite all)
///
/// The prefabs land in Assets/Resources/Prefabs/. The game automatically uses a prefab when one with the
/// model's name exists there, and builds the model from code when it does not. Delete a prefab to go back
/// to the code version. Materials and textures are saved next to them.
/// Run this in edit mode (not while the game is playing).
/// </summary>
public static class CafePrefabExporter
{
    const string Root = "Assets/Resources/Prefabs";

    [MenuItem("Little Café/Export Model Prefabs")]
    public static void ExportMissing() { Export(false); }

    [MenuItem("Little Café/Export Model Prefabs (overwrite all)")]
    public static void ExportAll() { Export(true); }

    static void Export(bool overwrite)
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Little Café", "Stop the game first, then run this again.", "OK");
            return;
        }
        if (overwrite && !EditorUtility.DisplayDialog("Little Café",
                "This replaces every prefab in Assets/Resources/Prefabs with a fresh one built from code. Your edits to them will be lost. Continue?",
                "Overwrite", "Cancel"))
            return;

        Directory.CreateDirectory(Root + "/Materials");
        Directory.CreateDirectory(Root + "/Textures");
        Directory.CreateDirectory(Root + "/Meshes");
        AssetDatabase.Refresh();

        int made = 0, skipped = 0;
        foreach (string key in BlockModels.Keys)
        {
            string path = Root + "/" + key + ".prefab";
            if (!overwrite && File.Exists(path)) { skipped++; continue; }

            GameObject root = new GameObject(key);
            float top = BlockModels.BuildFromCode(key, root.transform);
            root.AddComponent<ModelInfo>().topHeight = top;

            foreach (MeshRenderer mr in root.GetComponentsInChildren<MeshRenderer>(true))
                mr.sharedMaterial = SaveMaterial(mr.sharedMaterial);
            foreach (MeshFilter mf in root.GetComponentsInChildren<MeshFilter>(true))
                mf.sharedMesh = SaveMesh(mf.sharedMesh);

            PrefabUtility.SaveAsPrefabAsset(root, path);
            Object.DestroyImmediate(root);
            made++;
        }

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorUtility.DisplayDialog("Little Café",
            "Prefabs created: " + made + "\nAlready existed (kept): " + skipped + "\n\nThey are in " + Root + ".\nPress Play: the game now uses them.", "OK");
    }

    /// <summary>The code makes its materials at runtime. Prefabs need real material assets, so save copies.</summary>
    static Material SaveMaterial(Material m)
    {
        if (m == null || AssetDatabase.Contains(m)) return m;

        Texture2D tex = m.mainTexture as Texture2D;
        string name;
        if (tex != null)
        {
            float shade = m.HasProperty("_Shade") ? m.GetFloat("_Shade") : 1f;
            name = "Tex_" + tex.name + "_" + Mathf.RoundToInt(shade * 10f);
        }
        else
        {
            name = "Color_" + ColorUtility.ToHtmlStringRGB(m.color);
        }

        string path = Root + "/Materials/" + name + ".mat";
        Material existing = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (existing != null) return existing;

        Material copy = new Material(m);
        if (tex != null) copy.mainTexture = SaveTexture(tex);
        AssetDatabase.CreateAsset(copy, path);
        return copy;
    }

    /// <summary>The box, cylinder and square meshes are made in code, so save them as mesh assets too.</summary>
    static Mesh SaveMesh(Mesh mesh)
    {
        if (mesh == null || AssetDatabase.Contains(mesh)) return mesh;
        string path = Root + "/Meshes/" + mesh.name + ".asset";
        Mesh existing = AssetDatabase.LoadAssetAtPath<Mesh>(path);
        if (existing != null) return existing;
        Mesh copy = Object.Instantiate(mesh);
        copy.name = mesh.name;
        AssetDatabase.CreateAsset(copy, path);
        return copy;
    }

    static Texture2D SaveTexture(Texture2D tex)
    {
        string path = Root + "/Textures/" + tex.name + ".png";
        if (!File.Exists(path))
        {
            File.WriteAllBytes(path, tex.EncodeToPNG());
            AssetDatabase.ImportAsset(path);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.filterMode = FilterMode.Point;
                importer.mipmapEnabled = false;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.alphaIsTransparency = true;
                importer.SaveAndReimport();
            }
        }
        return AssetDatabase.LoadAssetAtPath<Texture2D>(path);
    }
}
