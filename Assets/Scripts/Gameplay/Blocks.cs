using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Builds the chunky 3D look out of boxes and cylinders.
///
/// HOW THE 3D WORLD IS LAID OUT (important if you edit this):
///   * The game logic still runs on a flat floor: X = left/right, Y = up/down the screen, z = 0 is the floor.
///     Movement, collisions, tables, routes and tiles all use X and Y like before.
///   * HEIGHT goes towards the camera, which means NEGATIVE Z. So "1 unit tall" = z of -1.
///   * Every helper below takes (x, y) on the floor and a height, and does that conversion for you.
/// </summary>
public static class Blocks
{
    static Shader shader;
    static Mesh cubeMesh, cylinderMesh, quadMesh;
    static readonly Dictionary<int, Material> colorMats = new Dictionary<int, Material>();
    static readonly Dictionary<Texture2D, Dictionary<int, Material>> textureMats = new Dictionary<Texture2D, Dictionary<int, Material>>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics()
    {
        shader = null;
        cubeMesh = cylinderMesh = quadMesh = null;
        colorMats.Clear();
        textureMats.Clear();
    }

    static void Init()
    {
        if (shader != null) return;
        shader = Resources.Load<Shader>("CafeBlock");
        if (shader == null)
        {
            Debug.LogWarning("Little Café: Assets/Resources/CafeBlock.shader is missing, using a flat fallback shader.");
            shader = Shader.Find("Unlit/Color");
        }
        cubeMesh = BuildCube();
        cylinderMesh = BuildCylinder();
        quadMesh = BuildQuad();
    }

    // The meshes are built in code (instead of using Unity's primitives) so they are always readable,
    // which the MeshCombiner needs to merge boxes together for speed (important for WebGL).

    /// <summary>Adds a triangle, flipping it if needed so it faces outwards (the way "outward" points).</summary>
    static void Tri(System.Collections.Generic.List<int> tris, System.Collections.Generic.List<Vector3> verts, int a, int b, int c, Vector3 outward)
    {
        Vector3 n = Vector3.Cross(verts[b] - verts[a], verts[c] - verts[a]);
        if (Vector3.Dot(n, outward) >= 0f) { tris.Add(a); tris.Add(b); tris.Add(c); }
        else { tris.Add(a); tris.Add(c); tris.Add(b); }
    }

    static Mesh BuildCube()
    {
        System.Collections.Generic.List<Vector3> verts = new System.Collections.Generic.List<Vector3>();
        System.Collections.Generic.List<Vector3> normals = new System.Collections.Generic.List<Vector3>();
        System.Collections.Generic.List<Vector2> uvs = new System.Collections.Generic.List<Vector2>();
        System.Collections.Generic.List<int> tris = new System.Collections.Generic.List<int>();

        // face normal, then the two directions along the face (u = texture right, v = texture up)
        Vector3[][] faces =
        {
            new[] { new Vector3(0, 0, -1), new Vector3(1, 0, 0), new Vector3(0, 1, 0) },   // top (up is -Z in this game)
            new[] { new Vector3(0, 0, 1), new Vector3(-1, 0, 0), new Vector3(0, 1, 0) },   // bottom
            new[] { new Vector3(0, -1, 0), new Vector3(1, 0, 0), new Vector3(0, 0, -1) },  // south (faces the camera)
            new[] { new Vector3(0, 1, 0), new Vector3(-1, 0, 0), new Vector3(0, 0, -1) },  // north
            new[] { new Vector3(1, 0, 0), new Vector3(0, 1, 0), new Vector3(0, 0, -1) },   // east
            new[] { new Vector3(-1, 0, 0), new Vector3(0, -1, 0), new Vector3(0, 0, -1) }, // west
        };
        foreach (Vector3[] f in faces)
        {
            Vector3 n = f[0], u = f[1], v = f[2];
            int start = verts.Count;
            verts.Add(n * 0.5f - u * 0.5f - v * 0.5f); uvs.Add(new Vector2(0, 0));
            verts.Add(n * 0.5f - u * 0.5f + v * 0.5f); uvs.Add(new Vector2(0, 1));
            verts.Add(n * 0.5f + u * 0.5f + v * 0.5f); uvs.Add(new Vector2(1, 1));
            verts.Add(n * 0.5f + u * 0.5f - v * 0.5f); uvs.Add(new Vector2(1, 0));
            for (int i = 0; i < 4; i++) normals.Add(n);
            Tri(tris, verts, start, start + 1, start + 2, n);
            Tri(tris, verts, start, start + 2, start + 3, n);
        }
        Mesh m = new Mesh();
        m.name = "Cafe Cube";
        m.SetVertices(verts);
        m.SetNormals(normals);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        return m;
    }

    /// <summary>A cylinder with diameter 1 and height 2 along its local Y axis (same size as Unity's primitive).</summary>
    static Mesh BuildCylinder()
    {
        const int segments = 20;
        System.Collections.Generic.List<Vector3> verts = new System.Collections.Generic.List<Vector3>();
        System.Collections.Generic.List<Vector3> normals = new System.Collections.Generic.List<Vector3>();
        System.Collections.Generic.List<Vector2> uvs = new System.Collections.Generic.List<Vector2>();
        System.Collections.Generic.List<int> tris = new System.Collections.Generic.List<int>();

        // the curved side
        for (int i = 0; i <= segments; i++)
        {
            float a = (float)i / segments * Mathf.PI * 2f;
            Vector3 dir = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            verts.Add(dir * 0.5f + Vector3.down); normals.Add(dir); uvs.Add(new Vector2((float)i / segments, 0));
            verts.Add(dir * 0.5f + Vector3.up); normals.Add(dir); uvs.Add(new Vector2((float)i / segments, 1));
        }
        for (int i = 0; i < segments; i++)
        {
            int b = i * 2;
            Vector3 mid = (verts[b] + verts[b + 2]) * 0.5f;
            Vector3 outward = new Vector3(mid.x, 0f, mid.z);
            Tri(tris, verts, b, b + 1, b + 3, outward);
            Tri(tris, verts, b, b + 3, b + 2, outward);
        }
        // top and bottom caps
        for (int cap = 0; cap < 2; cap++)
        {
            float y = cap == 0 ? 1f : -1f;
            Vector3 n = new Vector3(0f, y, 0f);
            int center = verts.Count;
            verts.Add(new Vector3(0f, y, 0f)); normals.Add(n); uvs.Add(new Vector2(0.5f, 0.5f));
            for (int i = 0; i <= segments; i++)
            {
                float a = (float)i / segments * Mathf.PI * 2f;
                verts.Add(new Vector3(Mathf.Cos(a) * 0.5f, y, Mathf.Sin(a) * 0.5f));
                normals.Add(n);
                uvs.Add(new Vector2(0.5f + Mathf.Cos(a) * 0.5f, 0.5f + Mathf.Sin(a) * 0.5f));
            }
            for (int i = 0; i < segments; i++)
                Tri(tris, verts, center, center + 1 + i, center + 2 + i, n);
        }
        Mesh m = new Mesh();
        m.name = "Cafe Cylinder";
        m.SetVertices(verts);
        m.SetNormals(normals);
        m.SetUVs(0, uvs);
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        return m;
    }

    /// <summary>A 1x1 square in the X/Y plane facing -Z (towards the viewer), like Unity's Quad.</summary>
    static Mesh BuildQuad()
    {
        System.Collections.Generic.List<Vector3> verts = new System.Collections.Generic.List<Vector3>
        {
            new Vector3(-0.5f, -0.5f, 0f), new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f), new Vector3(0.5f, -0.5f, 0f)
        };
        Vector3 n = new Vector3(0f, 0f, -1f);
        System.Collections.Generic.List<int> tris = new System.Collections.Generic.List<int>();
        Tri(tris, verts, 0, 1, 2, n);
        Tri(tris, verts, 0, 2, 3, n);
        Mesh m = new Mesh();
        m.name = "Cafe Quad";
        m.SetVertices(verts);
        m.SetNormals(new System.Collections.Generic.List<Vector3> { n, n, n, n });
        m.SetUVs(0, new System.Collections.Generic.List<Vector2> { new Vector2(0, 0), new Vector2(0, 1), new Vector2(1, 1), new Vector2(1, 0) });
        m.SetTriangles(tris, 0);
        m.RecalculateBounds();
        return m;
    }

    public static Material ColorMat(Color c)
    {
        Init();
        Color32 c32 = c;
        int key = (c32.r << 24) | (c32.g << 16) | (c32.b << 8) | c32.a;
        Material m;
        if (colorMats.TryGetValue(key, out m) && m != null) return m;
        m = new Material(shader);
        m.color = new Color32(c32.r, c32.g, c32.b, 255);
        colorMats[key] = m;
        return m;
    }

    static Material TextureMat(Texture2D tex, float shade)
    {
        Init();
        Dictionary<int, Material> perTexture;
        if (!textureMats.TryGetValue(tex, out perTexture))
        {
            perTexture = new Dictionary<int, Material>();
            textureMats[tex] = perTexture;
        }
        int key = Mathf.RoundToInt(shade * 10f);
        Material m;
        if (perTexture.TryGetValue(key, out m) && m != null) return m;
        m = new Material(shader);
        m.mainTexture = tex;
        m.color = Color.white;
        if (m.HasProperty("_Shade")) m.SetFloat("_Shade", shade);
        perTexture[key] = m;
        return m;
    }

    static GameObject Make(Transform parent, string name, Mesh mesh, Material mat)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.AddComponent<MeshFilter>().sharedMesh = mesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = mat;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        return go;
    }

    /// <summary>A box. (x, y) = floor position of its centre, h0 = height of its bottom, sx/sy = footprint, sh = how tall.</summary>
    public static GameObject Box(Transform parent, string name, float x, float y, float h0, float sx, float sy, float sh, Color color)
    {
        Init();
        GameObject go = Make(parent, name, cubeMesh, ColorMat(color));
        go.transform.localPosition = new Vector3(x, y, -(h0 + sh * 0.5f));
        go.transform.localScale = new Vector3(sx, sy, sh);
        return go;
    }

    /// <summary>A box textured with a sprite (for floor tiles). Falls back to a plain colour if the sprite is missing.</summary>
    public static GameObject TexturedBox(Transform parent, string name, string sprite, float x, float y, float h0, float sx, float sy, float sh, Color fallback, float shade)
    {
        Init();
        Sprite art = SpriteLibrary.Get(sprite);
        GameObject go = Make(parent, name, cubeMesh, art != null ? TextureMat(art.texture, shade) : ColorMat(fallback));
        go.transform.localPosition = new Vector3(x, y, -(h0 + sh * 0.5f));
        go.transform.localScale = new Vector3(sx, sy, sh);
        return go;
    }

    /// <summary>An upright cylinder (plates, bins, pots).</summary>
    public static GameObject Cylinder(Transform parent, string name, float x, float y, float h0, float diameter, float sh, Color color)
    {
        Init();
        GameObject go = Make(parent, name, cylinderMesh, ColorMat(color));
        go.transform.localPosition = new Vector3(x, y, -(h0 + sh * 0.5f));
        go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
        go.transform.localScale = new Vector3(diameter, sh * 0.5f, diameter);
        return go;
    }

    /// <summary>
    /// A sprite stuck on a wall or on the front of a block. intoWall = the direction pointing from the viewer into the
    /// surface, e.g. (0,1) for the top wall, (-1,0) for the left wall. (x, y) = floor position, height = centre height.
    /// Returns null (and draws nothing) when the sprite is missing.
    /// </summary>
    public static GameObject Decal(Transform parent, string name, string sprite, float x, float y, float height, float width, float tall, Vector2 intoWall)
    {
        Init();
        Sprite art = SpriteLibrary.Get(sprite);
        if (art == null) return null;
        GameObject go = Make(parent, name, quadMesh, TextureMat(art.texture, 0.5f));
        go.transform.localPosition = new Vector3(x, y, -height);
        go.transform.localRotation = Quaternion.LookRotation(new Vector3(intoWall.x, intoWall.y, 0f), new Vector3(0f, 0f, -1f));
        go.transform.localScale = new Vector3(width, tall, 1f);
        return go;
    }

    /// <summary>A sprite lying flat on the floor or on a tabletop (rugs, mats). Returns null when the sprite is missing.</summary>
    public static GameObject Flat(Transform parent, string name, string sprite, float x, float y, float h, float width, float depth)
    {
        Init();
        Sprite art = SpriteLibrary.Get(sprite);
        if (art == null) return null;
        GameObject go = Make(parent, name, quadMesh, TextureMat(art.texture, 0.9f));
        go.transform.localPosition = new Vector3(x, y, -h);
        go.transform.localScale = new Vector3(width, depth, 1f);
        return go;
    }

    /// <summary>Changes the colour of a block made with Box or Cylinder.</summary>
    public static void Recolor(GameObject go, Color color)
    {
        if (go == null) return;
        MeshRenderer mr = go.GetComponent<MeshRenderer>();
        if (mr != null) mr.sharedMaterial = ColorMat(color);
    }

    /// <summary>Lightens/darkens a colour a little (handy for tops and trims).</summary>
    public static Color Shift(Color c, float amount)
    {
        return new Color(Mathf.Clamp01(c.r + amount), Mathf.Clamp01(c.g + amount), Mathf.Clamp01(c.b + amount), 1f);
    }
}
