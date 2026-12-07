using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// The 3D models of every station, table, chair and decoration, all made from a few boxes each.
/// Every function builds into the given parent. Heights are in tiles (1 = one tile tall).
/// Want to restyle something? Change the colours below or the numbers in the Box(...) calls:
///   Box(parent, name, x, y, bottomHeight, sizeX, sizeY, sizeHeight, color)
/// </summary>
public static class BlockModels
{
    // A cozy palette for the blocks
    public static readonly Color Wood = new Color(0.72f, 0.52f, 0.34f);
    public static readonly Color WoodDark = new Color(0.52f, 0.35f, 0.23f);
    public static readonly Color WoodTop = new Color(0.88f, 0.72f, 0.52f);
    public static readonly Color Steel = new Color(0.8f, 0.82f, 0.84f);
    public static readonly Color SteelDark = new Color(0.36f, 0.38f, 0.43f);
    public static readonly Color Cream = new Color(1f, 0.96f, 0.88f);
    public static readonly Color Brick = new Color(0.58f, 0.34f, 0.26f);
    public static readonly Color BrickDark = new Color(0.45f, 0.27f, 0.2f);
    public static readonly Color Dark = new Color(0.18f, 0.13f, 0.12f);

    // ------------------------------------------------------- model registry

    /// <summary>
    /// Every model by name. Make() uses a prefab from Assets/Resources/Prefabs/ when one with that name exists
    /// (so you can edit models in Unity), otherwise it builds the model from code.
    /// Create the prefabs with the menu Little Café > Export Model Prefabs.
    /// </summary>
    static readonly Dictionary<string, System.Func<Transform, float>> Builders = new Dictionary<string, System.Func<Transform, float>>
    {
        { "Counter", t => Counter(t) },
        { "CrateBread", t => Crate(t, new Color(0.9f, 0.7f, 0.4f), "bread") },
        { "CrateCheese", t => Crate(t, new Color(0.98f, 0.82f, 0.25f), "cheese") },
        { "CrateDough", t => Crate(t, new Color(0.95f, 0.88f, 0.75f), "dough") },
        { "CrateCups", t => Crate(t, new Color(0.75f, 0.8f, 0.9f), "cup") },
        { "PlateStack", t => PlateStack(t) },
        { "ChopBoard", t => ChopBoard(t) },
        { "Toaster", t => Toaster(t) },
        { "Oven", t => Oven(t) },
        { "CoffeeMachine", t => CoffeeMachine(t) },
        { "Sink", t => Sink(t) },
        { "Bin", t => Bin(t) },
        { "Table", t => Table(t) },
        { "Chair", t => { Chair(t); return 0.5f; } },
        { "ShopDesk", t => ShopDesk(t) },
        { "BellDesk", t => BellDesk(t) },
        { "Plant", t => { Plant(t, false); return 0.8f; } },
        { "TallPlant", t => { Plant(t, true); return 1.6f; } },
        { "CatBed", t => { CatBed(t); return 0.4f; } },
    };

    public static IEnumerable<string> Keys { get { return Builders.Keys; } }

    /// <summary>Builds a model from code, ignoring prefabs. Returns the height of its top.</summary>
    public static float BuildFromCode(string key, Transform parent)
    {
        return Builders[key](parent);
    }

    /// <summary>Puts a model under "parent": the prefab Resources/Prefabs/key if it exists, otherwise built from code.</summary>
    public static float Make(string key, Transform parent)
    {
        GameObject prefab = Resources.Load<GameObject>("Prefabs/" + key);
        if (prefab != null)
        {
            GameObject instance = Object.Instantiate(prefab, parent);
            instance.name = key;
            instance.transform.localPosition = Vector3.zero;
            instance.transform.localRotation = Quaternion.identity;
            ModelInfo info = instance.GetComponent<ModelInfo>();
            return info != null ? info.topHeight : 0.9f;
        }
        return Builders[key](parent);
    }

    // ------------------------------------------------------------ kitchen

    /// <summary>A cabinet with a pale wooden top. Returns the height of the top.</summary>
    public static float Counter(Transform t, Color body, Color top)
    {
        Blocks.Box(t, "Plinth", 0f, 0f, 0f, 0.92f, 0.92f, 0.12f, Blocks.Shift(body, -0.15f));
        Blocks.Box(t, "Cabinet", 0f, 0f, 0.12f, 0.96f, 0.96f, 0.68f, body);
        Blocks.Box(t, "Top", 0f, 0f, 0.8f, 1f, 1f, 0.1f, top);
        Blocks.Box(t, "Handle", 0f, -0.49f, 0.5f, 0.3f, 0.04f, 0.05f, Blocks.Shift(body, -0.3f));
        return 0.9f;
    }

    public static float Counter(Transform t) { return Counter(t, Wood, WoodTop); }

    public static float Crate(Transform t, Color goods, string itemSprite)
    {
        Blocks.Box(t, "Crate", 0f, 0f, 0f, 0.92f, 0.92f, 0.55f, Wood);
        Blocks.Box(t, "Slat", 0f, -0.465f, 0.12f, 0.92f, 0.03f, 0.1f, WoodDark);
        Blocks.Box(t, "Slat", 0f, -0.465f, 0.34f, 0.92f, 0.03f, 0.1f, WoodDark);
        Blocks.Box(t, "Goods", 0f, 0f, 0.5f, 0.8f, 0.8f, 0.1f, goods);
        Blocks.Box(t, "Goods", -0.2f, 0.1f, 0.58f, 0.3f, 0.3f, 0.12f, Blocks.Shift(goods, 0.08f));
        Blocks.Box(t, "Goods", 0.2f, -0.12f, 0.58f, 0.3f, 0.3f, 0.12f, Blocks.Shift(goods, -0.06f));
        Blocks.Decal(t, "Label", itemSprite, 0f, -0.47f, 0.28f, 0.42f, 0.42f, Vector2.up);
        return 0.6f;
    }

    public static float PlateStack(Transform t)
    {
        float top = Counter(t);
        for (int i = 0; i < 4; i++)
            Blocks.Cylinder(t, "Plate", 0f, 0f, top + i * 0.07f, 0.62f, 0.06f, i % 2 == 0 ? Cream : new Color(0.9f, 0.93f, 0.97f));
        Blocks.Cylinder(t, "Plate Rim", 0f, 0f, top, 0.7f, 0.03f, new Color(0.6f, 0.72f, 0.85f));
        return top;
    }

    public static float ChopBoard(Transform t)
    {
        float top = Counter(t, Wood, WoodTop);
        Blocks.Box(t, "Board", 0f, 0f, top, 0.8f, 0.6f, 0.06f, new Color(0.95f, 0.85f, 0.62f));
        Blocks.Box(t, "Knife Blade", 0.3f, -0.05f, top + 0.06f, 0.05f, 0.3f, 0.02f, Steel);
        Blocks.Box(t, "Knife Handle", 0.3f, -0.26f, top + 0.06f, 0.06f, 0.14f, 0.04f, WoodDark);
        return top + 0.06f;
    }

    public static float Toaster(Transform t)
    {
        float top = Counter(t, SteelDark, Steel);
        Blocks.Box(t, "Toaster", 0f, 0f, top, 0.64f, 0.4f, 0.3f, new Color(0.92f, 0.55f, 0.25f));
        Blocks.Box(t, "Slot", -0.14f, 0f, top + 0.3f, 0.16f, 0.3f, 0.02f, Dark);
        Blocks.Box(t, "Slot", 0.14f, 0f, top + 0.3f, 0.16f, 0.3f, 0.02f, Dark);
        Blocks.Box(t, "Lever", 0.36f, 0f, top + 0.12f, 0.06f, 0.1f, 0.1f, Dark);
        return top + 0.3f;
    }

    public static float Oven(Transform t)
    {
        Color body = new Color(0.62f, 0.27f, 0.24f);
        Blocks.Box(t, "Oven Body", 0f, 0f, 0f, 0.96f, 0.96f, 1.2f, body);
        Blocks.Box(t, "Oven Top", 0f, 0f, 1.2f, 1f, 1f, 0.1f, Blocks.Shift(body, -0.12f));
        Blocks.Box(t, "Door", 0f, -0.5f, 0.12f, 0.8f, 0.05f, 0.72f, SteelDark);
        Blocks.Box(t, "Window", 0f, -0.535f, 0.28f, 0.52f, 0.03f, 0.36f, new Color(1f, 0.62f, 0.25f));
        Blocks.Box(t, "Door Handle", 0f, -0.56f, 0.74f, 0.6f, 0.04f, 0.05f, Steel);
        Blocks.Box(t, "Knob", -0.3f, -0.5f, 0.98f, 0.1f, 0.05f, 0.1f, Cream);
        Blocks.Box(t, "Knob", 0f, -0.5f, 0.98f, 0.1f, 0.05f, 0.1f, Cream);
        Blocks.Box(t, "Knob", 0.3f, -0.5f, 0.98f, 0.1f, 0.05f, 0.1f, Cream);
        return 1.3f;
    }

    public static float CoffeeMachine(Transform t)
    {
        float top = Counter(t, SteelDark, Steel);
        Color body = new Color(0.3f, 0.28f, 0.34f);
        Blocks.Box(t, "Machine", 0f, 0.1f, top, 0.7f, 0.6f, 0.62f, body);
        Blocks.Box(t, "Machine Top", 0f, 0.1f, top + 0.62f, 0.74f, 0.64f, 0.08f, Blocks.Shift(body, 0.1f));
        Blocks.Box(t, "Spout", 0f, -0.2f, top + 0.3f, 0.14f, 0.16f, 0.2f, Dark);
        Blocks.Box(t, "Tray", 0f, -0.3f, top, 0.5f, 0.2f, 0.04f, Dark);
        Blocks.Box(t, "Light", 0.24f, -0.22f, top + 0.45f, 0.08f, 0.04f, 0.08f, new Color(0.9f, 0.25f, 0.2f));
        Blocks.Box(t, "Panel", -0.1f, -0.21f, top + 0.4f, 0.3f, 0.03f, 0.16f, new Color(0.55f, 0.75f, 0.9f));
        return top + 0.7f;
    }

    public static float Sink(Transform t)
    {
        float top = 0.9f;
        Blocks.Box(t, "Plinth", 0f, 0f, 0f, 0.92f, 0.92f, 0.12f, new Color(0.35f, 0.5f, 0.62f));
        Blocks.Box(t, "Cabinet", 0f, 0f, 0.12f, 0.96f, 0.96f, 0.68f, new Color(0.5f, 0.68f, 0.82f));
        // a rim of steel with a basin of water in the middle
        Blocks.Box(t, "Rim", 0f, 0f, 0.8f, 1f, 1f, 0.1f, Steel);
        Blocks.Box(t, "Water", 0f, 0f, 0.86f, 0.7f, 0.7f, 0.06f, new Color(0.45f, 0.72f, 0.92f));
        Blocks.Box(t, "Tap Base", 0.3f, 0.36f, top, 0.1f, 0.1f, 0.35f, Steel);
        Blocks.Box(t, "Tap Arm", 0.3f, 0.22f, top + 0.3f, 0.08f, 0.3f, 0.08f, Steel);
        return top;
    }

    public static float Bin(Transform t)
    {
        Counter(t, SteelDark, Steel);
        Blocks.Cylinder(t, "Bin", 0f, 0f, 0.9f, 0.6f, 0.45f, new Color(0.42f, 0.45f, 0.5f));
        Blocks.Cylinder(t, "Bin Lid", 0f, 0f, 1.35f, 0.66f, 0.07f, new Color(0.3f, 0.32f, 0.37f));
        Blocks.Box(t, "Handle", 0f, 0f, 1.42f, 0.16f, 0.06f, 0.05f, Dark);
        return 1.45f;
    }

    // -------------------------------------------------------- dining area

    public static float Table(Transform t)
    {
        Color cloth = new Color(0.95f, 0.88f, 0.76f);
        Blocks.Box(t, "Leg", -0.38f, -0.38f, 0f, 0.1f, 0.1f, 0.7f, WoodDark);
        Blocks.Box(t, "Leg", 0.38f, -0.38f, 0f, 0.1f, 0.1f, 0.7f, WoodDark);
        Blocks.Box(t, "Leg", -0.38f, 0.38f, 0f, 0.1f, 0.1f, 0.7f, WoodDark);
        Blocks.Box(t, "Leg", 0.38f, 0.38f, 0f, 0.1f, 0.1f, 0.7f, WoodDark);
        Blocks.Box(t, "Table Top", 0f, 0f, 0.7f, 0.96f, 0.96f, 0.1f, WoodTop);
        Blocks.Box(t, "Table Cloth", 0f, 0f, 0.8f, 0.5f, 0.5f, 0.02f, cloth);
        Blocks.Cylinder(t, "Salt", -0.3f, 0.3f, 0.8f, 0.1f, 0.14f, new Color(0.95f, 0.95f, 0.95f));
        return 0.82f;
    }

    /// <summary>A chair for someone sitting south of their table, so the back is on the south side.</summary>
    public static void Chair(Transform t)
    {
        Color seat = new Color(0.62f, 0.4f, 0.28f);
        Blocks.Box(t, "Leg", -0.24f, -0.24f, 0f, 0.07f, 0.07f, 0.4f, WoodDark);
        Blocks.Box(t, "Leg", 0.24f, -0.24f, 0f, 0.07f, 0.07f, 0.4f, WoodDark);
        Blocks.Box(t, "Leg", -0.24f, 0.24f, 0f, 0.07f, 0.07f, 0.4f, WoodDark);
        Blocks.Box(t, "Leg", 0.24f, 0.24f, 0f, 0.07f, 0.07f, 0.4f, WoodDark);
        Blocks.Box(t, "Seat", 0f, 0f, 0.4f, 0.6f, 0.6f, 0.08f, seat);
        Blocks.Box(t, "Chair Back", 0f, -0.27f, 0.48f, 0.6f, 0.07f, 0.5f, Blocks.Shift(seat, -0.08f));
    }

    // -------------------------------------------------------------- desks

    public static float ShopDesk(Transform t)
    {
        Color blue = new Color(0.36f, 0.55f, 0.75f);
        Counter(t, blue, WoodTop);
        // a little striped awning over the desk
        Blocks.Box(t, "Post", -0.44f, 0.4f, 0.9f, 0.06f, 0.06f, 0.7f, WoodDark);
        Blocks.Box(t, "Post", 0.44f, 0.4f, 0.9f, 0.06f, 0.06f, 0.7f, WoodDark);
        Blocks.Box(t, "Awning", 0f, 0.15f, 1.6f, 1f, 0.6f, 0.08f, blue);
        Blocks.Box(t, "Awning Stripe", -0.3f, 0.15f, 1.6f, 0.2f, 0.62f, 0.09f, Cream);
        Blocks.Box(t, "Awning Stripe", 0.3f, 0.15f, 1.6f, 0.2f, 0.62f, 0.09f, Cream);
        Blocks.Cylinder(t, "Coin", 0.25f, -0.1f, 0.9f, 0.18f, 0.03f, new Color(0.96f, 0.8f, 0.35f));
        return 0.95f;
    }

    public static float BellDesk(Transform t)
    {
        Color red = new Color(0.72f, 0.3f, 0.3f);
        Counter(t, red, WoodTop);
        Blocks.Cylinder(t, "Bell Base", 0f, 0f, 0.9f, 0.32f, 0.04f, new Color(0.85f, 0.65f, 0.25f));
        Blocks.Cylinder(t, "Bell", 0f, 0f, 0.94f, 0.26f, 0.14f, new Color(0.96f, 0.8f, 0.35f));
        Blocks.Box(t, "Button", 0f, 0f, 1.08f, 0.06f, 0.06f, 0.05f, new Color(0.85f, 0.65f, 0.25f));
        return 1.1f;
    }

    // -------------------------------------------------------- decorations

    public static void Plant(Transform t, bool tall)
    {
        Color leaf = new Color(0.34f, 0.62f, 0.34f);
        Blocks.Cylinder(t, "Pot", 0f, 0f, 0f, 0.6f, 0.4f, new Color(0.78f, 0.42f, 0.3f));
        Blocks.Cylinder(t, "Pot Rim", 0f, 0f, 0.36f, 0.68f, 0.08f, new Color(0.7f, 0.36f, 0.26f));
        Blocks.Box(t, "Soil", 0f, 0f, 0.42f, 0.48f, 0.48f, 0.02f, new Color(0.3f, 0.2f, 0.15f));
        float h = tall ? 1.3f : 0.7f;
        Blocks.Box(t, "Stem", 0f, 0f, 0.42f, 0.08f, 0.08f, h * 0.6f, new Color(0.3f, 0.5f, 0.28f));
        Blocks.Box(t, "Leaves", 0f, 0f, 0.42f + h * 0.45f, 0.5f, 0.5f, 0.3f, leaf);
        Blocks.Box(t, "Leaves", 0.1f, 0.05f, 0.42f + h * 0.7f, 0.4f, 0.4f, 0.3f, Blocks.Shift(leaf, 0.07f));
        if (tall) Blocks.Box(t, "Leaves", -0.08f, 0f, 0.42f + h * 0.95f, 0.3f, 0.3f, 0.25f, Blocks.Shift(leaf, 0.12f));
    }

    public static void CatBed(Transform t)
    {
        Blocks.Cylinder(t, "Bed", 0f, 0f, 0f, 0.9f, 0.16f, new Color(0.7f, 0.5f, 0.55f));
        Blocks.Cylinder(t, "Cushion", 0f, 0f, 0.1f, 0.7f, 0.08f, new Color(0.95f, 0.85f, 0.8f));
        Color fur = new Color(0.9f, 0.62f, 0.3f);
        Blocks.Box(t, "Cat Body", 0f, 0f, 0.16f, 0.5f, 0.32f, 0.2f, fur);
        Blocks.Box(t, "Cat Head", -0.22f, -0.08f, 0.2f, 0.22f, 0.22f, 0.2f, fur);
        Blocks.Box(t, "Ear", -0.28f, -0.14f, 0.38f, 0.07f, 0.07f, 0.08f, fur);
        Blocks.Box(t, "Ear", -0.16f, -0.14f, 0.38f, 0.07f, 0.07f, 0.08f, fur);
        Blocks.Box(t, "Tail", 0.3f, 0.12f, 0.16f, 0.22f, 0.08f, 0.08f, Blocks.Shift(fur, -0.12f));
    }

    /// <summary>A rug lying on the floor (the rug sprite is 4 x 3 tiles, the runner 5 x 1).</summary>
    public static void FloorSprite(Transform t, string sprite, float x, float y, float w, float d, Color fallback)
    {
        if (Blocks.Flat(t, sprite, sprite, x, y, 0.012f, w, d) != null) return;
        Blocks.Box(t, sprite, x, y, 0f, w, d, 0.02f, fallback);
    }
}
