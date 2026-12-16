using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
/// <summary>
/// 図鑑の1ページ分（お宝の種類ごとに Inspector で入れる）
/// </summary>
[System.Serializable]
public class TreasureBookPage
{
    [Tooltip("どのお宝のページか")]
    public ItemData.ItemCategory kind;

    [Tooltip("傷の写真（Img_scratch）")]
    public Sprite scratchImage;
    [Tooltip("見た目の写真1（Img_original1）")]
    public Sprite original1Image;
    [Tooltip("見た目の写真2（Img_original2）")]
    public Sprite original2Image;

    [Tooltip("傷の写真の上の文字（Txt_Scratch）。空なら変えない")]
    public string scratchText;
    [Tooltip("見た目の写真1の上の文字（Txt_original2 に入る）。空なら変えない")]
    public string original1Text;
    [Tooltip("見た目の写真2の上の文字（Txt_original1 に入る）。空なら変えない")]
    public string original2Text;

    [Tooltip("お宝の情報（Txt_Information）。空なら変えない")]
    [TextArea(2, 5)]
    public string information;

    [Tooltip("「お宝を見る」で回して見せる、本物のお宝のプレハブ")]
    public GameObject realTreasure;
}

/// <summary>
/// 図鑑のUIの処理
/// </summary>
public class TreasureBookUI : MonoBehaviour
{
    [Header("お宝の種類ごとのページ"), SerializeField]
    private List<TreasureBookPage> pages = new List<TreasureBookPage>();

    [Header("「お宝を見る」で回す速さ（1秒に何度）"), SerializeField]
    private float previewRotateSpeed = 40f;

    [Header("「お宝を見る」を出す場所（空なら左のページに自動で作る）"), SerializeField]
    private RectTransform previewArea;

    [Header("BookUIのパネル"), SerializeField]
    private GameObject bookUI;

    [Header("本のImage"), SerializeField]
    private GameObject bookImage;

    [Header("InspectionManagerをアタッチ"), SerializeField]
    private InspectionManager inspectionManager;

    private AudioSource audioSource;

    [Header("ページを開くSE"), SerializeField]
    private AudioClip openSE;
    [Header("ページを閉じるSE"), SerializeField]
    private AudioClip closeSE;

    //デバック用どこでも開ける用
    [SerializeField]private bool debugOpen = false;
    //ページを開いているかどうか
    public bool isBookOpen = false;

    //図鑑が開いているかを、他のスクリプトから見るための情報
    public static bool IsBookOpenNow { get; private set; }

    void Start()
    {
        //格納
        if (audioSource == null)
        {
            audioSource = GetComponent<AudioSource>();
        }

        //画像を非表示にする
        bookUI.SetActive(false);

        //フラグを最初に決める
        isBookOpen = false;
    }

    private void Update()
    {
        //BKeyを押したら本を開くか閉じる※デバック用の設定あり
        if (Input.GetKeyDown(KeyCode.B)&&(inspectionManager.IsInspecting || debugOpen))
        {
            if (!isBookOpen)
            {
                //カーソル表示
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;

                //表示
                bookUI.SetActive(true);
                isBookOpen = true;
                IsBookOpenNow = true;

                //今鑑定しているお宝に合わせて、ページを書き直す
                RefreshPage();

                //お金の表示（MonayUI）を、図鑑より前に出す
                MonayUIOrder.BringToFront();

                //図鑑を開いている間は、プレイヤーの操作と視点を止める
                SetPlayerControl(false);

                //SEを鳴らす
                if (audioSource != null && openSE != null)
                {
                    audioSource.PlayOneShot(openSE);
                }
            }
            else
            {
                //カーソル非表示
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;

                //非表示
                bookUI.SetActive(false);
                isBookOpen = false;

                //「お宝を見る」を出していたら片付ける
                HideTreasure();

                //お金の表示（MonayUI）を、元の順番に戻す
                MonayUIOrder.Restore();

                //図鑑を閉じたら、プレイヤーの操作と視点を戻す
                IsBookOpenNow = false;

                if (InspectionManager.Instance != null && InspectionManager.Instance.IsInspecting)
                {
                    //鑑定中は、移動と視点を止めたままにして、カーソルは出しておく
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
                else
                {
                    SetPlayerControl(true);
                }
                //SEを鳴らす
                if (audioSource != null && closeSE != null)
                {
                    audioSource.PlayOneShot(closeSE);
                }
            }
        }
    }

    /// <summary>
    /// 今鑑定しているお宝の名前と説明を出して、ロックを決め直す
    /// </summary>
    private void RefreshPage()
    {
        ItemData data = InspectionManager.Instance != null ? InspectionManager.Instance.CurrentItemData : null;

        if (data != null)
        {
            Text nameText = FindText("Txt_NameTreasure");
            Text descriptionText = FindText("Txt_Description");
            if (nameText != null) nameText.text = data.itemName.ToString();
            if (descriptionText != null) descriptionText.text = data.itemDescription;

            //種類ごとのページ（写真・情報）を入れる
            TreasureBookPage page = FindPage(data.itemName);
            if (page != null)
            {
                SetImage("Img_scratch", page.scratchImage);
                SetImage("Img_original1", page.original1Image);
                SetImage("Img_original2", page.original2Image);

                //写真の上の文字（傷・見た目1・見た目2）
                SetText("Txt_Scratch", page.scratchText);
                //図鑑の中では Txt_original1 と Txt_original2 の置き場所が写真と逆なので、入れかえて入れる
                SetText("Txt_original2", page.original1Text);
                SetText("Txt_original1", page.original2Text);

                Text infoText = FindText("Txt_Information");
                if (infoText != null && !string.IsNullOrEmpty(page.information)) infoText.text = page.information;
            }
        }

        //前のお宝を見せていたら片付ける
        HideTreasure();

        //ロックの欄を、ひとつずつ決め直す
        foreach (BookUnlock unlock in bookUI.GetComponentsInChildren<BookUnlock>(true))
        {
            unlock.Refresh();
        }
    }

    //今のお宝の種類のページを探す
    private TreasureBookPage FindPage(ItemData.ItemCategory kind)
    {
        foreach (TreasureBookPage page in pages)
        {
            if (page != null && page.kind == kind) return page;
        }
        return null;
    }

    //図鑑の中から、名前で絵を探して入れる（写真がないときはそのまま）
    private void SetImage(string objectName, Sprite sprite)
    {
        if (sprite == null) return;
        foreach (Image image in bookUI.GetComponentsInChildren<Image>(true))
        {
            if (image.gameObject.name == objectName)
            {
                image.sprite = sprite;
                image.color = Color.white;
                image.preserveAspect = true;
                return;
            }
        }
    }

    // ===== 「お宝を見る」：本物のお宝を回して見せる =====

    //回して見せるための、カメラ・映す画面・お宝
    private Camera previewCamera;
    private RenderTexture previewTexture;
    private RawImage previewImage;
    private GameObject previewTreasure;

    //映す場所（ゲームの世界のずっと下。ほかの物が映らないところ）
    private static readonly Vector3 PreviewPosition = new Vector3(0f, -1000f, 0f);

    /// <summary>
    /// 「お宝を見る」ボタンから呼ぶ（もう一度押すと閉じる）
    /// </summary>
    public void ToggleTreasure()
    {
        if (previewTreasure != null) HideTreasure();
        else ShowTreasure();
    }

    /// <summary>
    /// 今のお宝の、本物を回して見せる
    /// </summary>
    public void ShowTreasure()
    {
        ItemData data = InspectionManager.Instance != null ? InspectionManager.Instance.CurrentItemData : null;
        if (data == null) return;

        TreasureBookPage page = FindPage(data.itemName);
        if (page == null || page.realTreasure == null)
        {
            Debug.Log("[図鑑] " + data.itemName + " の本物のお宝（Real Treasure）が入っていません");
            return;
        }

        HideTreasure();
        PreparePreview();

        //本物のお宝を出して、動きや当たり判定を止める（見るだけにする）
        previewTreasure = Instantiate(page.realTreasure, PreviewPosition, Quaternion.identity);
        foreach (MonoBehaviour mb in previewTreasure.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;
        foreach (Collider col in previewTreasure.GetComponentsInChildren<Collider>(true)) col.enabled = false;
        foreach (Rigidbody rb in previewTreasure.GetComponentsInChildren<Rigidbody>(true)) rb.isKinematic = true;

        //お宝の真ん中がカメラの前に来るようにして、大きさに合わせてカメラを離す
        Renderer[] renderers = previewTreasure.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            previewTreasure.transform.position += PreviewPosition - b.center;

            float size = Mathf.Max(b.size.x, b.size.y, b.size.z);
            float distance = size / (2f * Mathf.Tan(previewCamera.fieldOfView * 0.5f * Mathf.Deg2Rad)) * 1.6f;
            previewCamera.transform.position = PreviewPosition + new Vector3(0f, size * 0.15f, -distance);
            previewCamera.transform.LookAt(PreviewPosition);
            previewCamera.nearClipPlane = Mathf.Max(0.01f, distance * 0.05f);
            previewCamera.farClipPlane = distance * 4f + size;
        }

        previewCamera.gameObject.SetActive(true);
        previewImage.gameObject.SetActive(true);
    }

    /// <summary>
    /// 「お宝を見る」を閉じる
    /// </summary>
    public void HideTreasure()
    {
        if (previewTreasure != null) Destroy(previewTreasure);
        previewTreasure = null;
        if (previewCamera != null) previewCamera.gameObject.SetActive(false);
        if (previewImage != null) previewImage.gameObject.SetActive(false);
    }

    //映すためのカメラ・光・画面を、最初の1回だけ作る
    private void PreparePreview()
    {
        if (previewCamera != null) return;

        previewTexture = new RenderTexture(1024, 1024, 24, RenderTextureFormat.ARGB32);

        //カメラ（背景は透明にして、お宝だけを映す）
        GameObject camObj = new GameObject("TreasureBookPreviewCamera");
        previewCamera = camObj.AddComponent<Camera>();
        previewCamera.clearFlags = CameraClearFlags.SolidColor;
        previewCamera.backgroundColor = new Color(0f, 0f, 0f, 0f);
        previewCamera.fieldOfView = 30f;
        previewCamera.targetTexture = previewTexture;

        //お宝を照らす光
        GameObject lightObj = new GameObject("TreasureBookPreviewLight");
        lightObj.transform.SetParent(camObj.transform, false);
        lightObj.transform.localRotation = Quaternion.Euler(30f, -30f, 0f);
        Light light = lightObj.AddComponent<Light>();
        light.type = LightType.Directional;
        light.intensity = 1.2f;

        //図鑑の上に、映した絵を出す
        RectTransform parent = previewArea != null ? previewArea : (bookImage != null ? bookImage.transform as RectTransform : bookUI.transform as RectTransform);
        GameObject imgObj = new GameObject("TreasureBookPreviewImage", typeof(RectTransform), typeof(RawImage));
        imgObj.transform.SetParent(parent, false);
        RectTransform rt = imgObj.GetComponent<RectTransform>();
        if (previewArea != null)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
        }
        else
        {
            //左のページの真ん中あたり
            rt.anchorMin = new Vector2(0.08f, 0.12f);
            rt.anchorMax = new Vector2(0.47f, 0.88f);
        }
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        rt.SetAsLastSibling();

        previewImage = imgObj.GetComponent<RawImage>();
        previewImage.texture = previewTexture;
        previewImage.raycastTarget = false;
    }

    private void LateUpdate()
    {
        //出している間は、ゆっくり回す
        if (previewTreasure != null)
        {
            previewTreasure.transform.RotateAround(PreviewPosition, Vector3.up, previewRotateSpeed * Time.unscaledDeltaTime);
        }
    }

    private void OnDestroy()
    {
        if (previewTexture != null) previewTexture.Release();
    }

    //図鑑の中から、名前で文字を探して書き込む（空のときはそのまま）
    private void SetText(string objectName, string value)
    {
        if (string.IsNullOrEmpty(value)) return;
        Text text = FindText(objectName);
        if (text != null) text.text = value;
    }

    //図鑑の中から、名前で文字を探す
    private Text FindText(string objectName)
    {
        foreach (Text text in bookUI.GetComponentsInChildren<Text>(true))
        {
            if (text.gameObject.name == objectName) return text;
        }
        return null;
    }

    /// <summary>
    /// プレイヤーの移動と視点を止めたり、動けるようにしたりする
    /// </summary>
    private void SetPlayerControl(bool isActive)
    {
        //プレイヤーはあとからスポーンするので、そのときに探す
        MouseLook mouseLook = FindObjectOfType<MouseLook>();
        PlayerMove playerMove = FindObjectOfType<PlayerMove>();
        PlayerLook playerLook = FindObjectOfType<PlayerLook>();

        if (mouseLook != null) mouseLook.enabled = isActive;
        if (playerMove != null) playerMove.enabled = isActive;
        if (playerLook != null) playerLook.enabled = isActive;
    }
}
