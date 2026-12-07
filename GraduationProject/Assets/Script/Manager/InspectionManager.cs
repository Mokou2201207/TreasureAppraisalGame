using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 鑑定システムおよび購入・お客さん返却処理を管理するマネージャー※AI担当
/// </summary>
public class InspectionManager : MonoBehaviour
{
    public static InspectionManager Instance { get; private set; }

    [Header("プレイヤー制御スクリプト")]
    [SerializeField] private PlayerMove playerMoveScript;   // プレイヤー移動スクリプト (PlayerMove)
    [SerializeField] private MouseLook mouseLookScript;     // 視点移動スクリプト (MouseLook)
    [SerializeField] private PlayerLook playerLookScript;   // インタラクションRay判定 (PlayerLook)

    [Header("背景暗転・UI用パネル")]
    [SerializeField] private GameObject blurOrDarkPanel;

    [Header("クロスヘア用テキスト")]
    [SerializeField] private Text crosshairText;

    [Header("鑑定情報表示用UIテキスト")]
    [SerializeField] private Text itemDescriptionText;
    [SerializeField] private Text itemCustomerDescriptionText;
    [SerializeField] private Text appraisalMission1Text;
    [SerializeField] private Text appraisalMission2Text;

    [Header("鑑定金額表示用UIテキスト")]
    [Tooltip("お宝の名前を表示するテキスト")]
    [SerializeField] private Text itemNameText;
    [SerializeField] private Text highestPriceText;
    [SerializeField] private Text damagedPriceText;
    [SerializeField] private Text customerDescriptionPriceText;
    [SerializeField] private Text mission1PriceText;
    [SerializeField] private Text mission2PriceText;
    [SerializeField] private Text finalPriceText;

    [Header("減額判定用丸ボタン (Button + 丸表示)")]
    [SerializeField] private Button damagedButton;
    [SerializeField] private GameObject damagedCircleMark;
    [SerializeField] private Button customerDescriptionButton;
    [SerializeField] private GameObject customerDescriptionCircleMark;
    [SerializeField] private Button mission1Button;
    [SerializeField] private GameObject mission1CircleMark;
    [SerializeField] private Button mission2Button;
    [SerializeField] private GameObject mission2CircleMark;

    [Header("お客さんの話（吹き出し）")]
    [Tooltip("お客さんの話を出したり閉じたりするキー")]
    [SerializeField] private KeyCode talkKey = KeyCode.Q;
    [Tooltip("吹き出しのオブジェクト（画像とテキストの親）")]
    [SerializeField] private GameObject speechBubble;
    [Tooltip("吹き出しの中に出すテキスト")]
    [SerializeField] private Text speechBubbleText;
    [Tooltip("吹き出しが出てくるときに、どれだけずれた位置からスライドしてくるか")]
    [SerializeField] private Vector2 bubbleSlideOffset = new Vector2(-80f, 0f);
    [Tooltip("吹き出しがスライドする時間（秒）")]
    [SerializeField] private float bubbleSlideDuration = 0.25f;
    [Tooltip("1文字出すまでの時間（秒）")]
    [SerializeField] private float charInterval = 0.05f;

    [Header("お客さんが喋るときのSE")]
    [SerializeField] private AudioClip talkSE;
    [SerializeField, Range(0f, 1f)] private float talkSEVolume = 0.6f;
    [Tooltip("何文字ごとにSEを鳴らすか")]
    [SerializeField] private int talkSEEveryChars = 2;
    [Tooltip("SEの高さのばらつき（毎回少し変えて喋っている感じにする）")]
    [SerializeField] private float talkSEPitchRange = 0.08f;
    [SerializeField] private AudioSource talkSESource;

    // 吹き出しの状態
    private enum BubbleState { Hidden, Opening, Shown, Closing }
    private BubbleState bubbleState = BubbleState.Hidden;
    private Coroutine bubbleCoroutine;
    private RectTransform bubbleRect;
    private CanvasGroup bubbleGroup;
    private Vector2 bubbleBasePos;
    private string fullTalkText = "";

    // 吹き出しが出ているかどうか（キー表示の切り替えに使う）
    public bool IsSpeechBubbleOpen => bubbleState != BubbleState.Hidden;

    private ItemData currentItemData;
    public ItemData CurrentItemData => currentItemData;
    private float currentCalculatedPrice;
    public float CurrentCalculatedPrice => currentCalculatedPrice;

    [Header("鑑定アイテム配置位置（鑑定台）")]
    [SerializeField] private Transform inspectionTablePos;
    [SerializeField] private bool centerItemToBounds = true; // お宝モデルの中心（バウンディングボックス中心）に合わせるか
    [SerializeField] private Vector3 inspectionOffset = Vector3.zero; // 配置の微調整用オフセット

    [Header("鑑定中のカメラ特定位置")]
    [SerializeField] private Transform inspectionCameraPos;

    [Header("カメラ回転・注視設定")]
    [SerializeField] private bool lookAtInspectionTable = true; // 移動時に自動でお宝（鑑定台）の方向を向くか
    [SerializeField] private bool smoothCameraMove = true;      // スムーズな補間移動を行うか
    [SerializeField] private float cameraMoveSpeed = 6.0f;       // カメラ移動スピード

    [Header("振り向くときのSE")]
    [Tooltip("鑑定台へ振り向くときと、お客さんへ振り向き返すときのSE")]
    [SerializeField] private AudioClip turnSE;
    [SerializeField, Range(0f, 1f)] private float turnSEVolume = 1f;
    [Tooltip("SEを鳴らすAudioSource（空なら自動で用意する）")]
    [SerializeField] private AudioSource turnSESource;

    [Header("交渉時のカメラ設定")]
    [Tooltip("お客さんの顔の高さオフセット")]
    [SerializeField] private float customerFaceHeightOffset = 1.6f;

    [Header("お宝の回転・拡大縮小（ズーム）インスペクター設定")]
    [Tooltip("マウスドラッグ時の回転感度")]
    [SerializeField] private float rotationSpeed = 5.0f;
    [Tooltip("拡大縮小（ズーム）機能を有効にするか")]
    [SerializeField] private bool enableZoom = true;
    [Tooltip("マウスホイールのズーム倍率スピード")]
    [SerializeField] private float zoomSpeed = 2.0f;
    [Tooltip("最小縮小倍率（初期サイズの何倍まで縮小可能か）")]
    [SerializeField] private float minScaleMultiplier = 0.3f;
    [Tooltip("最大拡大倍率（初期サイズの何倍まで拡大可能か）")]
    [SerializeField] private float maxScaleMultiplier = 3.0f;

    private GameObject currentInspectingItem;
    public bool isInspecting = false;

    // カメラ元の位置・回転の保持用
    private Camera mainCamera;
    private Vector3 savedCameraPos;
    private Quaternion savedCameraRot;
    private Coroutine cameraMoveCoroutine;
    // プレイヤーから見たカメラの位置と向き（元に戻すときに使う）
    private Vector3 savedCameraLocalPos;
    private Quaternion savedCameraLocalRot;
    // カメラを元に戻している途中かどうか（戻り切るまでプレイヤーを動かさない）
    private bool isReturningCamera = false;

    public bool IsInspecting => isInspecting;

    // 鑑定を終えたときのお宝の状態とプレイヤーのチェック（買い取りが成立したら持ち物に入れる）
    private PurchasedItem pendingRecord;

    // 最後に鑑定したお宝（交渉から鑑定に戻るときに使う）
    private GameObject lastInspectedTarget;
    // 交渉から鑑定に戻っている途中かどうか
    private bool isReturningToInspection = false;
    // 鑑定を始めたフレーム（交渉から戻った右クリックで、すぐ鑑定が終わらないようにする）
    private int inspectionStartFrame = -1;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        if (blurOrDarkPanel != null)
        {
            blurOrDarkPanel.SetActive(false);
        }

        SetupSpeechBubble();
    }

    private void Start()
    {
        AutoFindPlayerComponents();
        SetupButtonListeners();
    }

    /// <summary>
    /// プレイヤーの移動・視点移動スクリプトとカメラを自動検出
    /// </summary>
    private void AutoFindPlayerComponents()
    {
        if (playerMoveScript == null) playerMoveScript = FindObjectOfType<PlayerMove>();
        if (mouseLookScript == null) mouseLookScript = FindObjectOfType<MouseLook>();
        if (playerLookScript == null) playerLookScript = FindObjectOfType<PlayerLook>();

        if (mainCamera == null)
        {
            mainCamera = Camera.main;
        }
    }

    /// <summary>
    /// 鑑定を開始する
    /// </summary>
    /// <param name="itemPrefab">鑑定対象のお宝Prefabまたはゲームオブジェクト</param>
    public void StartInspection(GameObject itemPrefab)
    {
        if (isInspecting) return;
        isInspecting = true;
        isReturningCamera = false;

        // チュートリアル：鑑定を始めた
        TutorialManager.Complete("treasure_Get");
        lastInspectedTarget = itemPrefab;
        inspectionStartFrame = Time.frameCount;

        AutoFindPlayerComponents();

        // クロスヘアテキストをクリア
        if (crosshairText != null) crosshairText.text = "";

        // 鑑定開始時に交渉パネルを非表示
        if (NegotiationManager.Instance != null)
        {
            NegotiationManager.Instance.HideAppraisalAcceptancePanel();
        }

        // 1. プレイヤーの移動・視点移動を停止
        SetPlayerControlsActive(false);

        // マウスカーソルを開放
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        // 2. カメラをお宝の方向（特定位置）へ移動
        MoveCameraToInspectionPosition();

        // 3. 背景パネル表示
        if (blurOrDarkPanel != null)
        {
            blurOrDarkPanel.SetActive(true);
        }

        // 4. 鑑定台にお宝モデルを生成・完全に位置固定
        if (itemPrefab != null)
        {
            if (inspectionTablePos != null)
            {
                // カウンターのお宝が光っていたら消してからコピーし、鑑定台のお宝は光らせない
                Outline counterOutline = itemPrefab.GetComponent<Outline>();
                if (counterOutline != null) counterOutline.enabled = false;

                currentInspectingItem = Instantiate(itemPrefab, inspectionTablePos.position, inspectionTablePos.rotation);

                Outline copiedOutline = currentInspectingItem.GetComponent<Outline>();
                if (copiedOutline != null) Destroy(copiedOutline);
                currentInspectingItem.transform.SetParent(inspectionTablePos);
                currentInspectingItem.transform.localPosition = Vector3.zero; // 鑑定台の中心にピタッと固定

                // お宝の見た目の中心（Z軸含むバウンディングボックス中心）に合わせる補正
                if (centerItemToBounds)
                {
                    Renderer[] renderers = currentInspectingItem.GetComponentsInChildren<Renderer>();
                    if (renderers.Length > 0)
                    {
                        Bounds bounds = renderers[0].bounds;
                        for (int i = 1; i < renderers.Length; i++)
                        {
                            bounds.Encapsulate(renderers[i].bounds);
                        }
                        Vector3 localCenter = inspectionTablePos.InverseTransformPoint(bounds.center);
                        currentInspectingItem.transform.localPosition = -localCenter + inspectionOffset;
                    }
                    else
                    {
                        currentInspectingItem.transform.localPosition = inspectionOffset;
                    }
                }
                else
                {
                    currentInspectingItem.transform.localPosition = inspectionOffset;
                }
            }
            else
            {
                currentInspectingItem = itemPrefab;
            }

            // 【落下防止】物理挙動 (Rigidbody) を無効化・固定化して一切落ちないようにする
            Rigidbody[] rbs = currentInspectingItem.GetComponentsInChildren<Rigidbody>();
            foreach (var rb in rbs)
            {
                // isKinematicのときに速度を入れると警告が出るので、動いている物だけ先に止める
                if (!rb.isKinematic)
                {
                    rb.velocity = Vector3.zero;
                    rb.angularVelocity = Vector3.zero;
                }
                rb.isKinematic = true;
                rb.useGravity = false;
            }

            // 【判定調整】Colliderのめり込み等で跳ね飛ぶのを防ぐ
            Collider[] cols = currentInspectingItem.GetComponentsInChildren<Collider>();
            foreach (var col in cols)
            {
                col.isTrigger = true;
            }

            // 回転・ズーム操作スクリプト（ItemInspectController）のアタッチ＆インスペクター設定反映
            ItemInspectController inspectController = currentInspectingItem.GetComponent<ItemInspectController>();
            if (inspectController == null)
            {
                inspectController = currentInspectingItem.AddComponent<ItemInspectController>();
            }
            inspectController.SetZoomSettings(zoomSpeed, minScaleMultiplier, maxScaleMultiplier, enableZoom);
            inspectController.StartInspect();

            // カウンターでは隠している傷やミッションの見た目を、鑑定台のお宝だけに出す
            ShowTreasureVisuals(currentInspectingItem);

            // ItemDataのテキスト情報をUIに表示
            ItemData itemData = itemPrefab != null ? itemPrefab.GetComponent<ItemData>() : null;
            if (itemData == null && itemPrefab != null) itemData = itemPrefab.GetComponentInParent<ItemData>();
            if (itemData == null && itemPrefab != null) itemData = itemPrefab.GetComponentInChildren<ItemData>();
            UpdateInspectionUI(itemData);
        }
    }

    /// <summary>
    /// 鑑定を終了する
    /// </summary>
    public void EndInspection()
    {
        if (!isInspecting) return;
        isInspecting = false;

        // 鑑定中モデルの破棄
        if (currentInspectingItem != null)
        {
            Destroy(currentInspectingItem);
            currentInspectingItem = null;
        }

        // 背景パネル非表示
        if (blurOrDarkPanel != null)
        {
            blurOrDarkPanel.SetActive(false);
        }

        // チェックが消える前に、鑑定結果を覚えておく
        SaveAppraisalRecord();

        // UIテキストの表示クリア
        ClearInspectionUI();

        // カメラをお客さんの顔付近に向ける
        LookAtCurrentCustomerFace();

        // 交渉中はプレイヤーの移動・視点移動を無効のままにする

        // 交渉用パネルを表示
        if (NegotiationManager.Instance != null)
        {
            NegotiationManager.Instance.ShowAppraisalAcceptancePanel();
        }
    }

    /// <summary>
    /// Enterキー押下で「購入・買い取り」を決定し、お宝を消去・回収してお客さんを帰す処理
    /// </summary>
    public void BuyItemAndFinishCustomer()
    {
        // 1. 鑑定モードを終了（カメラ復帰・鑑定表示用モデル破棄）
        if (isInspecting)
        {
            EndInspection();
        }

        // 2. カウンターの上にお客さんが出したお宝オブジェクトを消去・回収
        if (DropItemManager.Instance != null)
        {
            DropItemManager.Instance.ClearDroppedItem();
        }

        // 3. レジ最前列（queuePositionNumber == 0）のお客さんを取得して退場（FinishCheckout）
        MoveWaypoint currentCustomer = FindCurrentCustomer();

        if (currentCustomer != null)
        {
            Debug.Log("[InspectionManager] お宝を購入・回収しました！お客さんが帰宅します。");
            currentCustomer.FinishCheckout();
        }
        else
        {
            Debug.Log("[InspectionManager] 購入処理を実行しましたが、レジ前のお客さんが見つかりませんでした。");
        }

        // 取引完了時に交渉パネルを非表示
        if (NegotiationManager.Instance != null)
        {
            NegotiationManager.Instance.HideAppraisalAcceptancePanel();
        }

        // カメラを元の位置へ戻す
        ReturnCameraToOriginalPosition();

        // プレイヤーの移動と視点操作を再開
        SetPlayerControlsActive(true);

        // 取引が終わったらマウスカーソルを消して画面中央に固定する
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    /// <summary>
    /// 交渉決裂時にお宝を買い取らずお客さんを帰す処理
    /// </summary>
    public void FinishCustomerWithoutBuying()
    {
        if (isInspecting)
        {
            EndInspection();
        }

        // お客さんがお宝を持ち帰るのでカウンターから消す
        if (DropItemManager.Instance != null)
        {
            DropItemManager.Instance.ClearDroppedItem();
        }

        MoveWaypoint currentCustomer = FindCurrentCustomer();
        if (currentCustomer != null)
        {
            Debug.Log("[InspectionManager] 交渉決裂。お客さんはお宝を持って帰りました。");
            currentCustomer.FinishCheckout();
        }

        if (NegotiationManager.Instance != null)
        {
            NegotiationManager.Instance.HideAppraisalAcceptancePanel();
        }

        ReturnCameraToOriginalPosition();
        SetPlayerControlsActive(true);

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    /// <summary>
    /// レジ前（最前列）のお客さんを検索
    /// </summary>
    private MoveWaypoint FindCurrentCustomer()
    {
        MoveWaypoint[] customers = FindObjectsOfType<MoveWaypoint>();

        // 並び順の番号が全員同じでも先頭を選べるよう、カウンターに着いて止まっている客の中で一番近い客を先頭とみなす
        MoveWaypoint front = FindClosestCustomer(customers, true);
        if (front == null) front = FindClosestCustomer(customers, false);
        return front;
    }

    /// <summary>
    /// 列に並んでいる客の中から鑑定台に一番近い客を探す
    /// </summary>
    private MoveWaypoint FindClosestCustomer(MoveWaypoint[] customers, bool onlyArrived)
    {
        Vector3 basePos;
        if (inspectionTablePos != null) basePos = inspectionTablePos.position;
        else if (mainCamera != null) basePos = savedCameraPos;
        else basePos = Vector3.zero;

        MoveWaypoint closest = null;
        float minDist = Mathf.Infinity;
        foreach (var c in customers)
        {
            if (c == null || c.queuePositionNumber < 0) continue;
            if (onlyArrived && !c.isStopped) continue;

            float dist = Vector3.Distance(c.transform.position, basePos);
            if (dist < minDist)
            {
                minDist = dist;
                closest = c;
            }
        }
        return closest;
    }

    /// <summary>
    /// カメラをお宝（鑑定台）の方向へ向けて特定位置へ移動
    /// </summary>
    private void MoveCameraToInspectionPosition()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return;

        // 元の位置・回転を記憶（交渉から戻るときは、最初に覚えた位置をそのまま使う）
        if (!isReturningToInspection)
        {
            savedCameraPos = mainCamera.transform.position;
            savedCameraRot = mainCamera.transform.rotation;
            savedCameraLocalPos = mainCamera.transform.localPosition;
            savedCameraLocalRot = mainCamera.transform.localRotation;
        }

        PlayTurnSE(turnSE);

        Vector3 targetPos = (inspectionCameraPos != null) ? inspectionCameraPos.position : mainCamera.transform.position;
        Quaternion targetRot = (inspectionCameraPos != null) ? inspectionCameraPos.rotation : mainCamera.transform.rotation;

        // お宝（鑑定台）の方向を自動的に向かせる
        if (lookAtInspectionTable && inspectionTablePos != null)
        {
            Vector3 dir = (inspectionTablePos.position - targetPos).normalized;
            if (dir != Vector3.zero)
            {
                targetRot = Quaternion.LookRotation(dir);
            }
        }

        if (cameraMoveCoroutine != null) StopCoroutine(cameraMoveCoroutine);

        if (smoothCameraMove)
        {
            cameraMoveCoroutine = StartCoroutine(AnimateCamera(targetPos, targetRot));
        }
        else
        {
            mainCamera.transform.position = targetPos;
            mainCamera.transform.rotation = targetRot;
        }
    }

    /// <summary>
    /// カメラをお客さんの顔付近に向ける
    /// </summary>
    private void LookAtCurrentCustomerFace()
    {
        if (mainCamera == null) mainCamera = Camera.main;
        if (mainCamera == null) return;

        PlayTurnSE(turnSE);

        MoveWaypoint customer = FindCurrentCustomer();
        Vector3 targetPos = savedCameraPos;
        Quaternion targetRot = savedCameraRot;

        if (customer != null)
        {
            Vector3 customerFacePos = customer.transform.position + Vector3.up * customerFaceHeightOffset;
            Vector3 dir = (customerFacePos - targetPos).normalized;
            if (dir != Vector3.zero)
            {
                targetRot = Quaternion.LookRotation(dir);
            }
        }

        if (cameraMoveCoroutine != null) StopCoroutine(cameraMoveCoroutine);

        if (smoothCameraMove)
        {
            cameraMoveCoroutine = StartCoroutine(AnimateCamera(targetPos, targetRot));
        }
        else
        {
            mainCamera.transform.position = targetPos;
            mainCamera.transform.rotation = targetRot;
        }
    }

    /// <summary>
    /// カメラを元の視点位置へ復帰
    /// </summary>
    private void ReturnCameraToOriginalPosition()
    {
        if (mainCamera == null) return;

        if (cameraMoveCoroutine != null) StopCoroutine(cameraMoveCoroutine);

        if (smoothCameraMove)
        {
            isReturningCamera = true;
            cameraMoveCoroutine = StartCoroutine(ReturnCameraRoutine());
        }
        else
        {
            mainCamera.transform.localPosition = savedCameraLocalPos;
            mainCamera.transform.localRotation = savedCameraLocalRot;
        }
    }

    /// <summary>
    /// プレイヤーから見た元の位置へカメラを戻し、戻り切ってからプレイヤーを動けるようにする
    /// </summary>
    private IEnumerator ReturnCameraRoutine()
    {
        Transform cam = mainCamera.transform;
        Vector3 startLocalPos = cam.localPosition;
        Quaternion startLocalRot = cam.localRotation;
        float t = 0f;

        while (t < 1.0f)
        {
            t += Time.deltaTime * cameraMoveSpeed;
            cam.localPosition = Vector3.Lerp(startLocalPos, savedCameraLocalPos, t);
            cam.localRotation = Quaternion.Slerp(startLocalRot, savedCameraLocalRot, t);
            yield return null;
        }
        cam.localPosition = savedCameraLocalPos;
        cam.localRotation = savedCameraLocalRot;

        isReturningCamera = false;
        SetPlayerControlsActive(true);
    }

    /// <summary>
    /// 振り向くときのSEを鳴らす
    /// </summary>
    private void PlayTurnSE(AudioClip clip)
    {
        if (clip == null) return;

        // SE用のAudioSourceがなければ用意する（距離で音量が変わらない2Dにする）
        if (turnSESource == null)
        {
            turnSESource = gameObject.AddComponent<AudioSource>();
            turnSESource.playOnAwake = false;
            turnSESource.spatialBlend = 0f;
        }
        turnSESource.PlayOneShot(clip, turnSEVolume);
    }

    /// <summary>
    /// カメラの位置・回転をスムーズに補間移動するコルーチン
    /// </summary>
    private IEnumerator AnimateCamera(Vector3 targetPos, Quaternion targetRot)
    {
        if (mainCamera == null) yield break;

        float t = 0f;
        Vector3 startPos = mainCamera.transform.position;
        Quaternion startRot = mainCamera.transform.rotation;

        while (t < 1.0f)
        {
            t += Time.deltaTime * cameraMoveSpeed;
            mainCamera.transform.position = Vector3.Lerp(startPos, targetPos, t);
            mainCamera.transform.rotation = Quaternion.Slerp(startRot, targetRot, t);
            yield return null;
        }

        mainCamera.transform.position = targetPos;
        mainCamera.transform.rotation = targetRot;
    }

    /// <summary>
    /// プレイヤーコントロールの一括切り替え
    /// </summary>
    private void SetPlayerControlsActive(bool isActive)
    {
        // カメラを戻している途中は、戻り切るまで動けるようにしない
        if (isActive && isReturningCamera) return;

        if (playerMoveScript != null) playerMoveScript.enabled = isActive;
        if (mouseLookScript != null) mouseLookScript.enabled = isActive;
        if (playerLookScript != null) playerLookScript.enabled = isActive;
    }

    private void Update()
    {
        // 1. Enterキー押下で「購入・買い取り決定＆お宝回収＆お客さん帰宅」処理
        // 2. 右クリックまたはESCでキャンセル/鑑定終了
        //図鑑が開いている間は、鑑定を終えない（交渉に進まない）
        //チュートリアルの鑑定ミッションが終わるまでは、交渉に進まない
        if (isInspecting && !TreasureBookUI.IsBookOpenNow && Input.GetMouseButtonDown(1) && Time.frameCount != inspectionStartFrame
            && !TutorialManager.IsNegotiationLocked)
        {
            EndInspection();

            // チュートリアル：右クリックで鑑定から交渉に進んだ
            TutorialManager.Complete("money_go");
        }

        //図鑑が開いている間は、会話キーを受け付けない
        if (isInspecting && !TreasureBookUI.IsBookOpenNow && Input.GetKeyDown(talkKey))
        {
            OnTalkKeyPressed();
        }

        // ESCの設定画面を閉じるとカーソルが固定されるので、鑑定中は出し直す
        if (isInspecting && Time.timeScale > 0f && Cursor.lockState != CursorLockMode.None)
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }
    }

    /// <summary>
    /// ItemDataのテキスト情報をレガシーUI Textに反映
    /// </summary>
    private void UpdateInspectionUI(ItemData itemData)
    {
        if (itemData == null) return;

        currentItemData = itemData;

        if (itemDescriptionText != null) itemDescriptionText.text = itemData.itemDescription;
        if (itemCustomerDescriptionText != null) itemCustomerDescriptionText.text = itemData.itemCustomerDescription;
        if (appraisalMission1Text != null) appraisalMission1Text.text = itemData.appraisalMission1;
        if (appraisalMission2Text != null) appraisalMission2Text.text = itemData.appraisalMission2;

        if (itemNameText != null) itemNameText.text = itemData.itemName.ToString();
        fullTalkText = itemData.itemCustomerDescription;
        // 吹き出しはキーを押すまで閉じておく
        HideSpeechBubbleImmediately();

        if (highestPriceText != null) highestPriceText.text = itemData.highestPrice.ToString("N0") + "$";
        if (damagedPriceText != null) damagedPriceText.text = itemData.damagedPrice.ToString("N0") + "$";
        if (customerDescriptionPriceText != null) customerDescriptionPriceText.text = itemData.customerDescriptionPrice.ToString("N0") + "$";
        if (mission1PriceText != null) mission1PriceText.text = itemData.isCustomerDescriptionPrice1.ToString("N0") + "$";
        if (mission2PriceText != null) mission2PriceText.text = itemData.isCustomerDescriptionPrice2.ToString("N0") + "$";

        if (damagedCircleMark != null) damagedCircleMark.SetActive(false);
        if (customerDescriptionCircleMark != null) customerDescriptionCircleMark.SetActive(false);
        if (mission1CircleMark != null) mission1CircleMark.SetActive(false);
        if (mission2CircleMark != null) mission2CircleMark.SetActive(false);

        CalculateTotalPrice();
    }

    /// <summary>
    /// お宝の本当の状態と、プレイヤーが付けたチェックを記録する
    /// </summary>
    private void SaveAppraisalRecord()
    {
        if (currentItemData == null)
        {
            pendingRecord = null;
            return;
        }

        pendingRecord = new PurchasedItem
        {
            itemName = currentItemData.itemName,
            highestPrice = currentItemData.highestPrice,

            isDamaged = currentItemData.isDamaged,
            isDescriptionWrong = currentItemData.isDescriptionWrong,
            isAppraisalMission1 = currentItemData.isAppraisalMission1,
            isAppraisalMission2 = currentItemData.isAppraisalMission2,
            mission1Name = currentItemData.resultMission1Name ?? "",
            mission2Name = currentItemData.resultMission2Name ?? "",

            checkedDamaged = damagedCircleMark != null && damagedCircleMark.activeSelf,
            checkedDescriptionWrong = customerDescriptionCircleMark != null && customerDescriptionCircleMark.activeSelf,
            checkedMission1 = mission1CircleMark != null && mission1CircleMark.activeSelf,
            checkedMission2 = mission2CircleMark != null && mission2CircleMark.activeSelf,
        };
    }

    /// <summary>
    /// 鑑定台のお宝に、フラグどおりの傷やミッションの見た目を出す
    /// </summary>
    private void ShowTreasureVisuals(GameObject item)
    {
        if (item == null) return;

        ItemData data = item.GetComponent<ItemData>();
        if (data == null) data = item.GetComponentInChildren<ItemData>();
        if (data == null) return;

        if (data.damagedVisual != null) data.damagedVisual.SetActive(data.isDamaged);
        if (data.mission1Visual != null) data.mission1Visual.SetActive(data.isAppraisalMission1);
        if (data.mission2Visual != null) data.mission2Visual.SetActive(data.isAppraisalMission2);
    }

    /// <summary>
    /// 交渉をやめて、同じお宝の鑑定に戻る（付けたチェックはそのまま残す）
    /// </summary>
    public void ReturnToInspection()
    {
        if (isInspecting || lastInspectedTarget == null) return;

        PurchasedItem checks = pendingRecord;

        isReturningToInspection = true;
        StartInspection(lastInspectedTarget);
        isReturningToInspection = false;

        if (checks != null)
        {
            if (damagedCircleMark != null) damagedCircleMark.SetActive(checks.checkedDamaged);
            if (customerDescriptionCircleMark != null) customerDescriptionCircleMark.SetActive(checks.checkedDescriptionWrong);
            if (mission1CircleMark != null) mission1CircleMark.SetActive(checks.checkedMission1);
            if (mission2CircleMark != null) mission2CircleMark.SetActive(checks.checkedMission2);
            CalculateTotalPrice();
        }
    }

    /// <summary>
    /// 記録した鑑定結果を受け取る（受け取ったら記録は空にする）
    /// </summary>
    public PurchasedItem TakeAppraisalRecord()
    {
        PurchasedItem record = pendingRecord;
        pendingRecord = null;
        lastInspectedTarget = null;
        return record;
    }

    /// <summary>
    /// 鑑定UIテキストのクリア
    /// </summary>
    private void ClearInspectionUI()
    {
        currentItemData = null;

        if (itemDescriptionText != null) itemDescriptionText.text = string.Empty;
        if (itemCustomerDescriptionText != null) itemCustomerDescriptionText.text = string.Empty;
        if (appraisalMission1Text != null) appraisalMission1Text.text = string.Empty;
        if (appraisalMission2Text != null) appraisalMission2Text.text = string.Empty;

        if (itemNameText != null) itemNameText.text = string.Empty;
        fullTalkText = "";
        HideSpeechBubbleImmediately();

        if (highestPriceText != null) highestPriceText.text = string.Empty;
        if (damagedPriceText != null) damagedPriceText.text = string.Empty;
        if (customerDescriptionPriceText != null) customerDescriptionPriceText.text = string.Empty;
        if (mission1PriceText != null) mission1PriceText.text = string.Empty;
        if (mission2PriceText != null) mission2PriceText.text = string.Empty;
        if (finalPriceText != null) finalPriceText.text = string.Empty;

        if (damagedCircleMark != null) damagedCircleMark.SetActive(false);
        if (customerDescriptionCircleMark != null) customerDescriptionCircleMark.SetActive(false);
        if (mission1CircleMark != null) mission1CircleMark.SetActive(false);
        if (mission2CircleMark != null) mission2CircleMark.SetActive(false);
    }

    /// <summary>
    /// ボタンのイベント設定
    /// </summary>
    private void SetupButtonListeners()
    {
        if (damagedButton != null)
        {
            damagedButton.onClick.AddListener(() =>
            {
                if (damagedCircleMark != null) damagedCircleMark.SetActive(!damagedCircleMark.activeSelf);
                // チュートリアル：どれかにチェックを付けた
                if (damagedCircleMark != null && damagedCircleMark.activeSelf) TutorialManager.Complete("check");
                CalculateTotalPrice();
            });
        }
        if (customerDescriptionButton != null)
        {
            customerDescriptionButton.onClick.AddListener(() =>
            {
                if (customerDescriptionCircleMark != null) customerDescriptionCircleMark.SetActive(!customerDescriptionCircleMark.activeSelf);
                // チュートリアル：どれかにチェックを付けた
                if (customerDescriptionCircleMark != null && customerDescriptionCircleMark.activeSelf) TutorialManager.Complete("check");
                CalculateTotalPrice();
            });
        }
        if (mission1Button != null)
        {
            mission1Button.onClick.AddListener(() =>
            {
                if (mission1CircleMark != null) mission1CircleMark.SetActive(!mission1CircleMark.activeSelf);
                // チュートリアル：どれかにチェックを付けた
                if (mission1CircleMark != null && mission1CircleMark.activeSelf) TutorialManager.Complete("check");
                CalculateTotalPrice();
            });
        }
        if (mission2Button != null)
        {
            mission2Button.onClick.AddListener(() =>
            {
                if (mission2CircleMark != null) mission2CircleMark.SetActive(!mission2CircleMark.activeSelf);
                // チュートリアル：どれかにチェックを付けた
                if (mission2CircleMark != null && mission2CircleMark.activeSelf) TutorialManager.Complete("check");
                CalculateTotalPrice();
            });
        }
    }

    /// <summary>
    /// 吹き出しの元の位置を覚えて、閉じた状態にしておく
    /// </summary>
    private void SetupSpeechBubble()
    {
        if (speechBubble == null) return;

        bubbleRect = speechBubble.GetComponent<RectTransform>();
        if (bubbleRect != null) bubbleBasePos = bubbleRect.anchoredPosition;

        bubbleGroup = speechBubble.GetComponent<CanvasGroup>();
        if (bubbleGroup == null) bubbleGroup = speechBubble.AddComponent<CanvasGroup>();

        HideSpeechBubbleImmediately();
    }

    /// <summary>
    /// 話のキーを押したときの処理（出ている途中や戻っている途中は受け付けない）
    /// </summary>
    private void OnTalkKeyPressed()
    {
        if (speechBubble == null) return;

        if (bubbleState == BubbleState.Hidden)
        {
            if (bubbleCoroutine != null) StopCoroutine(bubbleCoroutine);
            bubbleCoroutine = StartCoroutine(OpenSpeechBubble());

            // チュートリアル：Qキーでお客さんの話を聞いた
            TutorialManager.Complete("Customer_Q");
        }
        else if (bubbleState == BubbleState.Shown)
        {
            if (bubbleCoroutine != null) StopCoroutine(bubbleCoroutine);
            bubbleCoroutine = StartCoroutine(CloseSpeechBubble());
        }
    }

    /// <summary>
    /// 吹き出しをスライドで出して、1文字ずつ文字を流す
    /// </summary>
    private IEnumerator OpenSpeechBubble()
    {
        bubbleState = BubbleState.Opening;
        speechBubble.SetActive(true);
        if (speechBubbleText != null) speechBubbleText.text = "";

        yield return SlideSpeechBubble(0f, 1f);

        string text = fullTalkText ?? "";
        int spokenCount = 0;
        for (int i = 1; i <= text.Length; i++)
        {
            if (speechBubbleText != null) speechBubbleText.text = text.Substring(0, i);

            // 空白や記号では鳴らさない
            char c = text[i - 1];
            if (!char.IsWhiteSpace(c) && !char.IsPunctuation(c))
            {
                if (spokenCount % Mathf.Max(1, talkSEEveryChars) == 0) PlayTalkSE();
                spokenCount++;
            }
            yield return new WaitForSecondsRealtime(charInterval);
        }

        bubbleState = BubbleState.Shown;
        bubbleCoroutine = null;
    }

    /// <summary>
    /// 吹き出しをスライドで戻して、戻り切ったら文字を消す
    /// </summary>
    private IEnumerator CloseSpeechBubble()
    {
        bubbleState = BubbleState.Closing;

        yield return SlideSpeechBubble(1f, 0f);

        HideSpeechBubbleImmediately();
        bubbleCoroutine = null;
    }

    /// <summary>
    /// 吹き出しの位置と透明度を動かす（0で閉じた位置、1で出た位置）
    /// </summary>
    private IEnumerator SlideSpeechBubble(float from, float to)
    {
        float t = 0f;
        while (t < 1f)
        {
            t += Time.unscaledDeltaTime / Mathf.Max(0.01f, bubbleSlideDuration);
            // 最後がゆっくりになる動き
            float k = Mathf.Clamp01(t);
            k = 1f - (1f - k) * (1f - k);
            ApplyBubbleProgress(Mathf.Lerp(from, to, k));
            yield return null;
        }
        ApplyBubbleProgress(to);
    }

    private void ApplyBubbleProgress(float p)
    {
        if (bubbleRect != null) bubbleRect.anchoredPosition = bubbleBasePos + bubbleSlideOffset * (1f - p);
        if (bubbleGroup != null) bubbleGroup.alpha = p;
    }

    /// <summary>
    /// 吹き出しをすぐに閉じて、文字をリセットする
    /// </summary>
    private void HideSpeechBubbleImmediately()
    {
        if (bubbleCoroutine != null)
        {
            StopCoroutine(bubbleCoroutine);
            bubbleCoroutine = null;
        }
        bubbleState = BubbleState.Hidden;

        if (speechBubbleText != null) speechBubbleText.text = string.Empty;
        ApplyBubbleProgress(0f);
        if (speechBubble != null) speechBubble.SetActive(false);
    }

    /// <summary>
    /// 喋っている感じのSEを鳴らす（毎回少し高さを変える）
    /// </summary>
    private void PlayTalkSE()
    {
        if (talkSE == null) return;

        if (talkSESource == null)
        {
            talkSESource = gameObject.AddComponent<AudioSource>();
            talkSESource.playOnAwake = false;
            talkSESource.spatialBlend = 0f;
        }
        talkSESource.pitch = 1f + UnityEngine.Random.Range(-talkSEPitchRange, talkSEPitchRange);
        talkSESource.PlayOneShot(talkSE, talkSEVolume);
    }

    /// <summary>
    /// 予測買取価格の自動計算およびUI反映
    /// </summary>
    public void CalculateTotalPrice()
    {
        if (currentItemData == null) return;

        float total = currentItemData.highestPrice;

        bool isDamagedChecked = damagedCircleMark != null && damagedCircleMark.activeSelf;
        bool isCustomerDescChecked = customerDescriptionCircleMark != null && customerDescriptionCircleMark.activeSelf;
        bool isMission1Checked = mission1CircleMark != null && mission1CircleMark.activeSelf;
        bool isMission2Checked = mission2CircleMark != null && mission2CircleMark.activeSelf;

        if (isDamagedChecked) total += currentItemData.damagedPrice;
        if (isCustomerDescChecked) total += currentItemData.customerDescriptionPrice;
        if (isMission1Checked) total += currentItemData.isCustomerDescriptionPrice1;
        if (isMission2Checked) total += currentItemData.isCustomerDescriptionPrice2;

        currentCalculatedPrice = total;

        if (finalPriceText != null)
        {
            finalPriceText.text = total.ToString("N0") + "$";
        }
    }
}