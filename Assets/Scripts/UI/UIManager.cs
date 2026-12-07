using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Updates the HUD every frame and switches between menu / prep / HUD / shop / pause / summary.
/// Text, image and panel references are assigned by CafeBootstrap.
/// </summary>
public class UIManager : MonoBehaviour
{
    public static UIManager Instance { get; private set; }

    public static readonly Color GoodColor = new Color(0.55f, 1f, 0.55f);
    public static readonly Color BadColor = new Color(1f, 0.5f, 0.5f);
    public static readonly Color InfoColor = Color.white;

    static readonly Color GoodPanel = new Color32(226, 242, 208, 255);
    static readonly Color BadPanel = new Color32(251, 218, 206, 255);
    static readonly Color NeutralPanel = new Color32(255, 243, 222, 255);
    static readonly Color BarGold = new Color32(240, 190, 100, 255);
    static readonly Color BarRed = new Color32(200, 90, 75, 255);

    [Header("HUD")]
    public GameObject hudRoot;
    public TMP_Text dayText;
    public TMP_Text moneyText;
    public TMP_Text servedText;
    public TMP_Text missedText;
    public TMP_Text timeText;
    public Image timeBarFill;
    public TMP_Text carryingText;
    public Image holdingIcon;
    public TMP_Text recipesText;
    public TMP_Text promptText;          // optional: the speech bubble above stations replaces this
    public TMP_Text messageText;
    public Image messagePanelImage;
    public TMP_Text prepBannerText;
    public GameObject prepBannerRoot;
    public TMP_Text pauseInfoText;
    public RectTransform recipeCardRect;
    public TMP_Text recipeHeaderText;
    public TMP_Text menuTipText;

    [Header("Panels")]
    public GameObject menuPanel;
    public RectTransform menuTitle;
    public GameObject howToPlayPanel;
    public GameObject pausePanel;
    public GameObject shopPanel;
    public TMP_Text shopText;
    public TMP_Text[] shopButtonTexts;
    public GameObject summaryPanel;
    public TMP_Text summaryTitle;
    public TMP_Text summaryText;

    float messageTimer;
    float bannerAge;
    float bannerAlpha = 1f;
    float messageAlpha = 1f;
    bool recipesOpen = true;
    int shownTip = -1;

    static readonly string[] Tips =
    {
        "Tip: press Esc any time - the pause menu shows the controls, recipes and what to do next.",
        "Tip: you use whatever you are facing. Look for the little speech bubble.",
        "Tip: a blue bar over a customer means they are ready to order - press E at their table.",
        "Tip: quicker service earns bigger tips.",
        "Tip: wash dirty plates at the sink to get clean ones back.",
        "Tip: hold F to chop cheese and to wash plates.",
        "Tip: press Q to fold the recipe card away (or click it).",
        "Tip: buy extra tables and plates at the Shop desk during prep time.",
    };

    // How the on-screen hints get out of the way
    const float BannerFullSeconds = 7f;   // fully visible for this long, then it fades away completely
    const float FadedAlpha = 0.12f;

    void Awake()
    {
        Instance = this;
    }

    void Update()
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        // Esc / P: close How to Play or the shop first, otherwise pause / resume.
        if (InputHelper.PausePressed)
        {
            if (howToPlayPanel != null && howToPlayPanel.activeSelf) HideHowToPlay();
            else if (gm.IsShopOpen) gm.CloseShop();
            else gm.TogglePause();
        }

        // Keyboard shortcut for the menu and summary buttons.
        if (InputHelper.SubmitPressed)
        {
            if (howToPlayPanel != null && howToPlayPanel.activeSelf) { HideHowToPlay(); return; }
            if (gm.State == GameState.Menu) { gm.StartNewGame(); return; }
            if (gm.State == GameState.DayOver) { gm.NextDay(); return; }
        }

        // Shop: number keys buy upgrades.
        if (gm.IsShopOpen && !gm.IsPaused)
        {
            int n = InputHelper.NumberPressed();
            if (n >= 1 && n <= 3) gm.BuyUpgrade(n - 1);
        }

        // The menu title gently pulses.
        if (menuTitle != null && menuPanel != null && menuPanel.activeSelf)
        {
            float s = 1f + 0.03f * Mathf.Sin(Time.unscaledTime * 2.2f);
            menuTitle.localScale = new Vector3(s, s, 1f);
        }

        if (gm.State == GameState.Playing || gm.State == GameState.Prep) RefreshHUD(gm);

        UpdateHintFades(gm);

        // Q folds the recipe card away / opens it again.
        if (hudRoot != null && hudRoot.activeSelf && !gm.IsPaused && !gm.IsShopOpen && InputHelper.RecipesTogglePressed)
            ToggleRecipes();

        // Rotating tips at the bottom of the main menu.
        if (menuTipText != null && menuPanel != null && menuPanel.activeSelf)
        {
            int tip = (int)(Time.unscaledTime / 5f) % Tips.Length;
            if (tip != shownTip)
            {
                shownTip = tip;
                menuTipText.text = Tips[tip];
            }
        }

        if (messageTimer > 0f && messageText != null)
        {
            messageTimer -= Time.deltaTime;
            Color c = messageText.color;
            c.a = Mathf.Clamp01(messageTimer / 0.5f);
            messageText.color = c;
            if (messageTimer <= 0f)
            {
                messageText.text = "";
                if (messagePanelImage != null) messagePanelImage.gameObject.SetActive(false);
            }
        }
    }

    /// <summary>
    /// The prep banner and the message toast fade out of the way: the banner fades after a few seconds,
    /// and both fade whenever the player (or their speech bubble) is standing underneath them.
    /// </summary>
    void UpdateHintFades(GameManager gm)
    {
        if (prepBannerRoot != null && prepBannerRoot.activeSelf)
        {
            bannerAge += Time.unscaledDeltaTime;
            float goal = bannerAge > BannerFullSeconds ? 0f : PlayerUnder(gm, prepBannerRoot) ? FadedAlpha : 1f;
            bannerAlpha = ApplyFade(prepBannerRoot, bannerAlpha, goal);
        }
        if (messagePanelImage != null && messagePanelImage.gameObject.activeSelf)
        {
            messageAlpha = ApplyFade(messagePanelImage.gameObject, messageAlpha, PlayerUnder(gm, messagePanelImage.gameObject) ? FadedAlpha : 1f);
        }
    }

    static float ApplyFade(GameObject target, float current, float goal)
    {
        CanvasGroup group = target.GetComponent<CanvasGroup>();
        if (group == null)
        {
            group = target.AddComponent<CanvasGroup>();
            group.blocksRaycasts = false;
            group.interactable = false;
        }
        // Fade out slowly, come back a little faster.
        float speed = goal < current ? 1.5f : 3f;
        current = Mathf.MoveTowards(current, goal, speed * Time.unscaledDeltaTime);
        group.alpha = current;
        return current;
    }

    /// <summary>True when the player's body or head (where the speech bubble sits) is behind this UI element.</summary>
    static bool PlayerUnder(GameManager gm, GameObject element)
    {
        Camera cam = Camera.main;
        if (gm.player == null || cam == null) return false;
        RectTransform rect = element.transform as RectTransform;
        if (rect == null) return false;

        Vector3 p = gm.player.transform.position;
        float[] heights = { 0.1f, 0.7f, 1.5f }; // feet, body, head (height above the floor)
        for (int i = 0; i < heights.Length; i++)
        {
            // the world camera draws into a small texture, so convert through viewport space to real screen pixels
            Vector3 view = cam.WorldToViewportPoint(p + Vector3.back * heights[i]);
            Vector3 screen = new Vector3(view.x * Screen.width, view.y * Screen.height, 0f);
            if (RectTransformUtility.RectangleContainsScreenPoint(rect, screen, null)) return true;
        }
        return false;
    }

    public void ToggleRecipes()
    {
        recipesOpen = !recipesOpen;
        if (recipesText != null) recipesText.gameObject.SetActive(recipesOpen);
        if (recipeCardRect != null) recipeCardRect.sizeDelta = new Vector2(recipeCardRect.sizeDelta.x, recipesOpen ? 576f : 60f);
        if (recipeHeaderText != null) recipeHeaderText.text = (recipesOpen ? "v  " : ">  ") + "<b>RECIPES</b>  <size=70%>[Q]</size>";
    }

    void RefreshHUD(GameManager gm)
    {
        SetText(dayText, gm.IsPrep ? $"Day {gm.Day}  Prep" : $"Day {gm.Day}");
        SetText(moneyText, $"<color=#B8741A>${gm.Money}</color>  <size=55%><color=#9C8670>+${gm.TodayEarnings} today</color></size>");
        SetText(servedText, $"<color=#4E804A>Served {gm.TodayServed}</color>");
        SetText(missedText, $"<color=#B8503F>Missed {gm.TodayMissed}</color>");

        float ratio = 1f;
        if (gm.IsPrep)
        {
            SetText(timeText, "Prep Time");
        }
        else if (gm.IsClosing)
        {
            SetText(timeText, "Closing time");
            ratio = 0f;
        }
        else
        {
            int seconds = Mathf.CeilToInt(gm.TimeRemaining);
            SetText(timeText, $"{seconds / 60}:{seconds % 60:00}");
            ratio = Mathf.Clamp01(gm.TimeRemaining / Mathf.Max(1f, gm.dayLengthSeconds));
        }
        if (timeBarFill != null)
        {
            timeBarFill.rectTransform.anchorMax = new Vector2(ratio, 1f);
            timeBarFill.color = (!gm.IsPrep && ratio < 0.2f) ? BarRed : BarGold;
        }

    }

    static void SetText(TMP_Text label, string value)
    {
        if (label != null) label.text = value;
    }

    public void SetPrompt(string text)
    {
        SetText(promptText, text);
    }

    public void ShowMessage(string text, Color color)
    {
        if (messageText == null) return;
        messageText.text = text;
        messageText.color = color.g > color.r + 0.2f ? CafeTheme.SageDark
                          : color.r > color.g + 0.2f ? CafeTheme.Berry
                          : CafeTheme.Cocoa;
        messageTimer = 3f;
        messageAlpha = 1f;

        if (messagePanelImage != null)
        {
            messagePanelImage.gameObject.SetActive(true);
            messagePanelImage.color = color.g > color.r + 0.2f ? GoodPanel
                                    : color.r > color.g + 0.2f ? BadPanel
                                    : NeutralPanel;
        }
    }

    void ClearMessage()
    {
        SetText(messageText, "");
        messageTimer = 0f;
        if (messagePanelImage != null) messagePanelImage.gameObject.SetActive(false);
    }

    public void ShowMenu()
    {
        SetPanels(menu: true, hud: false, summary: false);
    }

    public void ShowHUD(int day)
    {
        SetPanels(menu: false, hud: true, summary: false);
        SetPrompt("");
        ClearMessage();
        SetText(recipesText, MenuData.RecipeText(day, false));
    }

    /// <summary>The prep phase before a day: the normal HUD plus a banner explaining what to do.</summary>
    public void ShowPrep(int day)
    {
        ShowHUD(day);
        if (prepBannerRoot != null)
        {
            prepBannerRoot.SetActive(true);
            bannerAge = 0f;
            bannerAlpha = 1f;
            CanvasGroup g = prepBannerRoot.GetComponent<CanvasGroup>();
            if (g != null) g.alpha = 1f;
        }
        SetText(prepBannerText,
            $"<color=#C8694A><b>PREP TIME  -  Day {day}</b></color>\n" +
            "Visit the <b>SHOP</b> desk to buy upgrades, then ring the <b>BELL</b> desk to open the café.\n" +
            "<size=80%>Press <b>F</b> at a kitchen station to pick it up, <b>R</b> to turn it, <b>F</b> to set it down.</size>" +
            (day == 1 ? "\n<size=80%><color=#9C8670>Tip: press <b>Esc</b> any time - the pause menu shows the controls, recipes and what to do.</color></size>" : ""));
    }

    public void ShowSummary(int day, int earnedToday, int bank, int served, int missed)
    {
        SetPanels(menu: false, hud: false, summary: true);
        SetText(summaryTitle, $"Day {day} Complete!");
        SetText(summaryText,
            $"Earned today: <color=#B8741A>${earnedToday}</color>\n" +
            $"Customers served: <color=#4E804A>{served}</color>\n" +
            $"Customers missed: <color=#B8503F>{missed}</color>\n\n" +
            $"Total money: <color=#B8741A>${bank}</color>");
    }

    // ---- Shop

    public void ShowShop()
    {
        if (shopPanel != null) shopPanel.SetActive(true);
        RefreshShop("", true);
    }

    public void HideShop()
    {
        if (shopPanel != null) shopPanel.SetActive(false);
    }

    public void RefreshShop(string message, bool good)
    {
        GameManager gm = GameManager.Instance;
        if (gm == null) return;

        if (shopText != null)
        {
            shopText.text = $"Money: <color=#B8741A>${gm.Money}</color>" +
                            (string.IsNullOrEmpty(message) ? "" : "\n<size=80%>" + message + "</size>");
            shopText.color = good ? CafeTheme.Cocoa : CafeTheme.Berry;
        }
        if (shopButtonTexts != null && gm.upgrades != null)
        {
            for (int i = 0; i < shopButtonTexts.Length; i++)
                if (shopButtonTexts[i] != null) shopButtonTexts[i].text = gm.upgrades.GetOfferLabel(i);
        }
    }

    public void CloseShopButton()
    {
        if (GameManager.Instance != null) GameManager.Instance.CloseShop();
    }

    public void BuyButton(int index)
    {
        if (GameManager.Instance != null) GameManager.Instance.BuyUpgrade(index);
    }

    // ---- Pause / How to play / Quit

    public void ShowPause()
    {
        if (pausePanel != null) pausePanel.SetActive(true);
        RefreshPauseInfo();
    }

    /// <summary>The "what do I do?" reminder shown beside the pause buttons.</summary>
    void RefreshPauseInfo()
    {
        GameManager gm = GameManager.Instance;
        if (pauseInfoText == null || gm == null) return;

        string goal = gm.IsPrep
            ? "It's <b>prep time</b>. Visit the <b>SHOP</b> desk to buy upgrades, then ring the <b>BELL</b> desk by the entrance to open the café. Press <b>F</b> at a kitchen station to pick it up, <b>R</b> to turn it, <b>F</b> to set it down."
            : "Customers sit down and wait to order: press <b>E</b> at their table to take it, then make it and serve it before they get tired of waiting. Dirty plates go in the sink.";

        pauseInfoText.text =
            "<color=#C8694A><b>WHAT TO DO</b></color>\n" + goal + "\n\n" +
            "<color=#C8694A><b>CONTROLS</b></color>\n" +
            "<b>WASD</b> walk    <b>E</b> grab / place / serve\n" +
            "<b>Hold F</b> chop / wash    <b>Q</b> recipes    <b>Esc</b> pause\n" +
            "<b>F</b> pick up / set down a station in prep    <b>R</b> turn it\n\n" +
            MenuData.RecipeText(gm.Day);
    }

    public void HidePause()
    {
        if (pausePanel != null) pausePanel.SetActive(false);
    }

    public void ShowHowToPlay()
    {
        if (howToPlayPanel != null) howToPlayPanel.SetActive(true);
    }

    public void HideHowToPlay()
    {
        if (howToPlayPanel != null) howToPlayPanel.SetActive(false);
    }

    public void QuitGame()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    void SetPanels(bool menu, bool hud, bool summary)
    {
        HideHowToPlay();
        HidePause();
        HideShop();
        if (prepBannerRoot != null) prepBannerRoot.SetActive(false);
        if (menuPanel != null) menuPanel.SetActive(menu);
        if (hudRoot != null) hudRoot.SetActive(hud);
        if (summaryPanel != null) summaryPanel.SetActive(summary);
    }
}
