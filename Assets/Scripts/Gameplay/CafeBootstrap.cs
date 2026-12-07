using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Builds the whole game at runtime: kitchen, dining area, player, customer template, spawner and UI.
/// Add this to ONE empty GameObject and press Play.
///
/// Art: every piece looks for a PNG in Assets/StreamingAssets/Sprites/ (see SpriteLibrary).
/// If a sprite is missing, that piece is drawn as a plain colored square instead.
/// </summary>
public class CafeBootstrap : MonoBehaviour
{
    Transform worldRoot;
    Transform scenery; // everything that never moves (floor, walls decals, rugs); merged into a few meshes for speed
    GameObject shopDeskObject;
    PlateStack plateStack;
    TableStation[] tables;
    GameObject[][] extraTableGroups;
    readonly List<ApplianceStation> appliances = new List<ApplianceStation>();

    // Start can be a coroutine: wait for the sprites to download (needed for WebGL), then build the café.
    System.Collections.IEnumerator Start()
    {
        yield return SpriteLibrary.Preload();
        BuildAll();
    }

    void BuildAll()
    {
        SetupCamera();

        GameObject managers = new GameObject("Managers");
        GameManager gm = managers.AddComponent<GameManager>();
        UpgradeManager upgrades = managers.AddComponent<UpgradeManager>();

        worldRoot = new GameObject("Cafe").transform;
        scenery = new GameObject("Scenery").transform;
        scenery.SetParent(worldRoot, false);
        BuildEnvironment();
        BuildKitchen();
        BuildDiningArea();
        BuildDesks();
        BuildDecor();
        MeshCombiner.CombineChildren(scenery); // WebGL speed: hundreds of boxes become a handful of meshes

        gm.playerSpawnPosition = new Vector2(3.5f, 2.5f); // in the kitchen lane
        PlayerController player = BuildPlayer(gm.playerSpawnPosition);
        player.GetComponent<PlayerInteraction>().popup = BuildPopup();
        CustomerSpawner spawner = BuildSpawner();
        UIManager ui = BuildUI(gm);

        upgrades.extraTableGroups = extraTableGroups;
        upgrades.plateStack = plateStack;
        upgrades.appliances = appliances.ToArray();
        upgrades.ResetAll(); // switches the extra tables off until they are bought

        gm.player = player;
        gm.playerInteraction = player.GetComponent<PlayerInteraction>();
        gm.spawner = spawner;
        gm.ui = ui;
        gm.upgrades = upgrades;
        gm.shopDesk = shopDeskObject; // only there during prep
    }

    // ---------------------------------------------------------------- camera

    // The 3D camera. Try changing these numbers and pressing Play.
    const float CameraElevation = 52f;    // degrees above the floor (90 = straight down like the old 2D view, lower = more sideways)
    const float CameraFov = 30f;          // vertical field of view (smaller = flatter, more zoomed)
    const float CameraDistance = 21f;     // how far back the camera sits (bigger = café looks smaller)
    const int LowResHeight = 360;         // the world is drawn this many pixels tall, then stretched (lower = chunkier)
    const float WallHeight = 2f;          // the top and side walls; the front wall is low so it does not block the view
    static readonly Vector3 CameraTarget = new Vector3(0f, 0.9f, 0f); // the floor spot in the middle of the screen

    void SetupCamera()
    {
        Camera cam = Camera.main;
        if (cam == null)
        {
            GameObject go = new GameObject("Main Camera");
            go.tag = "MainCamera";
            cam = go.AddComponent<Camera>();
            go.AddComponent<AudioListener>();
        }

        // Layout reminder: the floor is the X/Y plane, and UP is negative Z (see Blocks.cs).
        // The camera sits south of the café, above the floor, looking north and down.
        float e = CameraElevation * Mathf.Deg2Rad;
        Vector3 forward = new Vector3(0f, Mathf.Cos(e), Mathf.Sin(e));
        Vector3 up = new Vector3(0f, Mathf.Sin(e), -Mathf.Cos(e));
        cam.orthographic = false;
        cam.fieldOfView = CameraFov;
        cam.nearClipPlane = 0.5f;
        cam.farClipPlane = 80f;
        cam.transform.position = CameraTarget - forward * CameraDistance;
        cam.transform.rotation = Quaternion.LookRotation(forward, up);
        cam.clearFlags = CameraClearFlags.SolidColor;
        cam.backgroundColor = CafeTheme.Backdrop;
        cam.allowMSAA = false;

        LowResView lowRes = cam.GetComponent<LowResView>();
        if (lowRes == null) lowRes = cam.gameObject.AddComponent<LowResView>();
        lowRes.renderHeight = LowResHeight;
    }

    // ----------------------------------------------------------- world helpers

    /// <summary>An invisible solid box (the game logic collides on the flat floor).</summary>
    GameObject MakeSolid(string name, Vector2 pos, Vector2 size)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(worldRoot, false);
        go.transform.localPosition = pos;
        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = size;
        return go;
    }

    /// <summary>
    /// A solid 1x1 station: a collider, a 3D model (a prefab or built from code, see BlockModels.Make)
    /// and the Station component. The object is built switched off so topHeight is known before Awake runs.
    /// </summary>
    T AddStation<T>(string name, Vector2 pos, string modelKey) where T : Station
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(worldRoot, false);
        go.transform.localPosition = pos;
        go.SetActive(false);

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = Vector2.one;
        float top = BlockModels.Make(modelKey, go.transform);
        MeshCombiner.CombineChildren(go.transform);

        T station = go.AddComponent<T>();
        station.displayName = name;
        station.topHeight = top;
        go.SetActive(true);
        return station;
    }

    /// <summary>A solid wall: one collider on the floor plus a tall block with a lighter cap.</summary>
    void MakeWall(string name, Vector2 center, Vector2 size, float height)
    {
        GameObject wall = MakeSolid(name, center, size);
        Blocks.Box(wall.transform, "Wall Body", 0f, 0f, 0f, size.x, size.y, height, BlockModels.Brick);
        Blocks.Box(wall.transform, "Wall Cap", 0f, 0f, height, size.x + 0.06f, size.y + 0.06f, 0.1f, new Color(0.78f, 0.55f, 0.42f));
        MeshCombiner.CombineChildren(wall.transform);
    }

    // ------------------------------------------------------------- environment

    void BuildEnvironment()
    {
        // The café is 12 x 8 tiles. Kitchen = top right, dining area = the left side and the bottom (an L).
        Transform floor = new GameObject("Floor").transform;
        floor.SetParent(scenery, false);
        for (int ix = 0; ix < 12; ix++)
        {
            for (int iy = 0; iy < 8; iy++)
            {
                float x = -5.5f + ix;
                float y = -3.5f + iy;
                bool light = (ix + iy) % 2 == 0;
                bool kitchen = x > -2f && y > 0f;
                Color c = kitchen
                    ? (light ? new Color(0.82f, 0.84f, 0.86f) : new Color(0.76f, 0.78f, 0.8f))
                    : (light ? new Color(0.93f, 0.87f, 0.76f) : new Color(0.89f, 0.83f, 0.72f));
                string sprite = (kitchen ? "floor_kitchen_" : "floor_dining_") + (light ? "a" : "b");
                // a slab whose top sits exactly on the floor (height 0)
                Blocks.TexturedBox(floor, "Tile", sprite, x, y, -0.3f, 1f, 1f, 0.3f, c, 0.2f);
            }
        }

        // Entrance: a stone step and a mat in the gap of the front wall
        Blocks.Box(floor, "Door Step", 0f, -4.5f, -0.3f, 2f, 1f, 0.3f, new Color(0.55f, 0.47f, 0.4f));
        BlockModels.FloorSprite(scenery, "mat", -0.5f, -4.5f, 1f, 1f, new Color(0.6f, 0.35f, 0.3f));
        BlockModels.FloorSprite(scenery, "mat", 0.5f, -4.5f, 1f, 1f, new Color(0.6f, 0.35f, 0.3f));

        // Walls: tall at the back and sides, low at the front (the front has a 2-wide gap: the entrance)
        float lowWall = 0.5f;
        MakeWall("Wall Top", new Vector2(0f, 4.5f), new Vector2(14f, 1f), WallHeight);
        MakeWall("Wall Left", new Vector2(-6.5f, 0f), new Vector2(1f, 10f), WallHeight);
        MakeWall("Wall Right", new Vector2(6.5f, 0f), new Vector2(1f, 10f), WallHeight);
        MakeWall("Wall Bottom Left", new Vector2(-4f, -4.5f), new Vector2(6f, 1f), lowWall);
        MakeWall("Wall Bottom Right", new Vector2(4f, -4.5f), new Vector2(6f, 1f), lowWall);
        // Invisible block just outside the door so the player cannot walk out of the café
        MakeSolid("Door Blocker", new Vector2(0f, -5.2f), new Vector2(2f, 0.6f));

        // The brick pattern on the inside of the tall walls (one wall sprite per tile, two rows)
        for (int i = 0; i < 14; i++)
            for (int row = 0; row < 2; row++)
                Blocks.Decal(scenery, "Wall Tile", "wall", -6.5f + i, 3.995f, 0.5f + row, 1f, 1f, Vector2.up);
        for (int i = 0; i < 9; i++)
        {
            for (int row = 0; row < 2; row++)
            {
                Blocks.Decal(scenery, "Wall Tile", "wall", -5.995f, -4.5f + i, 0.5f + row, 1f, 1f, Vector2.left);
                Blocks.Decal(scenery, "Wall Tile", "wall", 5.995f, -4.5f + i, 0.5f + row, 1f, 1f, Vector2.right);
            }
        }

        // Plants by the door
        GameObject plantL = MakeSolid("Plant", new Vector2(-5.5f, -3.5f), Vector2.one);
        BlockModels.Make("Plant", plantL.transform);
        MeshCombiner.CombineChildren(plantL.transform);
        GameObject plantR = MakeSolid("Plant", new Vector2(5.5f, -3.5f), Vector2.one);
        BlockModels.Make("Plant", plantR.transform);
        MeshCombiner.CombineChildren(plantR.transform);
    }

    // ----------------------------------------------------------------- kitchen

    void BuildKitchen()
    {
        float top = 3.5f;
        int firstKitchenStation = Station.All.Count;

        // Back row along the top wall: ingredients, plates, prep, toaster and oven
        AddStation<CrateStation>("Bread Crate", new Vector2(-1.5f, top), "CrateBread").gives = ItemType.Bread;
        AddStation<CrateStation>("Cheese Crate", new Vector2(-0.5f, top), "CrateCheese").gives = ItemType.Cheese;
        AddStation<CrateStation>("Dough Crate", new Vector2(0.5f, top), "CrateDough").gives = ItemType.Dough;
        AddStation<CrateStation>("Cup Crate", new Vector2(1.5f, top), "CrateCups").gives = ItemType.Cup;
        plateStack = AddStation<PlateStack>("Plate Stack", new Vector2(2.5f, top), "PlateStack");
        AddStation<ChopBoard>("Chop Board", new Vector2(3.5f, top), "ChopBoard");

        // (the far corner stays empty so the oven next to it can be reached from above)
        ApplianceStation toaster = AddStation<ApplianceStation>("Toaster", new Vector2(4.5f, top), "Toaster");
        toaster.input = ItemType.Bread; toaster.output = ItemType.ToastedBread; toaster.cookTime = 5f;
        appliances.Add(toaster);

        ApplianceStation oven = AddStation<ApplianceStation>("Oven", new Vector2(5.5f, 2.5f), "Oven");
        oven.SetHomeRotation(270f); // the right-hand column faces west, into the kitchen
        oven.input = ItemType.Dough; oven.output = ItemType.Muffin; oven.cookTime = 6f;
        appliances.Add(oven);

        // Right-hand column down the right wall: oven, coffee, sink
        ApplianceStation coffee = AddStation<ApplianceStation>("Coffee Machine", new Vector2(5.5f, 1.5f), "CoffeeMachine");
        coffee.SetHomeRotation(270f);
        coffee.input = ItemType.Cup; coffee.output = ItemType.Coffee; coffee.cookTime = 4f;
        appliances.Add(coffee);

        SinkStation sink = AddStation<SinkStation>("Sink", new Vector2(5.5f, 0.5f), "Sink");
        sink.SetHomeRotation(270f);
        sink.plateStack = plateStack;

        // Little island for assembling plates (the bin sits at its right end)
        for (int i = 0; i < 3; i++)
            AddStation<CounterStation>("Counter", new Vector2(-0.5f + i, 1.5f), "Counter");
        AddStation<BinStation>("Bin", new Vector2(2.5f, 1.5f), "Bin");

        // Everything in the kitchen can be picked up and moved during prep
        for (int i = firstKitchenStation; i < Station.All.Count; i++) Station.All[i].movable = true;
    }

    // ------------------------------------------------------------- dining area

    void BuildDiningArea()
    {
        // Four tables from the start, two more that are bought at the shop.
        // The chair is always one tile below its table. Tables on the left side get a walking route
        // (waypoints) so customers go around the other tables instead of through them.
        Vector2[] spots =
        {
            new Vector2(-4.5f, 2.5f), new Vector2(-4.5f, -1.5f), new Vector2(-1.5f, -1.5f), new Vector2(1.5f, -1.5f),
            new Vector2(4.5f, -1.5f), new Vector2(-2.5f, 2.5f)
        };
        Vector3[][] routes =
        {
            new[] { new Vector3(0f, -0.5f), new Vector3(-3.5f, -0.5f), new Vector3(-3.5f, 1.5f) },
            new Vector3[0],
            new Vector3[0],
            new Vector3[0],
            new Vector3[0],
            new[] { new Vector3(0f, -0.5f), new Vector3(-2.5f, -0.5f) }
        };
        tables = new TableStation[spots.Length];
        extraTableGroups = new GameObject[spots.Length - 4][];

        for (int i = 0; i < spots.Length; i++)
        {
            Vector2 p = spots[i];
            TableStation table = AddStation<TableStation>("Table " + (i + 1), p, "Table");
            table.seatPosition = new Vector3(p.x, p.y - 1f, 0f);
            table.route = routes[i];
            tables[i] = table;

            // Chair (decoration only; people simply stand in it)
            GameObject chair = new GameObject("Chair");
            chair.transform.SetParent(worldRoot, false);
            chair.transform.localPosition = new Vector3(p.x, p.y - 1f, 0f);
            BlockModels.Make("Chair", chair.transform);
            MeshCombiner.CombineChildren(chair.transform);

            if (i >= 4) extraTableGroups[i - 4] = new[] { table.gameObject, chair };
        }
    }

    // -------------------------------------------------------------------- desks

    /// <summary>The two prep-phase desks by the entrance: the shop and the bell that opens the café.</summary>
    void BuildDesks()
    {
        shopDeskObject = AddStation<ShopDeskStation>("Shop Desk", new Vector2(-2.5f, -3.5f), "ShopDesk").gameObject;
        AddStation<StartDeskStation>("Bell Desk", new Vector2(2.5f, -3.5f), "BellDesk");
    }

    // ------------------------------------------------------------- decorations

    /// <summary>Rugs, wall decorations and a sleeping cat. Missing sprites just draw nothing.</summary>
    void BuildDecor()
    {
        // Floor: a big rug in the dining area and a runner along the kitchen lane
        BlockModels.FloorSprite(scenery, "rug", 0f, -2f, 4f, 3f, new Color(0.82f, 0.5f, 0.42f));
        BlockModels.FloorSprite(scenery, "runner", 1f, 2.5f, 5f, 1f, new Color(0.45f, 0.58f, 0.75f));

        // Walls: each decoration hangs on the inside of a wall
        object[][] wall =
        {
            new object[] { "window", -5.5f, 4.5f },   new object[] { "frame_a", -4.5f, 4.5f },
            new object[] { "menu_board", -3.5f, 4.5f }, new object[] { "window", -2.5f, 4.5f },
            new object[] { "shelf", -1.5f, 4.5f },    new object[] { "frame_b", -0.5f, 4.5f },
            new object[] { "clock", 0.5f, 4.5f },     new object[] { "window", 1.5f, 4.5f },
            new object[] { "shelf", 2.5f, 4.5f },     new object[] { "frame_a", 3.5f, 4.5f },
            new object[] { "window", 4.5f, 4.5f },    new object[] { "shelf", 5.5f, 4.5f },
            new object[] { "frame_a", -6.5f, 2.5f },  new object[] { "window", -6.5f, -0.5f },
            new object[] { "frame_b", -6.5f, -2.5f }, new object[] { "shelf", 6.5f, 2.5f },
            new object[] { "frame_b", 6.5f, -0.5f },  new object[] { "frame_a", 6.5f, -2.5f },
        };
        foreach (object[] d in wall)
        {
            string sprite = (string)d[0];
            float x = (float)d[1];
            float y = (float)d[2];
            float h = sprite == "shelf" ? 1.2f : 1.45f;
            if (y > 4f)       Blocks.Decal(scenery, "Wall " + sprite, sprite, x, 3.98f, h, 0.85f, 0.85f, Vector2.up);
            else if (x < -6f) Blocks.Decal(scenery, "Wall " + sprite, sprite, -5.98f, y, h, 0.85f, 0.85f, Vector2.left);
            else              Blocks.Decal(scenery, "Wall " + sprite, sprite, 5.98f, y, h, 0.85f, 0.85f, Vector2.right);
        }

        // A sleeping cat and a tall plant on the left
        GameObject cat = MakeSolid("Cat", new Vector2(-5.5f, 0.5f), Vector2.one);
        BlockModels.Make("CatBed", cat.transform);
        MeshCombiner.CombineChildren(cat.transform);
        cat.AddComponent<SleepyZ>();
        GameObject tall = MakeSolid("Tall Plant", new Vector2(-5.5f, 1.5f), Vector2.one);
        BlockModels.Make("TallPlant", tall.transform);
        MeshCombiner.CombineChildren(tall.transform);
    }

    // ------------------------------------------------------------------ player

    PlayerController BuildPlayer(Vector2 spawn)
    {
        GameObject go = new GameObject("Player");
        go.transform.position = spawn;

        BoxCollider2D col = go.AddComponent<BoxCollider2D>();
        col.size = new Vector2(0.5f, 0.5f);
        go.AddComponent<Rigidbody2D>();
        PlayerController controller = go.AddComponent<PlayerController>();
        PlayerInteraction interaction = go.AddComponent<PlayerInteraction>();

        interaction.person = Person.Create(go.transform, new Color(0.3f, 0.52f, 0.9f), new Color(0.98f, 0.82f, 0.68f),
                                           new Color(0.3f, 0.18f, 0.12f), new Color(0.25f, 0.3f, 0.5f));
        interaction.heldView = ItemView.Create(go.transform, 0.4f, 1.3f, 1.8f, 12);
        return controller;
    }

    // --------------------------------------------------------------- customers

    CustomerSpawner BuildSpawner()
    {
        GameObject go = new GameObject("Customer Spawner");
        CustomerSpawner spawner = go.AddComponent<CustomerSpawner>();
        spawner.customerTemplate = BuildCustomerTemplate();
        spawner.tables = tables;
        spawner.spawnPoint = new Vector3(0f, -6f, 0f);
        spawner.doorPoint = new Vector3(0f, -3.3f, 0f);
        spawner.exitPoint = new Vector3(0f, -6f, 0f);
        return spawner;
    }

    SpriteRenderer MakeChildSprite(Transform parent, string name, Vector3 pos, Vector2 size, Color color, int order)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(parent, false);
        go.transform.localPosition = pos;
        go.transform.localScale = new Vector3(size.x, size.y, 1f);
        SpriteRenderer sr = go.AddComponent<SpriteRenderer>();
        sr.sprite = SpriteFactory.Square;
        sr.color = color;
        sr.sortingOrder = order;
        return sr;
    }

    CustomerController BuildCustomerTemplate()
    {
        GameObject root = new GameObject("Customer (Template)");
        root.transform.SetParent(worldRoot, false);
        CustomerController c = root.AddComponent<CustomerController>();

        c.person = Person.Create(root.transform, new Color(0.85f, 0.5f, 0.4f), new Color(0.96f, 0.8f, 0.65f),
                                 new Color(0.3f, 0.18f, 0.12f), new Color(0.35f, 0.32f, 0.4f));

        // Order bubble floating above the table (the customer sits one tile below it): white box + dish icon + name.
        // "z" is height here, so -2.1 means 2.1 tiles up. The bubble always faces the camera.
        GameObject bubble = new GameObject("Order Bubble");
        bubble.transform.SetParent(root.transform, false);
        bubble.transform.localPosition = new Vector3(0f, 1f, -2.1f);
        bubble.transform.localScale = new Vector3(1.3f, 1.3f, 1f); // a bigger bubble is easier to read
        Billboard.Add(bubble);
        SpriteRenderer bubbleBg = MakeChildSprite(bubble.transform, "Bubble Background", Vector3.zero, new Vector2(2.4f, 0.7f), Color.white, 8);
        Sprite bubbleArt = SpriteLibrary.GetSliced("popup_bubble", SpriteLibrary.SliceBorder, SpriteLibrary.PixelsPerUnit);
        if (bubbleArt != null)
        {
            bubbleBg.sprite = bubbleArt;
            bubbleBg.color = Color.white;
            bubbleBg.drawMode = SpriteDrawMode.Sliced;
            bubbleBg.size = new Vector2(2.4f, 0.8f);
            bubbleBg.transform.localScale = Vector3.one;
            Sprite tailArt = SpriteLibrary.Get("popup_tail");
            if (tailArt != null)
                MakeChildSprite(bubble.transform, "Bubble Tail", new Vector3(0f, -0.4f - 0.4375f, 0f), Vector2.one, Color.white, 7).sprite = tailArt;
        }
        c.orderIcon = MakeChildSprite(bubble.transform, "Order Icon", new Vector3(-0.85f, 0f, 0f), new Vector2(0.6f, 0.6f), Color.white, 9);

        GameObject textObj = new GameObject("Order Text");
        textObj.transform.SetParent(bubble.transform, false);
        textObj.transform.localPosition = new Vector3(0.3f, 0f, 0f);
        TextMeshPro text = textObj.AddComponent<TextMeshPro>();
        text.fontSize = 3f;
        text.alignment = TextAlignmentOptions.Center;
        text.fontStyle = FontStyles.Bold;
        text.sortingOrder = 10;
        text.rectTransform.sizeDelta = new Vector2(1.6f, 0.6f);
        CafeTheme.Style(text);
        c.orderBubble = bubble;
        c.orderText = text;

        // The bars float just above the table (x, y on the floor, height)
        c.patienceBar = WorldBar.Create(root.transform, new Vector3(0f, 1f, 1.2f), 1.3f, 0.22f, 6);
        c.orderBar = WorldBar.Create(root.transform, new Vector3(0f, 1f, 1.2f), 1.3f, 0.22f, 6);
        bubble.AddComponent<PopIn>();

        root.SetActive(false); // template only; the spawner clones and activates copies
        return c;
    }

    // ---------------------------------------------------------------------- UI

    RectTransform MakeRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return go.GetComponent<RectTransform>();
    }

    RectTransform MakePanel(string name, Transform parent, Color color)
    {
        RectTransform rt = MakeRect(name, parent);
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        return rt;
    }

    TextMeshProUGUI MakeText(Transform parent, string name, string content, float size, TextAlignmentOptions align,
        Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 box)
    {
        RectTransform rt = MakeRect(name, parent);
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = box;

        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = content;
        t.fontSize = size;
        t.alignment = align;
        t.color = CafeTheme.Cocoa;
        t.raycastTarget = false;
        CafeTheme.Style(t);
        return t;
    }

    // ---- Speech bubble above the station you are facing

    InteractionPopup BuildPopup()
    {
        GameObject root = new GameObject("Interaction Popup");
        root.transform.SetParent(worldRoot, false);
        Billboard.Add(root); // always faces the camera
        InteractionPopup popup = root.AddComponent<InteractionPopup>();

        GameObject bg = new GameObject("Bubble");
        bg.transform.SetParent(root.transform, false);
        SpriteRenderer bgRenderer = bg.AddComponent<SpriteRenderer>();
        Sprite sliced = SpriteLibrary.GetSliced("popup_bubble", SpriteLibrary.SliceBorder, SpriteLibrary.PixelsPerUnit);
        if (sliced != null)
        {
            bgRenderer.sprite = sliced;
            bgRenderer.drawMode = SpriteDrawMode.Sliced;
            bgRenderer.color = Color.white;
            popup.slicedBackground = true;
        }
        else
        {
            bgRenderer.sprite = SpriteFactory.Square;
            bgRenderer.color = new Color(1f, 0.97f, 0.9f);
        }
        bgRenderer.sortingOrder = 40;

        GameObject tailObj = new GameObject("Tail");
        tailObj.transform.SetParent(root.transform, false);
        SpriteRenderer tailRenderer = tailObj.AddComponent<SpriteRenderer>();
        Sprite tailSprite = SpriteLibrary.Get("popup_tail");
        if (tailSprite != null)
        {
            tailRenderer.sprite = tailSprite;
            popup.tailOffset = 0.4375f;
        }
        else
        {
            tailRenderer.sprite = SpriteFactory.Square;
            tailRenderer.color = new Color(1f, 0.97f, 0.9f);
            tailObj.transform.localScale = new Vector3(0.25f, 0.25f, 1f);
            tailObj.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            popup.tailOffset = 0.05f;
        }
        tailRenderer.sortingOrder = 41;

        GameObject textObj = new GameObject("Text");
        textObj.transform.SetParent(root.transform, false);
        TextMeshPro text = textObj.AddComponent<TextMeshPro>();
        text.fontSize = 3.4f;
        text.alignment = TextAlignmentOptions.Center;
        text.color = new Color(0.25f, 0.16f, 0.1f);
        text.sortingOrder = 42;
        text.rectTransform.sizeDelta = new Vector2(5f, 1f);
        CafeTheme.Style(text);

        popup.background = bgRenderer;
        popup.tail = tailRenderer;
        popup.text = text;
        root.SetActive(false);
        return popup;
    }

    // ---- UI helpers

    enum ButtonStyle { Primary, Soft, Quiet }

    /// <summary>An Image placed with anchors. "rounded" uses the 9-sliced ui_panel sprite when it exists.</summary>
    Image MakeImage(Transform parent, string name, Color color, bool rounded,
        Vector2 anchor, Vector2 pivot, Vector2 pos, Vector2 size)
    {
        RectTransform rt = MakeRect(name, parent);
        rt.anchorMin = anchor;
        rt.anchorMax = anchor;
        rt.pivot = pivot;
        rt.anchoredPosition = pos;
        rt.sizeDelta = size;

        Image img = rt.gameObject.AddComponent<Image>();
        img.color = color;
        img.raycastTarget = false;
        if (rounded)
        {
            Sprite panel = SpriteLibrary.GetSliced("ui_panel", SpriteLibrary.SliceBorder, SpriteLibrary.UIPixelsPerUnit);
            if (panel != null)
            {
                img.sprite = panel;
                img.type = Image.Type.Sliced;
            }
        }
        return img;
    }

    /// <summary>A rounded "paper card": soft shadow plus a hand-drawn-looking colored edge.</summary>
    Image MakeCard(Transform parent, string name, Color fill, Color edge, Vector2 anchor, Vector2 pivot,
        Vector2 pos, Vector2 size, float edgeWidth = 4f)
    {
        Image img = MakeImage(parent, name, fill, true, anchor, pivot, pos, size);

        Shadow shadow = img.gameObject.AddComponent<Shadow>();
        shadow.effectColor = new Color(0.25f, 0.12f, 0.08f, 0.3f);
        shadow.effectDistance = new Vector2(0f, -9f);

        Outline outline = img.gameObject.AddComponent<Outline>();
        outline.effectColor = edge;
        outline.effectDistance = new Vector2(edgeWidth, edgeWidth);
        return img;
    }

    /// <summary>A pixel-art icon (skipped when the sprite does not exist).</summary>
    void MakeIcon(Transform parent, string spriteName, Vector2 pos, float size)
    {
        Sprite sprite = SpriteLibrary.Get(spriteName);
        if (sprite == null) return;
        Vector2 c = new Vector2(0.5f, 0.5f);
        Image img = MakeImage(parent, "Icon " + spriteName, Color.white, false, c, c, pos, new Vector2(size, size));
        img.sprite = sprite;
        img.preserveAspect = true;
    }

    /// <summary>Creates a button and returns its label so it can be changed later.</summary>
    TextMeshProUGUI MakeButton(Transform parent, string label, Vector2 pos, UnityEngine.Events.UnityAction onClick,
        float width = 520f, float fontSize = 42f, ButtonStyle style = ButtonStyle.Primary)
    {
        Color fill, edge, textColor;
        switch (style)
        {
            case ButtonStyle.Soft:
                fill = CafeTheme.Butter; edge = CafeTheme.ButterDark; textColor = CafeTheme.Cocoa; break;
            case ButtonStyle.Quiet:
                fill = CafeTheme.PaperDeep; edge = CafeTheme.Border; textColor = CafeTheme.Cocoa; break;
            default:
                fill = CafeTheme.Terracotta; edge = CafeTheme.TerracottaDark; textColor = CafeTheme.Cream; break;
        }

        Vector2 c = new Vector2(0.5f, 0.5f);
        Vector2 size = new Vector2(width, 96f);

        Image img = MakeCard(parent, label + " Button", fill, edge, c, c, pos, size);
        img.raycastTarget = true;

        Button button = img.gameObject.AddComponent<Button>();
        button.targetGraphic = img;
        // The button's own colour is the fill; the tint only brightens / darkens it a little.
        ColorBlock colors = button.colors;
        colors.normalColor = new Color(0.95f, 0.95f, 0.95f);
        colors.highlightedColor = Color.white;
        colors.pressedColor = new Color(0.8f, 0.8f, 0.8f);
        colors.selectedColor = new Color(0.95f, 0.95f, 0.95f);
        colors.fadeDuration = 0.08f;
        button.colors = colors;
        button.onClick.AddListener(onClick);

        TextMeshProUGUI t = MakeText(img.transform, "Text", label, fontSize, TextAlignmentOptions.Center, c, c, Vector2.zero, size);
        t.color = textColor;
        t.fontStyle = FontStyles.Bold;
        return t;
    }

    UIManager BuildUI(GameManager gm)
    {
        // EventSystem (needed for button clicks)
        if (FindExistingEventSystem() == null)
        {
            GameObject es = new GameObject("EventSystem", typeof(EventSystem));
#if ENABLE_INPUT_SYSTEM && !ENABLE_LEGACY_INPUT_MANAGER
            UnityEngine.InputSystem.UI.InputSystemUIInputModule module =
                es.AddComponent<UnityEngine.InputSystem.UI.InputSystemUIInputModule>();
            module.AssignDefaultActions();
#else
            es.AddComponent<StandaloneInputModule>();
#endif
        }

        GameObject canvasObj = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        CanvasScaler scaler = canvasObj.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;

        UIManager ui = canvasObj.AddComponent<UIManager>();
        Transform root = canvasObj.transform;
        MakeVignette(root);

        Vector2 topLeft = new Vector2(0f, 1f), topCenter = new Vector2(0.5f, 1f), topRight = new Vector2(1f, 1f);
        Vector2 center = new Vector2(0.5f, 0.5f);
        Color paper = CafeTheme.Paper;
        Color edge = CafeTheme.Border;
        Color cocoa = CafeTheme.Cocoa;
        Color soft = CafeTheme.CocoaSoft;
        Color accent = CafeTheme.TerracottaText;

        // ================================================================== HUD
        RectTransform hud = MakeRect("HUD", root);
        hud.anchorMin = Vector2.zero; hud.anchorMax = Vector2.one;
        hud.offsetMin = Vector2.zero; hud.offsetMax = Vector2.zero;
        ui.hudRoot = hud.gameObject;

        // ---- Top bar: a strip of paper with a wooden edge
        Image bar = MakeImage(hud, "Top Bar", paper, false, topCenter, topCenter, Vector2.zero, new Vector2(0f, 84f));
        bar.rectTransform.anchorMin = new Vector2(0f, 1f);
        bar.rectTransform.anchorMax = new Vector2(1f, 1f);
        bar.rectTransform.sizeDelta = new Vector2(0f, 84f);
        Image barEdge = MakeImage(bar.transform, "Edge", edge, false, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), Vector2.zero, new Vector2(0f, 7f));
        barEdge.rectTransform.anchorMin = new Vector2(0f, 0f);
        barEdge.rectTransform.anchorMax = new Vector2(1f, 0f);
        barEdge.rectTransform.sizeDelta = new Vector2(0f, 7f);

        Image badge = MakeCard(bar.transform, "Day Badge", CafeTheme.Terracotta, CafeTheme.TerracottaDark, topLeft, topLeft, new Vector2(18f, -12f), new Vector2(210f, 54f), 3f);
        ui.dayText = MakeText(badge.transform, "Day", "", 30, TextAlignmentOptions.Center, center, center, Vector2.zero, new Vector2(210f, 54f));
        ui.dayText.color = CafeTheme.Cream;
        ui.dayText.fontStyle = FontStyles.Bold;

        ui.moneyText = MakeText(bar.transform, "Money", "", 40, TextAlignmentOptions.MidlineLeft, topLeft, topLeft, new Vector2(256f, -4f), new Vector2(560f, 66f));

        ui.timeText = MakeText(bar.transform, "Time", "", 34, TextAlignmentOptions.Center, topCenter, topCenter, new Vector2(0f, -4f), new Vector2(420f, 44f));
        Image barBg = MakeCard(bar.transform, "Time Bar", CafeTheme.PaperDeep, edge, topCenter, topCenter, new Vector2(0f, -50f), new Vector2(440f, 16f), 3f);
        Image fill = MakeImage(barBg.transform, "Fill", CafeTheme.Butter, true, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), Vector2.zero, Vector2.zero);
        fill.rectTransform.anchorMin = Vector2.zero;
        fill.rectTransform.anchorMax = Vector2.one;
        fill.rectTransform.offsetMin = Vector2.zero;
        fill.rectTransform.offsetMax = Vector2.zero;
        ui.timeBarFill = fill;

        ui.servedText = MakeText(bar.transform, "Served", "", 30, TextAlignmentOptions.MidlineRight, topRight, topRight, new Vector2(-250f, -4f), new Vector2(230f, 66f));
        ui.missedText = MakeText(bar.transform, "Missed", "", 30, TextAlignmentOptions.MidlineRight, topRight, topRight, new Vector2(-18f, -4f), new Vector2(230f, 66f));


        // ---- Right margin: recipes
        Image recipeCard = MakeCard(hud, "Recipes Card", paper, edge, topRight, topRight, new Vector2(-16f, -112f), new Vector2(264f, 576f));
        ui.recipeCardRect = recipeCard.rectTransform;
        ui.recipesText = MakeText(recipeCard.transform, "Recipes", "", 22, TextAlignmentOptions.TopLeft, topLeft, topLeft, new Vector2(18f, -64f), new Vector2(232f, 500f));
        // Clickable header: folds the recipe card away (the Q key does the same)
        Image recipeHeader = MakeImage(recipeCard.transform, "Recipes Header", Color.clear, false, topCenter, topCenter, Vector2.zero, new Vector2(264f, 60f));
        recipeHeader.raycastTarget = true;
        Button recipeButton = recipeHeader.gameObject.AddComponent<Button>();
        recipeButton.targetGraphic = recipeHeader;
        recipeButton.transition = Selectable.Transition.None;
        recipeButton.onClick.AddListener(() => ui.ToggleRecipes());
        ui.recipeHeaderText = MakeText(recipeHeader.transform, "Header Text", "v  <b>RECIPES</b>  <size=70%>[Q]</size>", 26, TextAlignmentOptions.Center, center, center, Vector2.zero, new Vector2(250f, 56f));
        ui.recipeHeaderText.color = accent;

        // ---- Message toast (shows when you serve, mess up, or lose a customer)
        Image msgPanel = MakeCard(hud, "Message Panel", paper, edge, topCenter, topCenter, new Vector2(0f, -102f), new Vector2(1000f, 64f));
        ui.messagePanelImage = msgPanel;
        ui.messageText = MakeText(msgPanel.transform, "Message", "", 32, TextAlignmentOptions.Center, center, center, Vector2.zero, new Vector2(980f, 60f));
        msgPanel.gameObject.SetActive(false);

        // ---- Prep banner
        Image banner = MakeCard(hud, "Prep Banner", paper, CafeTheme.ButterDark, topCenter, topCenter, new Vector2(0f, -184f), new Vector2(1150f, 176f), 5f);
        ui.prepBannerRoot = banner.gameObject;
        ui.prepBannerText = MakeText(banner.transform, "Text", "", 32, TextAlignmentOptions.Center, center, center, Vector2.zero, new Vector2(1110f, 166f));
        banner.gameObject.SetActive(false);

        // ================================================================== Main menu
        RectTransform menu = MakePanel("Main Menu", root, CafeTheme.Dim);
        ui.menuPanel = menu.gameObject;
        MakeCard(menu, "Card", paper, edge, center, center, Vector2.zero, new Vector2(1100f, 820f), 7f);
        // A little garland of diamonds along the top of the card
        Color[] garland = { CafeTheme.Terracotta, CafeTheme.Butter, CafeTheme.Sage, CafeTheme.Butter };
        for (int i = 0; i < 13; i++)
        {
            Image flag = MakeImage(menu, "Garland " + i, garland[i % garland.Length], true, center, center, new Vector2(-480f + 80f * i, 376f), new Vector2(34f, 34f));
            flag.rectTransform.localRotation = Quaternion.Euler(0f, 0f, 45f);
        }
        TextMeshProUGUI title = MakeText(menu, "Title", "Little Café", 120, TextAlignmentOptions.Center, center, center, new Vector2(0f, 270f), new Vector2(1000f, 160f));
        title.color = accent;
        title.fontStyle = FontStyles.Bold;
        ui.menuTitle = title.rectTransform;
        MakeText(menu, "Tagline", "a cozy little corner shop", 40, TextAlignmentOptions.Center, center, center, new Vector2(0f, 175f), new Vector2(1000f, 60f)).color = soft;
        string[] menuIcons = { "player_down", "customer_1", "coffee", "dish_muffin", "dish_sandwich" };
        for (int i = 0; i < menuIcons.Length; i++) MakeIcon(menu, menuIcons[i], new Vector2(-260f + 130f * i, 80f), 96f);
        MakeButton(menu, "Start Game", new Vector2(0f, -40f), () => gm.StartNewGame());
        MakeButton(menu, "How to Play", new Vector2(0f, -150f), () => ui.ShowHowToPlay(), 520f, 42f, ButtonStyle.Soft);
        MakeButton(menu, "Quit", new Vector2(0f, -260f), () => ui.QuitGame(), 520f, 42f, ButtonStyle.Quiet);
        MakeText(menu, "Hint", "press Enter or Space to start", 28, TextAlignmentOptions.Center, center, center, new Vector2(0f, -338f), new Vector2(800f, 40f)).color = soft;
        ui.menuTipText = MakeText(menu, "Tip", "", 28, TextAlignmentOptions.Center, center, center, new Vector2(0f, -384f), new Vector2(1000f, 40f));
        ui.menuTipText.color = accent;
        ui.menuTipText.fontStyle = FontStyles.Italic;

        // ---- How to play (opened from the main menu)
        RectTransform howTo = MakePanel("How To Play", menu, CafeTheme.Backdrop);
        ui.howToPlayPanel = howTo.gameObject;
        MakeCard(howTo, "Card", paper, edge, center, center, Vector2.zero, new Vector2(1700f, 920f), 7f);
        MakeText(howTo, "Title", "How to Play", 90, TextAlignmentOptions.Center, center, center, new Vector2(0f, 380f), new Vector2(1500f, 120f)).color = accent;
        MakeText(howTo, "Text",
            "<color=#C8694A><b>CONTROLS</b></color>\n" +
            "WASD / Arrow keys: walk (you use whatever you are facing)\n" +
            "E: grab, place and serve     Hold F: chop and wash     Esc: pause\n\n" +
            "<color=#C8694A><b>HOW A DAY WORKS</b></color>\n" +
            "Each day starts with prep time: visit the Shop desk to buy upgrades,\n" +
            "then ring the Bell desk by the entrance to open the café.\n" +
            "Customers sit down and wait to order: press E at their table (blue bar) to take it.\n" +
            "Then make what they want and serve it before their patience bar runs out.\n" +
            "Quicker service means bigger tips.\n" +
            "Dirty plates go in the sink - wash them to get plates back.\n" +
            "In prep you can rearrange the kitchen: face a station, press F to pick it up, R to turn it, F to set it down.\n\n" +
            "<color=#C8694A><b>RECIPES</b></color>\n" +
            "Coffee: Cup > Coffee Machine\n" +
            "Muffin: Dough > Oven, then onto a Plate\n" +
            "Sandwich (from day 2): Bread > Toaster + Cheese > Chop Board, both onto a Plate",
            30, TextAlignmentOptions.Center, center, center, new Vector2(0f, 30f), new Vector2(1600f, 700f));
        MakeButton(howTo, "Back", new Vector2(0f, -400f), () => ui.HideHowToPlay());
        howTo.gameObject.SetActive(false);

        // ================================================================== End-of-day summary
        RectTransform summary = MakePanel("Day Summary", root, CafeTheme.Dim);
        ui.summaryPanel = summary.gameObject;
        MakeCard(summary, "Card", paper, edge, center, center, Vector2.zero, new Vector2(1000f, 920f), 7f);
        ui.summaryTitle = MakeText(summary, "Title", "Day Complete!", 90, TextAlignmentOptions.Center, center, center, new Vector2(0f, 340f), new Vector2(900f, 130f));
        ui.summaryTitle.color = accent;
        ui.summaryTitle.fontStyle = FontStyles.Bold;
        ui.summaryText = MakeText(summary, "Results", "", 46, TextAlignmentOptions.Center, center, center, new Vector2(0f, 120f), new Vector2(900f, 340f));
        MakeButton(summary, "Prep Next Day", new Vector2(0f, -140f), () => gm.NextDay());
        MakeButton(summary, "Restart", new Vector2(0f, -250f), () => gm.StartNewGame(), 520f, 42f, ButtonStyle.Soft);
        MakeButton(summary, "Main Menu", new Vector2(0f, -360f), () => gm.ReturnToMenu(), 520f, 42f, ButtonStyle.Quiet);

        // ================================================================== Shop (keys 1-3 buy, Esc closes)
        RectTransform shop = MakePanel("Shop", root, CafeTheme.Dim);
        ui.shopPanel = shop.gameObject;
        MakeCard(shop, "Card", paper, edge, center, center, Vector2.zero, new Vector2(1550f, 900f), 7f);
        MakeText(shop, "Title", "Café Shop", 90, TextAlignmentOptions.Center, center, center, new Vector2(0f, 370f), new Vector2(1400f, 130f)).color = accent;
        ui.shopText = MakeText(shop, "Money", "", 44, TextAlignmentOptions.Center, center, center, new Vector2(0f, 265f), new Vector2(1400f, 130f));
        ui.shopButtonTexts = new TMP_Text[3];
        string[] offerIcons = { "table", "plate", "coffee_machine" };
        for (int i = 0; i < 3; i++)
        {
            int index = i; // captured by the click handler
            float y = 140f - 120f * i;
            MakeIcon(shop, offerIcons[i], new Vector2(-705f, y), 72f);
            ui.shopButtonTexts[i] = MakeButton(shop, "Offer " + (i + 1), new Vector2(0f, y), () => ui.BuyButton(index), 1300f, 38f, ButtonStyle.Soft);
        }
        MakeButton(shop, "Close", new Vector2(0f, -240f), () => ui.CloseShopButton());
        MakeText(shop, "Hint", "press 1-3 to buy     Esc to close", 28, TextAlignmentOptions.Center, center, center, new Vector2(0f, -330f), new Vector2(1000f, 40f)).color = soft;
        shop.gameObject.SetActive(false);

        // ================================================================== Pause menu (Esc / P toggles it)
        RectTransform pause = MakePanel("Pause Menu", root, CafeTheme.Dim);
        ui.pausePanel = pause.gameObject;
        MakeCard(pause, "Card", paper, edge, center, center, Vector2.zero, new Vector2(1300f, 800f), 7f);
        MakeText(pause, "Title", "Taking a Break", 90, TextAlignmentOptions.Center, center, center, new Vector2(0f, 320f), new Vector2(1100f, 140f)).color = accent;
        MakeButton(pause, "Resume", new Vector2(-330f, 100f), () => gm.TogglePause(), 480f);
        MakeButton(pause, "Restart Game", new Vector2(-330f, -10f), () => gm.StartNewGame(), 480f, 42f, ButtonStyle.Soft);
        MakeButton(pause, "Main Menu", new Vector2(-330f, -120f), () => gm.ReturnToMenu(), 480f, 42f, ButtonStyle.Quiet);
        MakeText(pause, "Hint", "press Esc or P to resume", 28, TextAlignmentOptions.Center, center, center, new Vector2(-330f, -250f), new Vector2(500f, 40f)).color = soft;
        MakeCard(pause, "Info Card", CafeTheme.PaperDeep, edge, center, center, new Vector2(290f, -10f), new Vector2(620f, 600f), 4f);
        ui.pauseInfoText = MakeText(pause, "Info", "", 24, TextAlignmentOptions.TopLeft, center, center, new Vector2(290f, -10f), new Vector2(570f, 550f));
        pause.gameObject.SetActive(false);

        return ui;
    }

    /// <summary>Soft dark corners over the whole screen (drawn under the HUD) for a snug, lamp-lit feel.</summary>
    void MakeVignette(Transform root)
    {
        const int size = 64;
        Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.filterMode = FilterMode.Bilinear;
        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                float dx = (x + 0.5f) / size * 2f - 1f;
                float dy = (y + 0.5f) / size * 2f - 1f;
                float d = Mathf.Sqrt(dx * dx + dy * dy) / 1.414f;     // 0 in the middle, 1 in the corners
                float a = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, d)) * 0.5f;
                tex.SetPixel(x, y, new Color(0.17f, 0.08f, 0.05f, a));
            }
        }
        tex.Apply();

        RectTransform rt = MakeRect("Vignette", root);
        rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero; rt.offsetMax = Vector2.zero;
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = Sprite.Create(tex, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f), 100f);
        img.raycastTarget = false;
        rt.SetAsFirstSibling();
    }

    static EventSystem FindExistingEventSystem()
    {
#if UNITY_2023_1_OR_NEWER
        return FindFirstObjectByType<EventSystem>();
#else
        return FindObjectOfType<EventSystem>();
#endif
    }
}
