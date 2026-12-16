using System.Collections;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// 店員さんを左クリックしたら、Shop UI を開く
/// UI の表示・非表示は、Inspector の「Open Shop」「Close Shop」に接続して使う
/// 閉じるは CloseShop()（ボタンや Escape）
/// Shop Group に CanvasGroup を入れると、ふわっと出る・消える動きになる
/// </summary>
public class ShopkeeperShop : MonoBehaviour
{
    [Header("クリックできる距離（m）")]
    [SerializeField] private float clickDistance = 3f;

    [Header("Shop UI を開いたときに呼ばれる（UIを表示する物を接続）")]
    public UnityEvent onOpenShop;

    [Header("Shop UI を閉じたときに呼ばれる（UIを非表示にする物を接続）")]
    public UnityEvent onCloseShop;

    [Header("ゲーム開始時に隠す Shop UI（ShopUI を接続）")]
    [SerializeField] private GameObject shopUI;

    [Header("ふわっと出す演出（Shop UI のルートに付けた CanvasGroup・任意）")]
    [SerializeField] private CanvasGroup shopGroup;
    [Header("演出の時間（秒）")]
    [SerializeField] private float fadeTime = 0.2f;
    [Header("出るときの最初の大きさ（1 が普通の大きさ）")]
    [SerializeField] private float startScale = 0.92f;

    [Header("効果音（AudioSource は店員さんなど、いつも表示されている物に付ける）")]
    [SerializeField] private AudioSource audioSource;
    [Tooltip("店に入ったとき（開店）")]
    [SerializeField] private AudioClip openSE;
    [Tooltip("店から帰ったとき")]
    [SerializeField] private AudioClip closeSE;

    // Shopを開いているかどうか
    public static bool IsShopOpenNow { get; private set; }

    // Escで閉じた同じフレームは、設定画面（ESC）を開かないようにする
    public static bool BlockEscape { get; private set; }

    // 最後にお店を閉じたフレーム（閉じた直後のESCで、設定画面を開かないようにする）
    public static int LastCloseFrame { get; private set; } = -100;

    /// <summary>
    /// お店を閉じたばかりか（閉じたフレームと、その次のフレーム）
    /// </summary>
    public static bool JustClosed => Time.frameCount - LastCloseFrame <= 1;

    private int shopkeeperLayer = -1;
    private Coroutine fadeRoutine;

    private void Start()
    {
        shopkeeperLayer = LayerMask.NameToLayer("Shopkeeper");

        // ゲームを始めたときは、Shop UI を隠しておく
        if (shopUI != null) shopUI.SetActive(false);
        IsShopOpenNow = false;
    }

    private void Update()
    {
        // 開いている間は、Escape で閉じる
        if (IsShopOpenNow)
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                CloseShop();
                BlockEscape = true;
            }
            return;
        }

        if (!Input.GetMouseButtonDown(0)) return;
        if (!CanOpen()) return;
        if (!ClickedShopkeeper()) return;

        OpenShop();
    }

    private void LateUpdate()
    {
        // 同じフレームの処理が終わったら、ESCのブロックを外す
        BlockEscape = false;
    }

    private void OnDestroy()
    {
        IsShopOpenNow = false;
    }

    /// <summary>
    /// クロスヘアの先に、店員さん（Shopkeeperレイヤー）があるか
    /// </summary>
    private bool ClickedShopkeeper()
    {
        Camera cam = Camera.main;
        if (cam == null || shopkeeperLayer < 0) return false;

        Ray ray = new Ray(cam.transform.position, cam.transform.forward);
        foreach (RaycastHit hit in Physics.RaycastAll(ray, clickDistance))
        {
            if (hit.collider.gameObject.layer == shopkeeperLayer) return true;
        }
        return false;
    }

    /// <summary>
    /// ほかの操作中（鑑定・交渉・図鑑・掲示板・インベントリ）は開かない
    /// </summary>
    private bool CanOpen()
    {
        if (InspectionManager.Instance != null && InspectionManager.Instance.IsInspecting) return false;
        if (NegotiationManager.Instance != null && NegotiationManager.Instance.IsNegotiating) return false;
        if (TreasureBookUI.IsBookOpenNow) return false;
        if (AuctionBoardUI.Instance != null && AuctionBoardUI.Instance.IsOpen) return false;
        if (AuctionResultUI.Instance != null && AuctionResultUI.Instance.IsOpen) return false;

        InventoryUI inventory = FindObjectOfType<InventoryUI>();
        if (inventory != null && inventory.IsOpen) return false;

        return true;
    }

    /// <summary>
    /// Shop を開く（カーソルを出して、プレイヤーの操作と視点を止める）
    /// </summary>
    public void OpenShop()
    {
        if (IsShopOpenNow) return;

        IsShopOpenNow = true;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        SetPlayerControl(false);

        onOpenShop?.Invoke();
        PlaySE(openSE);

        //チュートリアル：店員さんに話しかけた
        TutorialManager.Complete("shop_humanspeak");

        // お金の表示（MonayUI）を、店のUIより前に出す（閉じたら元に戻す）
        MonayUIOrder.BringToFront();

        StartFade(true);
    }

    /// <summary>
    /// Shop を閉じる（カーソルを戻して、プレイヤーの操作と視点を戻す）
    /// </summary>
    public void CloseShop()
    {
        if (!IsShopOpenNow) return;

        IsShopOpenNow = false;
        LastCloseFrame = Time.frameCount;
        PlaySE(closeSE);

        //チュートリアル：お店を出た（カードを買う前に出たときは、まだチェックしない）
        if (!TutorialManager.IsPending("Shop_buycard")) TutorialManager.Complete("shop_exit");

        // お金の表示を、元の順番に戻す
        MonayUIOrder.Restore();
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SetPlayerControl(true);

        if (shopGroup != null)
        {
            // 演出のあとで、UIを非表示にする
            StartFade(false);
        }
        else
        {
            onCloseShop?.Invoke();
        }
    }

    private void StartFade(bool show)
    {
        if (shopGroup == null) return;

        if (fadeRoutine != null) StopCoroutine(fadeRoutine);
        fadeRoutine = StartCoroutine(Fade(show));
    }

    private IEnumerator Fade(bool show)
    {
        Transform tr = shopGroup.transform;
        shopGroup.interactable = false;
        shopGroup.blocksRaycasts = false;

        float t = 0f;
        while (t < fadeTime)
        {
            t += Time.unscaledDeltaTime;
            float k = Mathf.Clamp01(t / fadeTime);
            float p = 1f - Mathf.Pow(1f - k, 3f); // 最初は速く、最後はゆっくり
            float alpha = show ? p : 1f - p;

            shopGroup.alpha = alpha;
            tr.localScale = Vector3.one * Mathf.Lerp(startScale, 1f, alpha);

            yield return null;
        }

        shopGroup.alpha = show ? 1f : 0f;
        tr.localScale = Vector3.one * (show ? 1f : startScale);

        if (show)
        {
            shopGroup.interactable = true;
            shopGroup.blocksRaycasts = true;
        }
        else
        {
            onCloseShop?.Invoke();
        }
    }

    private void SetPlayerControl(bool on)
    {
        MouseLook look = FindObjectOfType<MouseLook>();
        if (look != null) look.enabled = on;

        PlayerMove move = FindObjectOfType<PlayerMove>();
        if (move != null) move.enabled = on;

        PlayerLook playerLook = FindObjectOfType<PlayerLook>();
        if (playerLook != null) playerLook.enabled = on;
    }

    // 効果音を鳴らす（AudioSource か音が空なら鳴らさない）
    private void PlaySE(AudioClip clip)
    {
        if (audioSource != null && clip != null) audioSource.PlayOneShot(clip);
    }
}
