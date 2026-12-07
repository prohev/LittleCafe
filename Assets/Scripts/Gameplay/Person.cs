using UnityEngine;

/// <summary>
/// A little blocky person (the player and the customers): legs, body, arms, a head with hair and two eyes.
/// The eyes move to the side the person is facing. Built from boxes, so no model files are needed.
/// </summary>
public class Person : MonoBehaviour
{
    [SerializeField] Transform visual; 
    [SerializeField] Transform eyeLeft, eyeRight;
    [SerializeField] GameObject legs;
    [SerializeField] GameObject shirtBody, armLeft, armRight, hairTop, hairBack;
    Vector2 facing = Vector2.down;
    bool seated;

    public static Person Create(Transform parent, Color shirt, Color skin, Color hair, Color pants)
    {
        GameObject root = new GameObject("Person");
        root.transform.SetParent(parent, false);
        Person p = root.AddComponent<Person>();
        p.visual = root.transform;

        Color dark = new Color(0.16f, 0.1f, 0.1f);

        // soft blob shadow on the floor so the person looks grounded
        GameObject shadow = new GameObject("Shadow");
        shadow.transform.SetParent(parent, false);
        shadow.transform.localPosition = new Vector3(0f, 0f, -0.02f);
        shadow.transform.localScale = new Vector3(0.6f, 0.42f, 1f);
        SpriteRenderer shadowRenderer = shadow.AddComponent<SpriteRenderer>();
        shadowRenderer.sprite = SpriteFactory.Square;
        shadowRenderer.color = new Color(0.1f, 0.05f, 0.03f, 0.28f);

        // legs
        p.legs = new GameObject("Legs");
        p.legs.transform.SetParent(root.transform, false);
        Blocks.Box(p.legs.transform, "Leg", -0.09f, 0f, 0f, 0.14f, 0.16f, 0.32f, pants);
        Blocks.Box(p.legs.transform, "Leg", 0.09f, 0f, 0f, 0.14f, 0.16f, 0.32f, pants);

        // body and arms
        p.shirtBody = Blocks.Box(root.transform, "Body", 0f, 0f, 0.3f, 0.4f, 0.26f, 0.46f, shirt);
        p.armLeft = Blocks.Box(root.transform, "Arm", -0.26f, 0f, 0.34f, 0.11f, 0.13f, 0.38f, shirt);
        p.armRight = Blocks.Box(root.transform, "Arm", 0.26f, 0f, 0.34f, 0.11f, 0.13f, 0.38f, shirt);
        Blocks.Box(root.transform, "Hand", -0.26f, 0f, 0.3f, 0.1f, 0.12f, 0.08f, skin);
        Blocks.Box(root.transform, "Hand", 0.26f, 0f, 0.3f, 0.1f, 0.12f, 0.08f, skin);

        // head, hair and eyes
        Blocks.Box(root.transform, "Head", 0f, 0f, 0.76f, 0.36f, 0.34f, 0.34f, skin);
        p.hairTop = Blocks.Box(root.transform, "Hair Top", 0f, 0f, 1.04f, 0.4f, 0.38f, 0.12f, hair);
        p.hairBack = Blocks.Box(root.transform, "Hair Back", 0f, 0f, 0.8f, 0.4f, 0.38f, 0.3f, hair);
        p.hairBack.transform.localScale = new Vector3(0.4f, 0.38f, 0.3f);
        p.eyeLeft = Blocks.Box(root.transform, "Eye", 0f, 0f, 0.92f, 0.06f, 0.05f, 0.07f, dark).transform;
        p.eyeRight = Blocks.Box(root.transform, "Eye", 0f, 0f, 0.92f, 0.06f, 0.05f, 0.07f, dark).transform;

        p.SetFacing(Vector2.down);
        return p;
    }

    /// <summary>Turns the face (and the hair, which wraps the back and sides of the head) towards a direction on the floor.</summary>
    public void SetFacing(Vector2 dir)
    {
        if (dir.sqrMagnitude < 0.01f) return;
        facing = dir.normalized;
        Vector2 side = new Vector2(-facing.y, facing.x);
        float z = eyeLeft.localPosition.z;
        eyeLeft.localPosition = new Vector3(facing.x * 0.18f + side.x * 0.08f, facing.y * 0.18f + side.y * 0.08f, z);
        eyeRight.localPosition = new Vector3(facing.x * 0.18f - side.x * 0.08f, facing.y * 0.18f - side.y * 0.08f, z);
        // the back of the hair sits behind the head
        Vector3 hp = hairBack.transform.localPosition;
        hairBack.transform.localPosition = new Vector3(-facing.x * 0.04f, -facing.y * 0.04f, hp.z);
    }

    /// <summary>A little hop (used while walking). Height in tiles.</summary>
    public void Hop(float height)
    {
        float baseLift = seated ? -0.12f : 0f;
        visual.localPosition = new Vector3(0f, 0f, -(height + baseLift));
    }

    /// <summary>Sitting on a chair: legs hidden, body sunk a little.</summary>
    public void SetSeated(bool value)
    {
        seated = value;
        legs.SetActive(!value);
        Hop(0f);
    }

    public void SetShirt(Color color)
    {
        Blocks.Recolor(shirtBody, color);
        Blocks.Recolor(armLeft, color);
        Blocks.Recolor(armRight, color);
    }

    public void SetHair(Color color)
    {
        Blocks.Recolor(hairTop, color);
        Blocks.Recolor(hairBack, color);
    }

    /// <summary>Gives the whole person a new outfit (customers are cloned from one template).</summary>
    public void Randomize()
    {
        Color[] shirts =
        {
            new Color(0.85f, 0.45f, 0.4f), new Color(0.95f, 0.78f, 0.4f), new Color(0.5f, 0.7f, 0.55f),
            new Color(0.5f, 0.6f, 0.85f), new Color(0.75f, 0.55f, 0.8f), new Color(0.9f, 0.6f, 0.45f)
        };
        Color[] hairs =
        {
            new Color(0.25f, 0.15f, 0.1f), new Color(0.12f, 0.1f, 0.12f), new Color(0.7f, 0.45f, 0.2f),
            new Color(0.85f, 0.7f, 0.35f), new Color(0.55f, 0.25f, 0.18f), new Color(0.75f, 0.75f, 0.78f)
        };
        SetShirt(shirts[Random.Range(0, shirts.Length)]);
        SetHair(hairs[Random.Range(0, hairs.Length)]);
    }
}
