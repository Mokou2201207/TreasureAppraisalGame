using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// お店で買ったカードのバッグ
/// ・キーで開く・閉じる
/// ・持っているカードを、1枚ずつ扇の形に並べる
/// ・カーソルを合わせると少し持ち上がる
/// ・開いたときは、一番左のカードに手のマークを付けて、その説明を出す（説明の枠はいつも出す）
/// ・カーソルを動かしてカードに重ねると、手のマークがそのカードに移って、説明が変わる
/// ・クリックすると、そのカードが列から抜けて「使う」ボタンの上に出る
/// ・「使う」ボタンで使う（日数+1・交渉など）
/// ・右下の手は、いつも少しゆらゆら動く。上に出したカードも一緒にゆれる
/// BagUI に付けても、ほかの物に付けても動く
/// </summary>
public class ItemBagUI : MonoBehaviour
{
    [Header("バッグの画面全体（BagUI）")]
    [SerializeField] private GameObject bagPanel;

    [Header("カード1枚分のプレハブ（Bag_Card）")]
    [SerializeField] private GameObject cardPrefab;

    [Header("開く・閉じるキー")]
    [SerializeField] private KeyCode openKey = KeyCode.I;

    [Header("UI（空なら BagUI の中から名前で探す）")]
    [SerializeField] private RectTransform cardArea;        // CardArea
    [SerializeField] private GameObject infoPanel;          // Panel_Info
    [SerializeField] private Text nameText;                 // Txt_ItemName
    [SerializeField] private Text explanationText;          // Txt_ItemExplanation
    [SerializeField] private Text usePlaceText;             // Txt_UsePlace
    [SerializeField] private Button useButton;              // Button_Use
    [SerializeField] private Button closeButton;            // Button_Close / Button_back

    [Header("右下の手（空なら BagUI の中の Img_BagHand を探す）")]
    [SerializeField] private RectTransform bagHand;
    [Tooltip("上下にゆれる大きさ")]
    [SerializeField] private float handBobHeight = 3f;
    [Tooltip("ゆれる速さ")]
    [SerializeField] private float handBobSpeed = 1.2f;
    [Tooltip("かたむく角度")]
    [SerializeField] private float handTiltAngle = 0.8f;

    [Header("選んだカードを出す場所（空なら「使う」ボタンの上に自動で作る）")]
    [SerializeField] private RectTransform heldCardPoint;
    [Tooltip("自動で作るとき：「使う」ボタンからどれだけ上に出すか")]
    [SerializeField] private float heldCardHeight = 150f;
    [Tooltip("上に出したカードの大きさ（1 = 並んでいるときと同じ）")]
    [SerializeField] private float heldCardScale = 1.1f;

    [Header("並べ方")]
    [SerializeField] private float cardSpacing = 170f;      // カードとカードの横の間
    [SerializeField] private float fanAngle = 6f;           // 1枚ごとに傾ける角度
    [SerializeField] private float fanDrop = 12f;           // 端のカードを下げる量
    [SerializeField] private float hoverLift = 40f;         // カーソルを合わせたカードを持ち上げる量
    [SerializeField] private float moveSpeed = 12f;         // カードが動く速さ
    [Range(0f, 1f)][SerializeField] private float cannotUseBrightness = 0.55f;

    [Header("カードにカーソルを合わせたとき、カードをつまむ手（Cursor_Grab_256・任意）")]
    [SerializeField] private Sprite grabHand;
    [Tooltip("手の大きさ")]
    [SerializeField] private float grabHandSize = 170f;
    [Tooltip("手を置く場所（カードの左下が 0,0、右上が 1,1）")]
    [SerializeField] private Vector2 grabHandAnchor = new Vector2(0.85f, 0.25f);

    // カードをつまむ手の絵
    private RectTransform handRect;

    [Header("音（任意）")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip openSE;
    [SerializeField] private AudioClip selectSE;
    [SerializeField] private AudioClip useSE;

    // バッグを開いているか
    public static bool IsBagOpenNow { get; private set; }

    // Escで閉じた同じフレームは、設定画面（ESC）を開かないようにする
    public static bool BlockEscape { get; private set; }

    private class CardSlot
    {
        public ItemCardData data;
        public RectTransform rect;
        public Image image;
        public Text countText;
        public Vector2 basePos;
        public float baseAngle;
        public GameObject hand;   // プレハブの中に置いた手（Img_Hand）
    }

    private readonly List<CardSlot> slots = new List<CardSlot>();

    // このスクリプトが BagUI の中に付いているときは、オフにせず透明にして隠す（オフにすると止まるため）
    private CanvasGroup hideGroup;
    private ItemCardData selected;
    private int selectedIndex = -1;   // 上に出しているカードが何枚目か
    private int hoverIndex = -1;      // カーソルを合わせているカードが何枚目か
    private bool uiFound;

    // 手のゆれ
    private Vector2 handBasePos;
    private Quaternion handBaseRot;
    private Vector2 heldBasePos;
    private float bounce;             // カードを選んだときに、手とカードを少しはねさせる

    [Header("カードを使った結果を出しておく時間（秒）")]
    [SerializeField] private float resultShowSeconds = 5f;
    private float resultUntil = -1f;  // この時間までは、使った結果を出したままにする
    private string resultMessage = "";

    private bool initialized;

    private void Start()
    {
        Init();
    }

    // 最初の準備（このオブジェクトが非表示で Start が呼ばれないときは、見張り役から呼ぶ）
    private void Init()
    {
        if (initialized) return;
        initialized = true;

        FindUI();
        if (bagPanel != null && transform.IsChildOf(bagPanel.transform))
        {
            hideGroup = bagPanel.GetComponent<CanvasGroup>();
            if (hideGroup == null) hideGroup = bagPanel.AddComponent<CanvasGroup>();
        }
        SetPanelVisible(false);
        IsBagOpenNow = false;
    }

    private void Update()
    {
        Tick();
    }

    // 毎フレームの処理（非表示のときは、見張り役が代わりに呼ぶ）
    private void Tick()
    {
        Init();

        if (Input.GetKeyDown(openKey) && !TutorialMasage.IsOpenNow)   // チュートリアルの確認を出している間は開かない
        {
            if (IsBagOpenNow) Close();
            else if (CanOpen()) Open();
        }
        else if (IsBagOpenNow && Input.GetKeyDown(KeyCode.Escape))
        {
            Close();
            BlockEscape = true;
        }

        if (!IsBagOpenNow) return;

        float k = 1f - Mathf.Exp(-moveSpeed * Time.unscaledDeltaTime);

        // 並んでいるカードと、上に出したカードを、なめらかに動かす
        for (int i = 0; i < slots.Count; i++)
        {
            CardSlot slot = slots[i];
            if (slot.rect == null) continue;

            Vector2 targetPos;
            Quaternion targetRot;
            Vector3 targetScale;

            if (i == selectedIndex)
            {
                // 上に出したカード：出す場所の真ん中へ
                targetPos = Vector2.zero;
                targetRot = Quaternion.identity;
                targetScale = Vector3.one * heldCardScale;
            }
            else
            {
                targetPos = slot.basePos + (i == hoverIndex ? new Vector2(0f, hoverLift) : Vector2.zero);
                targetRot = Quaternion.Euler(0f, 0f, slot.baseAngle);
                targetScale = Vector3.one;
            }

            slot.rect.anchoredPosition = Vector2.Lerp(slot.rect.anchoredPosition, targetPos, k);
            slot.rect.localRotation = Quaternion.Slerp(slot.rect.localRotation, targetRot, k);
            slot.rect.localScale = Vector3.Lerp(slot.rect.localScale, targetScale, k);
        }

        MoveHand();

        // 使った結果を出す時間が終わったら、いつもの説明に戻す
        if (resultUntil > 0f && Time.unscaledTime >= resultUntil)
        {
            resultUntil = -1f;
            RefreshInfo();
        }
    }

    private void LateUpdate()
    {
        BlockEscape = false;
    }

    // ───────── オブジェクトが非表示でも動くようにする見張り役 ─────────
    // スクリプトが付いているオブジェクトがオフだと Update が止まるので、
    // ゲームが始まったら見張り役を作り、オフのときだけ代わりに毎フレーム動かす
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void CreateRunner()
    {
        GameObject go = new GameObject("ItemBagUI_Runner");
        go.hideFlags = HideFlags.HideInHierarchy;
        DontDestroyOnLoad(go);
        go.AddComponent<Runner>();
    }

    private class Runner : MonoBehaviour
    {
        private ItemBagUI target;
        private float nextSearch;

        private void Update()
        {
            // シーンから探す（オフの物も含める。探しすぎないように1秒に1回まで）
            if (target == null && Time.unscaledTime >= nextSearch)
            {
                nextSearch = Time.unscaledTime + 1f;
                ItemBagUI[] found = FindObjectsOfType<ItemBagUI>(true);
                if (found.Length > 0) target = found[0];
            }

            // オンのときは自分で動くので、オフのときだけ代わりに動かす
            if (target != null && !target.isActiveAndEnabled) target.Tick();
        }

        private void LateUpdate()
        {
            BlockEscape = false;
        }
    }

    // 手と、上に出したカードを、ゆらゆら動かす
    private void MoveHand()
    {
        float t = Time.unscaledTime * handBobSpeed;
        bounce = Mathf.Lerp(bounce, 0f, 1f - Mathf.Exp(-6f * Time.unscaledDeltaTime));

        float y = Mathf.Sin(t * Mathf.PI) * handBobHeight + bounce;
        float x = Mathf.Cos(t * Mathf.PI * 0.5f) * handBobHeight * 0.4f;
        float angle = Mathf.Sin(t * Mathf.PI * 0.8f) * handTiltAngle;

        if (bagHand != null)
        {
            bagHand.anchoredPosition = handBasePos + new Vector2(x, y);
            bagHand.localRotation = handBaseRot * Quaternion.Euler(0f, 0f, angle);
        }

        // 上に出したカードも、手と同じようにゆれる（少しだけずらす）
        if (heldCardPoint != null)
        {
            float cy = Mathf.Sin((t - 0.15f) * Mathf.PI) * handBobHeight + bounce;
            heldCardPoint.anchoredPosition = heldBasePos + new Vector2(x * 0.5f, cy);
            heldCardPoint.localRotation = Quaternion.Euler(0f, 0f, angle * 0.6f);
        }
    }

    // カードに手を重ねる（カードの子にするので、カードと一緒に持ち上がって傾く）
    private void ShowHand(int index)
    {
        if (index < 0 || index >= slots.Count) return;

        // プレハブの中に手があるときは、それを出す
        if (slots[index].hand != null)
        {
            HideHand();
            slots[index].hand.SetActive(true);
            slots[index].hand.transform.SetAsLastSibling();
            return;
        }

        if (grabHand == null || slots[index].rect == null) return;

        if (handRect == null)
        {
            GameObject go = new GameObject("GrabHand", typeof(RectTransform), typeof(Image));
            Image img = go.GetComponent<Image>();
            img.sprite = grabHand;
            img.preserveAspect = true;
            img.raycastTarget = false;   // 手がカーソルをじゃましないようにする
            handRect = go.GetComponent<RectTransform>();
        }

        handRect.SetParent(slots[index].rect, false);
        handRect.anchorMin = handRect.anchorMax = grabHandAnchor;
        handRect.pivot = new Vector2(0.15f, 0.85f);   // 指先あたりをカードに合わせる
        handRect.anchoredPosition = Vector2.zero;
        handRect.sizeDelta = new Vector2(grabHandSize, grabHandSize);
        handRect.localRotation = Quaternion.identity;
        handRect.localScale = Vector3.one;
        handRect.SetAsLastSibling();
        handRect.gameObject.SetActive(true);
    }

    // 手を隠す
    private void HideHand()
    {
        foreach (CardSlot slot in slots)
        {
            if (slot.hand != null) slot.hand.SetActive(false);
        }

        if (handRect == null) return;
        handRect.gameObject.SetActive(false);
        handRect.SetParent(cardArea, false);   // カードを並べ直しても消えないように、カードから外しておく
    }

    // バッグの画面を出す・隠す
    private void SetPanelVisible(bool visible)
    {
        if (bagPanel == null) return;

        if (hideGroup != null)
        {
            // BagUI の中に付いているとき：オンのまま、透明にしてクリックも通さない
            bagPanel.SetActive(true);
            hideGroup.alpha = visible ? 1f : 0f;
            hideGroup.interactable = visible;
            hideGroup.blocksRaycasts = visible;
        }
        else
        {
            bagPanel.SetActive(visible);
        }
    }

    // ほかの画面を開いているときは開かない
    private bool CanOpen()
    {
        if (bagPanel == null) return false;
        if (InspectionManager.Instance != null && InspectionManager.Instance.IsInspecting) return false;
        if (NegotiationManager.Instance != null && NegotiationManager.Instance.IsNegotiating) return false;
        if (AuctionBoardUI.Instance != null && AuctionBoardUI.Instance.IsOpen) return false;
        if (AuctionResultUI.Instance != null && AuctionResultUI.Instance.IsOpen) return false;
        if (ShopkeeperShop.IsShopOpenNow) return false;
        if (TreasureBookUI.IsBookOpenNow) return false;
        // インベントリ（TAB）を開いている間は開かない
        InventoryUI inventory = FindObjectOfType<InventoryUI>();
        if (inventory != null && inventory.IsOpen) return false;
        return true;
    }

    /// <summary>
    /// バッグを開く
    /// </summary>
    public void Open()
    {
        FindUI();
        SetPanelVisible(true);
        IsBagOpenNow = true;
        selected = null;
        selectedIndex = -1;
        hoverIndex = -1;
        resultUntil = -1f;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetPlayerControl(false);

        Rebuild();
        PlaySE(openSE);

        // チュートリアル：カードリストを開いた
        TutorialManager.Complete("open_card");
    }

    /// <summary>
    /// バッグを閉じる
    /// </summary>
    public void Close()
    {
        HideHand();
        SetPanelVisible(false);
        IsBagOpenNow = false;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SetPlayerControl(true);
    }

    // カードを並べ直す
    private void Rebuild()
    {
        if (cardArea == null || cardPrefab == null) return;

        HideHand();

        // 前のカードを消す（上に出していたカードも）
        foreach (CardSlot slot in slots)
        {
            if (slot.rect != null) Destroy(slot.rect.gameObject);
        }
        foreach (Transform child in cardArea)
        {
            if (handRect != null && child == handRect) continue;
            Destroy(child.gameObject);
        }
        slots.Clear();

        // 同じカードを2枚持っていたら、2枚とも並べる
        List<ItemCardData> items = new List<ItemCardData>();
        foreach (ItemCardData item in ShopItemBag.GetItems())
        {
            int count = ShopItemBag.GetCount(item);
            for (int k = 0; k < count; k++) items.Add(item);
        }

        selected = null;
        selectedIndex = -1;
        hoverIndex = -1;

        for (int i = 0; i < items.Count; i++)
        {
            ItemCardData data = items[i];
            GameObject go = Instantiate(cardPrefab, cardArea);
            go.SetActive(true);

            CardSlot slot = new CardSlot();
            slot.data = data;
            slot.rect = go.GetComponent<RectTransform>();
            slot.image = go.GetComponent<Image>();
            slot.countText = go.GetComponentInChildren<Text>(true);

            if (slot.image != null) { slot.image.sprite = data.icon; slot.image.preserveAspect = true; }
            if (slot.countText != null) slot.countText.text = "";

            // プレハブの中に手（Img_Hand）があれば、それを使う。最初は隠しておく
            Transform handChild = Find(go.transform, "Img_Hand");
            if (handChild != null)
            {
                slot.hand = handChild.gameObject;
                slot.hand.SetActive(false);
                Image handImage = slot.hand.GetComponent<Image>();
                if (handImage != null) handImage.raycastTarget = false;   // 手がカーソルをじゃましないようにする
            }

            slot.rect.anchorMin = slot.rect.anchorMax = new Vector2(0.5f, 0.5f);

            // ここで使えないカードは、少し暗くする
            if (slot.image != null)
            {
                float b = data.CanUseInBag ? 1f : cannotUseBrightness;
                slot.image.color = new Color(b, b, b, 1f);
            }

            // カーソルを合わせたら少し持ち上げる・クリックで選ぶ
            int index = i;
            EventTrigger trigger = go.GetComponent<EventTrigger>();
            if (trigger == null) trigger = go.AddComponent<EventTrigger>();

            EventTrigger.Entry enter = new EventTrigger.Entry { eventID = EventTriggerType.PointerEnter };
            enter.callback.AddListener(_ => OnCardEnter(index));
            trigger.triggers.Add(enter);

            EventTrigger.Entry exit = new EventTrigger.Entry { eventID = EventTriggerType.PointerExit };
            exit.callback.AddListener(_ => OnCardExit(index));
            trigger.triggers.Add(exit);

            EventTrigger.Entry click = new EventTrigger.Entry { eventID = EventTriggerType.PointerClick };
            click.callback.AddListener(_ => OnCardClick(index));
            trigger.triggers.Add(click);

            slots.Add(slot);
        }

        Layout(true);

        // 最初は一番左のカードに手のマークを付けておく
        if (slots.Count > 0) OnCardEnter(0);
        RefreshInfo();
    }

    // 並んでいるカードの場所を決める（上に出したカードは列から抜く）
    private void Layout(bool snap)
    {
        List<int> rowCards = new List<int>();
        for (int i = 0; i < slots.Count; i++)
        {
            if (i != selectedIndex) rowCards.Add(i);
        }

        // 真ん中から左右に広げて、端ほど傾けて少し下げる（扇の形）
        float center = (rowCards.Count - 1) * 0.5f;
        for (int n = 0; n < rowCards.Count; n++)
        {
            CardSlot slot = slots[rowCards[n]];
            float offset = n - center;
            slot.basePos = new Vector2(offset * cardSpacing, -Mathf.Abs(offset) * fanDrop);
            slot.baseAngle = -offset * fanAngle;

            if (slot.rect != null)
            {
                slot.rect.SetSiblingIndex(n);   // 左のカードが後ろ、右のカードが前
                if (snap)
                {
                    slot.rect.anchoredPosition = slot.basePos;
                    slot.rect.localRotation = Quaternion.Euler(0f, 0f, slot.baseAngle);
                    slot.rect.localScale = Vector3.one;
                }
            }
        }

        // カーソルを合わせているカードは一番前に
        if (hoverIndex >= 0 && hoverIndex < slots.Count && hoverIndex != selectedIndex && slots[hoverIndex].rect != null)
        {
            slots[hoverIndex].rect.SetAsLastSibling();
        }
    }

    // カーソルを合わせた：手のマークをそのカードに移して、説明を出す
    private void OnCardEnter(int index)
    {
        if (index < 0 || index >= slots.Count) return;
        hoverIndex = index;

        if (index == selectedIndex)
        {
            // 上に出したカードには手のマークを付けない（説明だけ出す）
            HideHand();
        }
        else
        {
            if (slots[index].rect != null) slots[index].rect.SetAsLastSibling();
            ShowHand(index);
        }
        RefreshInfo();
    }

    // カーソルが外れた
    // ・カードを持っていないとき：手のマークと説明はそのまま（次のカードに重ねるまで残す）
    // ・カードを持っているとき：持っているカードの説明に戻す
    private void OnCardExit(int index)
    {
        if (selected == null || hoverIndex != index) return;
        hoverIndex = selectedIndex;
        HideHand();
        RefreshInfo();
    }

    // クリックした
    private void OnCardClick(int index)
    {
        if (index < 0 || index >= slots.Count) return;

        // カードをクリックしたら、使った結果の表示（5秒）は終わりにして、説明とボタンの文字を更新する
        resultUntil = -1f;

        // 上に出しているカードをもう一度クリックしたら、列に戻す
        if (index == selectedIndex)
        {
            ReturnSelected();
            selected = null;
            selectedIndex = -1;
            Layout(false);
            OnCardEnter(index);
            return;
        }

        SelectCard(index, true);

        // チュートリアル：交渉術のカードをクリックして持った
        if (selected != null && selected.effect == ItemEffect.NegotiationBoost) TutorialManager.Complete("click_card");
        hoverIndex = index;
        Layout(false);
        RefreshInfo();
    }

    // カードを選んで、列から抜いて「使う」ボタンの上へ動かす
    private void SelectCard(int index, bool withEffect)
    {
        // 前に出していたカードは列に戻す
        ReturnSelected();

        selectedIndex = index;
        selected = slots[index].data;
        HideHand();

        CardSlot slot = slots[index];
        if (slot.rect != null && heldCardPoint != null)
        {
            slot.rect.SetParent(heldCardPoint, true);   // 今の場所から飛んでいくように、見た目の場所はそのまま
            slot.rect.anchorMin = slot.rect.anchorMax = new Vector2(0.5f, 0.5f);
        }

        if (withEffect)
        {
            bounce = 14f;   // 手とカードを少しはねさせる
            PlaySE(selectSE);
        }
    }

    // 上に出しているカードを列に戻す
    private void ReturnSelected()
    {
        if (selectedIndex < 0 || selectedIndex >= slots.Count) return;
        CardSlot slot = slots[selectedIndex];
        if (slot.rect != null && cardArea != null)
        {
            slot.rect.SetParent(cardArea, true);
            slot.rect.anchorMin = slot.rect.anchorMax = new Vector2(0.5f, 0.5f);
        }
    }

    // 説明の枠と、使うボタンを書き直す
    private void RefreshInfo()
    {
        // 使った結果を出している間は、ほかのカードに触れても変えない
        if (resultUntil > 0f && Time.unscaledTime < resultUntil)
        {
            if (infoPanel != null) infoPanel.SetActive(true);
            if (nameText != null) nameText.text = "使いました";
            if (explanationText != null) explanationText.text = resultMessage;
            if (usePlaceText != null) usePlaceText.text = "";
            if (useButton != null) useButton.interactable = selected != null && selected.CanUseInBag;
            return;
        }

        // 説明は、手のマークが付いている（カーソルを重ねた）カードのもの
        // カードを持っていて、どのカードにも重ねていないときは、持っているカードの説明
        ItemCardData shown = (hoverIndex >= 0 && hoverIndex < slots.Count) ? slots[hoverIndex].data : selected;
        bool has = shown != null;
        if (infoPanel != null) infoPanel.SetActive(true);   // 説明の枠はいつも出しておく
        if (nameText != null) nameText.text = has ? shown.itemName : "カードがありません";
        if (explanationText != null) explanationText.text = has ? shown.explanation : "お店でカードを買うと、ここに並びます。";
        if (usePlaceText != null) usePlaceText.text = has ? shown.UsePlace : "";

        // 使うボタンは、上に出したカードがあるときだけ押せる
        if (useButton != null) useButton.interactable = selected != null && selected.CanUseInBag;
    }

    /// <summary>
    /// 使うボタンから呼ぶ
    /// </summary>
    public void UseSelected()
    {
        if (selected == null || !selected.CanUseInBag) return;
        if (!ShopItemBag.Use(selected)) return;
        ItemCardData usedCard = selected;   // 使ったカード（あとで Rebuild すると selected が消えるため）

        string message = "";

        switch (selected.effect)
        {
            case ItemEffect.DayPlus:
                // 返済までの残り日数を1日延ばす
                if (DayManager.Instance != null) DayManager.Instance.dayCount++;
                message = "返済までの日数が1日延びた！";
                break;
            case ItemEffect.NegotiationBoost:
                // 次の交渉の失敗率を下げる（交渉のお香と同じ効果）
                StallManager.AddNegotiationBoost();
                message = "次の交渉が成功しやすくなった！";
                break;
            case ItemEffect.InterestDown:
                // 次の返済額が10%下がる
                if (MonayManager.Instance != null) MonayManager.Instance.MultiplyRepayment(0.9f);
                message = "次の返済額が10%下がった！";
                break;
            case ItemEffect.Refund:
                // 次の買い物で1割戻る
                if (MonayManager.Instance != null) MonayManager.Instance.AddRefund();
                message = "次の買い物で、15%の確率で1割のお金が戻る！";
                break;
            case ItemEffect.Roulette:
                // 次の返済額が、半分か1.5倍（50%）
                bool win = Random.Range(0, 2) == 0;
                if (MonayManager.Instance != null) MonayManager.Instance.MultiplyRepayment(win ? 0.5f : 1.5f);
                message = win ? "大当たり！ 次の返済額が半分になった！" : "はずれ… 次の返済額が1.5倍になった…";
                break;
        }

        PlaySE(useSE);

        // チュートリアル：交渉術のカードを使った
        if (usedCard != null && usedCard.effect == ItemEffect.NegotiationBoost) TutorialManager.Complete("use_Card");
        Rebuild();

        // 使った結果を、決めた秒数のあいだ出したままにする
        if (!string.IsNullOrEmpty(message))
        {
            resultMessage = message;
            resultUntil = Time.unscaledTime + resultShowSeconds;
            RefreshInfo();
        }
    }

    // 名前で UI を探す（Inspector で入れていないところだけ）
    private void FindUI()
    {
        if (uiFound || bagPanel == null) return;
        uiFound = true;

        Transform root = bagPanel.transform;
        if (cardArea == null) cardArea = Find(root, "CardArea") as RectTransform;
        if (infoPanel == null) { Transform t = Find(root, "Panel_Info"); if (t != null) infoPanel = t.gameObject; }
        if (nameText == null) nameText = FindComp<Text>(root, "Txt_ItemName");
        if (explanationText == null) explanationText = FindComp<Text>(root, "Txt_ItemExplanation");
        if (usePlaceText == null) usePlaceText = FindComp<Text>(root, "Txt_UsePlace");
        if (useButton == null) useButton = FindComp<Button>(root, "Button_Use");
        if (closeButton == null) closeButton = FindComp<Button>(root, "Button_Close");
        if (closeButton == null) closeButton = FindComp<Button>(root, "Button_Back");

        if (useButton != null) useButton.onClick.AddListener(UseSelected);
        if (closeButton != null) closeButton.onClick.AddListener(Close);

        // 右下の手
        if (bagHand == null) bagHand = Find(root, "Img_BagHand") as RectTransform;
        if (bagHand != null)
        {
            handBasePos = bagHand.anchoredPosition;
            handBaseRot = bagHand.localRotation;
            Image img = bagHand.GetComponent<Image>();
            if (img != null) img.raycastTarget = false;   // 手がクリックをじゃましないようにする
        }

        // 選んだカードを出す場所（なければ「使う」ボタンの上に作る）
        if (heldCardPoint == null) heldCardPoint = Find(root, "HeldCardPoint") as RectTransform;
        if (heldCardPoint == null && useButton != null)
        {
            GameObject go = new GameObject("HeldCardPoint", typeof(RectTransform));
            heldCardPoint = go.GetComponent<RectTransform>();
            heldCardPoint.SetParent(root, false);
            RectTransform buttonRect = useButton.GetComponent<RectTransform>();
            heldCardPoint.position = buttonRect.position;
            heldCardPoint.anchoredPosition += new Vector2(0f, heldCardHeight);
            heldCardPoint.sizeDelta = Vector2.zero;
            heldCardPoint.SetAsLastSibling();   // 自動で作ったときだけ、一番前にする（カードが後ろに隠れないように）
        }
        if (heldCardPoint != null) heldBasePos = heldCardPoint.anchoredPosition;
    }

    // 名前で探す（大文字・小文字はちがってもよい）
    private static Transform Find(Transform root, string objectName)
    {
        foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
        {
            if (string.Equals(t.name, objectName, System.StringComparison.OrdinalIgnoreCase)) return t;
        }
        return null;
    }

    private static T FindComp<T>(Transform root, string objectName) where T : Component
    {
        Transform t = Find(root, objectName);
        return t != null ? t.GetComponent<T>() : null;
    }

    private void SetPlayerControl(bool isActive)
    {
        MouseLook mouseLook = FindObjectOfType<MouseLook>();
        PlayerMove playerMove = FindObjectOfType<PlayerMove>();
        PlayerLook playerLook = FindObjectOfType<PlayerLook>();
        if (mouseLook != null) mouseLook.enabled = isActive;
        if (playerMove != null) playerMove.enabled = isActive;
        if (playerLook != null) playerLook.enabled = isActive;
    }

    private void PlaySE(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }
}
