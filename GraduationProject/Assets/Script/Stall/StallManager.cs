using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// ランダムな日に屋台のおじさんが来て、交渉やお金に役立つ消費アイテムを売る
/// </summary>
public class StallManager : MonoBehaviour
{
    public static StallManager Instance { get; private set; }

    // 今日、屋台が来ているか
    public static bool TodayHasStall { get; private set; }

    // 次の交渉1回に効く「失敗率を下げる」効果の残り回数
    public static int NegotiationBoostCount { get; private set; }

    // 次のオークション1回に効く「売上を上げる」効果の残り回数
    public static int AuctionBoostCount { get; private set; }

    // 効果の強さ
    public const float NegotiationBoostPercent = 15f;   // 失敗率を何%下げるか
    public const float AuctionBoostRate = 0.2f;          // 売上を何割増やすか

    [Header("屋台が来る確率（0〜1）")]
    [SerializeField] private float stallChance = 0.4f;

    private class ShopItem
    {
        public string name;
        public int price;
        public string description;
        public bool isNegotiation;
    }

    private readonly List<ShopItem> items = new List<ShopItem>
    {
        new ShopItem { name = "交渉のお香", price = 2000, description = "次の交渉の失敗率が" + NegotiationBoostPercent + "%下がる（1回）", isNegotiation = true },
        new ShopItem { name = "売り上げの招き猫", price = 3000, description = "次のオークションの売上が" + (AuctionBoostRate * 100f) + "%上がる（1回）", isNegotiation = false },
    };

    private GameObject canvasObj;
    private GameObject shopPanel;
    private Text noticeText;
    private Text messageText;
    private Text moneyText;
    private Text[] itemTexts;
    private bool shopOpen = false;

    /// <summary>
    /// 新しい日になったときに呼ぶ（寝た後など）。屋台が来るかをランダムに決める
    /// </summary>
    public static void RollForNewDay()
    {
        StallManager manager = Ensure();

        bool repaymentDay = DayManager.Instance != null && DayManager.Instance.IsRepaymentDay;
        TodayHasStall = !repaymentDay && Random.value < manager.stallChance;

        if (manager.shopOpen) manager.CloseShop();
        manager.SetMessage("");
    }

    /// <summary>
    /// 屋台のマネージャーがなければ作る
    /// </summary>
    public static StallManager Ensure()
    {
        if (Instance != null) return Instance;
        GameObject go = new GameObject("StallManager");
        return go.AddComponent<StallManager>();
    }

    /// <summary>
    /// オークションの売上に、招き猫の効果をかける（使ったら1回減る）
    /// </summary>
    public static int ApplyAuctionBoost(int amount)
    {
        if (AuctionBoostCount <= 0) return amount;
        AuctionBoostCount--;
        return Mathf.RoundToInt(amount * (1f + AuctionBoostRate));
    }

    /// <summary>
    /// 交渉が終わったら、お香の効果を1回使ったことにする
    /// </summary>
    public static void AddNegotiationBoost()
    {
        NegotiationBoostCount++;
    }

    public static void ConsumeNegotiationBoost()
    {
        if (NegotiationBoostCount > 0) NegotiationBoostCount--;
    }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        BuildUI();
    }

    private void Update()
    {
        bool inMainScene = SceneManager.GetActiveScene().name == "MainScene";
        canvasObj.SetActive(inMainScene);
        if (!inMainScene)
        {
            if (shopOpen) CloseShop();
            return;
        }

        noticeText.gameObject.SetActive(TodayHasStall && !shopOpen);

        // Gキーで屋台を開く・閉じる
        if (Input.GetKeyDown(KeyCode.G))
        {
            if (shopOpen) CloseShop();
            else OpenShop();
        }
    }

    private void OpenShop()
    {
        if (!TodayHasStall) return;

        // 鑑定中・交渉中・図鑑を開いている間は、屋台に行けない
        if (InspectionManager.Instance != null && InspectionManager.Instance.IsInspecting) return;
        if (NegotiationManager.Instance != null && NegotiationManager.Instance.IsNegotiating) return;
        if (TreasureBookUI.IsBookOpenNow) return;

        shopOpen = true;
        shopPanel.SetActive(true);
        SetMessage("");
        RefreshUI();

        SetPlayerControl(false);
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void CloseShop()
    {
        shopOpen = false;
        if (shopPanel != null) shopPanel.SetActive(false);

        SetPlayerControl(true);
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    private void Buy(int index)
    {
        if (MonayManager.Instance == null) return;

        ShopItem item = items[index];
        if (MonayManager.Instance.CurrentMonay < item.price)
        {
            SetMessage("お金が足りないようだ……");
            return;
        }

        MonayManager.Instance.SpendMonay(item.price);
        if (item.isNegotiation) NegotiationBoostCount++;
        else AuctionBoostCount++;

        SetMessage(item.name + "を買った！");
        RefreshUI();
    }

    private void RefreshUI()
    {
        for (int i = 0; i < items.Count; i++)
        {
            itemTexts[i].text = items[i].name + "　" + items[i].price.ToString("N0") + "$\n" + items[i].description;
        }

        int money = MonayManager.Instance != null ? MonayManager.Instance.CurrentMonay : 0;
        moneyText.text = "所持金：" + money.ToString("N0") + "$";
    }

    private void SetMessage(string message)
    {
        if (messageText != null) messageText.text = message;
    }

    /// <summary>
    /// 屋台を開いている間は、プレイヤーの移動と視点を止める
    /// </summary>
    private void SetPlayerControl(bool isActive)
    {
        MouseLook mouseLook = FindObjectOfType<MouseLook>();
        PlayerMove playerMove = FindObjectOfType<PlayerMove>();
        PlayerLook playerLook = FindObjectOfType<PlayerLook>();

        if (mouseLook != null) mouseLook.enabled = isActive;
        if (playerMove != null) playerMove.enabled = isActive;
        if (playerLook != null) playerLook.enabled = isActive;
    }

    /// <summary>
    /// 画面（UI）をコードで作る
    /// </summary>
    private void BuildUI()
    {
        canvasObj = new GameObject("StallCanvas");
        canvasObj.transform.SetParent(transform, false);
        Canvas canvas = canvasObj.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 900;
        CanvasScaler scaler = canvasObj.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        canvasObj.AddComponent<GraphicRaycaster>();

        // 左上の「屋台が来ています」の表示
        noticeText = MakeText(canvasObj.transform, "Notice", "屋台が来ています（Gキーで見る）", 30,
            new Vector2(0f, 1f), new Vector2(30f, -30f), new Vector2(800f, 50f), TextAnchor.MiddleLeft);
        noticeText.gameObject.SetActive(false);

        // 屋台の画面
        shopPanel = new GameObject("ShopPanel", typeof(RectTransform));
        shopPanel.transform.SetParent(canvasObj.transform, false);
        RectTransform panelRect = shopPanel.GetComponent<RectTransform>();
        panelRect.anchorMin = new Vector2(0.5f, 0.5f);
        panelRect.anchorMax = new Vector2(0.5f, 0.5f);
        panelRect.pivot = new Vector2(0.5f, 0.5f);
        panelRect.anchoredPosition = Vector2.zero;
        panelRect.sizeDelta = new Vector2(900f, 600f);
        Image panelImage = shopPanel.AddComponent<Image>();
        panelImage.color = new Color(0.12f, 0.08f, 0.06f, 0.95f);

        MakeText(shopPanel.transform, "Title", "屋台のおじさん", 48,
            new Vector2(0.5f, 1f), new Vector2(0f, -50f), new Vector2(800f, 70f), TextAnchor.MiddleCenter);
        MakeText(shopPanel.transform, "Talk", "「おう、いいもん売ってるぜ。見てけ」", 28,
            new Vector2(0.5f, 1f), new Vector2(0f, -120f), new Vector2(800f, 50f), TextAnchor.MiddleCenter);

        itemTexts = new Text[items.Count];
        for (int i = 0; i < items.Count; i++)
        {
            float y = -210f - i * 130f;
            itemTexts[i] = MakeText(shopPanel.transform, "Item" + i, "", 26,
                new Vector2(0.5f, 1f), new Vector2(-120f, y), new Vector2(560f, 110f), TextAnchor.MiddleLeft);

            int index = i;
            MakeButton(shopPanel.transform, "BuyButton" + i, "買う",
                new Vector2(0.5f, 1f), new Vector2(300f, y - 20f), new Vector2(180f, 70f), () => Buy(index));
        }

        messageText = MakeText(shopPanel.transform, "Message", "", 26,
            new Vector2(0.5f, 0f), new Vector2(0f, 160f), new Vector2(800f, 40f), TextAnchor.MiddleCenter);
        moneyText = MakeText(shopPanel.transform, "Money", "", 26,
            new Vector2(0.5f, 0f), new Vector2(0f, 110f), new Vector2(800f, 40f), TextAnchor.MiddleCenter);
        MakeButton(shopPanel.transform, "CloseButton", "閉じる",
            new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(200f, 60f), CloseShop);

        shopPanel.SetActive(false);
    }

    private static Text MakeText(Transform parent, string name, string value, int fontSize,
        Vector2 anchor, Vector2 position, Vector2 size, TextAnchor align)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Text text = go.AddComponent<Text>();
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = fontSize;
        text.color = new Color(0.95f, 0.9f, 0.75f);
        text.alignment = align;
        text.horizontalOverflow = HorizontalWrapMode.Wrap;
        text.verticalOverflow = VerticalWrapMode.Overflow;
        text.text = value;
        return text;
    }

    private static void MakeButton(Transform parent, string name, string label,
        Vector2 anchor, Vector2 position, Vector2 size, UnityAction onClick)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        RectTransform rect = go.GetComponent<RectTransform>();
        rect.anchorMin = anchor;
        rect.anchorMax = anchor;
        rect.pivot = anchor;
        rect.anchoredPosition = position;
        rect.sizeDelta = size;

        Image image = go.AddComponent<Image>();
        image.color = new Color(0.35f, 0.22f, 0.12f, 1f);

        Button button = go.AddComponent<Button>();
        button.targetGraphic = image;
        button.onClick.AddListener(onClick);

        MakeText(go.transform, "Label", label, 30, new Vector2(0.5f, 0.5f), Vector2.zero, size, TextAnchor.MiddleCenter);
    }
}
