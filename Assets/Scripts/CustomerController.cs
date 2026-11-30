using TMPro;
using UnityEngine;

/// <summary>
/// One customer: walks to their table, orders, waits (patience bar), eats, pays and leaves.
/// </summary>
public class CustomerController : MonoBehaviour
{
    public enum State { Entering, Ordering, Waiting, Eating, Leaving }

    [Header("Settings")]
    public float moveSpeed = 3f;
    public float eatTime = 6f;
    public float orderWait = 45f;   // seconds they wait for you to take their order

    [Header("Visuals (assigned by CafeBootstrap)")]
    public SpriteRenderer bodyRenderer;
    public GameObject orderBubble;
    public SpriteRenderer orderIcon;
    public TextMeshPro orderText;
    public WorldBar patienceBar;
    public WorldBar orderBar;       // the "waiting to order" bar (a different colour)

    public State CurrentState { get; private set; }
    public DishType Order { get; private set; }
    public int Number { get; private set; }
    public float Patience { get; private set; }
    public float PatienceRatio => maxPatience <= 0f ? 0f : Mathf.Clamp01(Patience / maxPatience);

    float maxPatience;
    float eatTimer;
    float orderTimer;
    float bobTime;
    bool passedDoor;
    int routeIndex; // how far along table.route the customer is
    TableStation table;
    Vector3 doorPoint;
    Vector3 exitPoint;

    public void Init(TableStation seat, Vector3 door, Vector3 exit, int number, float patience)
    {
        table = seat;
        doorPoint = door;
        exitPoint = exit;
        Number = number;
        maxPatience = patience;
        CurrentState = State.Entering;
        passedDoor = false;
        routeIndex = 0;

        Sprite art = SpriteLibrary.Get("customer_" + Random.Range(1, 5));
        if (bodyRenderer != null)
        {
            if (art != null)
            {
                bodyRenderer.sprite = art;
                bodyRenderer.color = Color.white;
                bodyRenderer.transform.localScale = Vector3.one;
            }
            else
            {
                bodyRenderer.color = Color.HSVToRGB(Random.value, 0.45f, 0.95f);
            }
        }
        orderBubble.SetActive(false);
        patienceBar.Show(false);
        orderBar.Show(false);
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm != null && !gm.IsPlaying) return;

        switch (CurrentState)
        {
            case State.Entering:
                if (!passedDoor) { if (MoveTo(doorPoint)) passedDoor = true; }
                else if (routeIndex < table.route.Length) { if (MoveTo(table.route[routeIndex])) routeIndex++; }
                else if (MoveTo(table.seatPosition)) Sit();
                break;

            case State.Ordering:
                orderTimer -= Time.deltaTime;
                float orderRatio = Mathf.Clamp01(orderTimer / orderWait);
                orderBar.SetValue(orderRatio, Color.Lerp(new Color(0.85f, 0.4f, 0.3f), new Color(0.45f, 0.65f, 0.95f), orderRatio));
                if (orderTimer <= 0f) TimeOut();
                break;

            case State.Waiting:
                Patience -= Time.deltaTime;
                patienceBar.SetValue(PatienceRatio, Color.Lerp(new Color(0.72f, 0.31f, 0.27f), new Color(0.55f, 0.76f, 0.45f), PatienceRatio));
                if (Patience <= 0f) TimeOut();
                break;

            case State.Eating:
                eatTimer -= Time.deltaTime;
                if (eatTimer <= 0f)
                {
                    table.FinishedEating();
                    StartLeaving();
                }
                break;

            case State.Leaving:
                if (routeIndex > 0) { if (MoveTo(table.route[routeIndex - 1])) routeIndex--; }
                else if (!passedDoor) { if (MoveTo(doorPoint)) passedDoor = true; }
                else if (MoveTo(exitPoint)) Destroy(gameObject);
                break;
        }
    }

    bool MoveTo(Vector3 target)
    {
        transform.position = Vector3.MoveTowards(transform.position, target, moveSpeed * Time.deltaTime);
        if (bodyRenderer != null)
        {
            // a little hop with every step
            bobTime += Time.deltaTime * 11f;
            bodyRenderer.transform.localPosition = new Vector3(0f, Mathf.Abs(Mathf.Sin(bobTime)) * 0.07f, 0f);
        }
        return (transform.position - target).sqrMagnitude < 0.0001f;
    }

    void Sit()
    {
        CurrentState = State.Ordering;
        table.CustomerSeated();
        if (bodyRenderer != null) bodyRenderer.transform.localPosition = Vector3.zero;

        int day = GameManager.Instance != null ? GameManager.Instance.Day : 1;
        Order = MenuData.RandomDish(day);
        Patience = maxPatience;
        orderTimer = orderWait;

        // They are ready to order: a "..." bubble and the blue order bar. What they want stays hidden.
        orderText.text = "...";
        orderText.color = new Color(0.35f, 0.22f, 0.17f);
        orderText.rectTransform.localPosition = Vector3.zero;
        if (orderIcon != null) orderIcon.enabled = false;
        orderBubble.SetActive(true);
        orderBar.Show(true);
        orderBar.SetValue(1f, new Color(0.45f, 0.65f, 0.95f));
    }

    /// <summary>Called by the table when the player presses E: the bubble now shows what they want.</summary>
    public void TakeOrder()
    {
        if (CurrentState != State.Ordering) return;
        CurrentState = State.Waiting;
        table.OrderTaken();

        orderText.text = MenuData.DishName(Order);
        orderText.rectTransform.localPosition = new Vector3(0.3f, 0f, 0f);
        if (orderIcon != null)
        {
            orderIcon.enabled = true;
            SpriteLibrary.Apply(orderIcon, MenuData.DishSpriteName(Order), MenuData.DishColor(Order));
        }
        orderBubble.SetActive(false); // off and on again so the bubble pops
        orderBubble.SetActive(true);
        orderBar.Show(false);
        patienceBar.Show(true);
        patienceBar.SetValue(1f, new Color(0.55f, 0.76f, 0.45f));

        FloatingText.Spawn(table.transform.position + Vector3.up * 0.9f, MenuData.DishName(Order), CafeTheme.Cream);
    }

    /// <summary>Called by the table after the correct dish was served. Pays immediately, tip depends on speed.</summary>
    public void ReceiveDish()
    {
        int price = MenuData.DishPrice(Order);
        int tip = Mathf.RoundToInt(price * 0.5f * PatienceRatio);
        if (GameManager.Instance != null) GameManager.Instance.RecordServed(price + tip);

        if (UIManager.Instance != null)
        {
            string tipText = tip > 0 ? $" (+${tip} tip)" : "";
            UIManager.Instance.ShowMessage($"Customer #{Number} paid ${price}{tipText}!", UIManager.GoodColor);
        }

        FloatingText.Spawn(table.transform.position + Vector3.up * 0.9f, $"+${price + tip}", UIManager.GoodColor);

        CurrentState = State.Eating;
        eatTimer = eatTime;
        orderBubble.SetActive(false);
        patienceBar.Show(false);
        orderBar.Show(false);
    }

    void TimeOut()
    {
        if (GameManager.Instance != null) GameManager.Instance.RecordMissed();
        if (UIManager.Instance != null)
            UIManager.Instance.ShowMessage($"Customer #{Number} left without being served!", UIManager.BadColor);
        if (bodyRenderer != null) bodyRenderer.color = new Color(1f, 0.55f, 0.55f);
        FloatingText.Spawn(transform.position + Vector3.up * 1.2f, "Left!", UIManager.BadColor);
        table.CustomerLeftUnserved();
        StartLeaving();
    }

    void StartLeaving()
    {
        CurrentState = State.Leaving;
        passedDoor = false;
        routeIndex = table.route.Length;
        orderBubble.SetActive(false);
        patienceBar.Show(false);
        orderBar.Show(false);
    }
}
