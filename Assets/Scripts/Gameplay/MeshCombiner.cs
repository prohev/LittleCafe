using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Speed trick for WebGL: a model made of 10 boxes costs 10 draw calls. This merges all the boxes under a
/// root into one mesh per material (so usually 1 to 4 draw calls). The root keeps its Collider2D, its Station
/// script and its position, so rotating and carrying still work, and the yellow glow still works too.
/// </summary>
public static class MeshCombiner
{
    public static void CombineChildren(Transform root)
    {
        MeshFilter[] filters = root.GetComponentsInChildren<MeshFilter>(false);
        if (filters.Length < 2) return;

        Dictionary<Material, List<CombineInstance>> groups = new Dictionary<Material, List<CombineInstance>>();
        List<MeshFilter> used = new List<MeshFilter>();
        Matrix4x4 toRoot = root.worldToLocalMatrix;

        foreach (MeshFilter mf in filters)
        {
            MeshRenderer mr = mf.GetComponent<MeshRenderer>();
            if (mr == null || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
            if (mf.GetComponent<TMPro.TMP_Text>() != null) continue; // text meshes stay as they are
            if (mr.sharedMaterial == null) continue;

            List<CombineInstance> list;
            if (!groups.TryGetValue(mr.sharedMaterial, out list))
            {
                list = new List<CombineInstance>();
                groups[mr.sharedMaterial] = list;
            }
            CombineInstance ci = new CombineInstance();
            ci.mesh = mf.sharedMesh;
            ci.transform = toRoot * mf.transform.localToWorldMatrix;
            list.Add(ci);
            used.Add(mf);
        }
        if (used.Count < 2) return;

        foreach (KeyValuePair<Material, List<CombineInstance>> group in groups)
        {
            Mesh mesh = new Mesh();
            mesh.name = "Combined " + group.Key.name;
            mesh.indexFormat = UnityEngine.Rendering.IndexFormat.UInt32;
            mesh.CombineMeshes(group.Value.ToArray(), true, true);

            GameObject go = new GameObject("Combined");
            go.transform.SetParent(root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            MeshRenderer mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = group.Key;
            mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            mr.receiveShadows = false;
        }

        // remove the original boxes
        foreach (MeshFilter mf in used)
        {
            GameObject go = mf.gameObject;
            if (go.transform.childCount == 0 && go.GetComponents<Component>().Length <= 3) Object.Destroy(go);
            else
            {
                Object.Destroy(go.GetComponent<MeshRenderer>());
                Object.Destroy(mf);
            }
        }
    }
}
