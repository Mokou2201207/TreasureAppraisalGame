using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

/// <summary>
/// チュートリアルのチェック項目 1つ分
/// </summary>
[System.Serializable]
public class TutorialTask
{
    [Tooltip("完了の合図の名前。できたところで TutorialManager.Complete(\"この名前\"); を呼ぶ")]
    public string id;

    [Tooltip("チェック項目に出す文字")]
    public string label;

    [Tooltip("光らせる物（壁の向こうからも透けて見える）")]
    public List<GameObject> targets = new List<GameObject>();

    [Tooltip("光らせる物の近くに出す文字（空なら出さない）")]
    public string hint;
}

/// <summary>
/// 手順を出す前に待つこと（待っている間はチュートリアルの画面を隠す）
/// </summary>
public enum TutorialWait
{
    None,           // すぐに出す
    RepaymentDay,   // 返済日になったら出す
}

/// <summary>
/// チュートリアルの手順 1つ分（タイトル・写真・チェック項目）
/// </summary>
[System.Serializable]
public class TutorialStep
{
    // 一番上の文字の欄が、Inspector の一覧の名前になる（要素1 → タイトル）
    [Tooltip("上の帯に出すタイトル")]
    public string title;

    [Tooltip("この手順を出す前に待つこと。待っている間は、チュートリアルの画面を隠す")]
    public TutorialWait waitUntil = TutorialWait.None;

    [Tooltip("この手順の間は、看板（Open/Close）を操作できないようにする")]
    public bool lockSign = false;

    [Tooltip("出してから何秒で画面を隠すか（0 なら隠さない）。チェックが付いたら、また出す")]
    public float hideAfterSeconds = 0f;


    [Tooltip("写真（空なら写真を隠す）")]
    public Sprite photo;

    [Tooltip("チェック項目。全部できたら次の手順へ進む")]
    public List<TutorialTask> tasks = new List<TutorialTask>();
}

/// <summary>
/// チュートリアルを進める
/// ・手順は Inspector の Steps に並べる
/// ・できたところで TutorialManager.Complete("合図の名前"); を1行呼ぶだけでチェックが付く
/// ・まだの項目の物を、壁の向こうからも見えるアウトラインで光らせる
/// </summary>
public class TutorialManager : MonoBehaviour
{
    public static TutorialManager Instance { get; private set; }

    [Header("ゲーム開始時にチュートリアルを始めるか")]
    [SerializeField] private bool playOnStart = true;

    [Header("UI")]
    [Tooltip("チュートリアルの画面全体（終わったら隠す）")]
    [SerializeField] private GameObject panelRoot;
    [Tooltip("上の帯のタイトル")]
    [SerializeField] private Text titleText;
    [Tooltip("写真")]
    [SerializeField] private Image photoImage;
    [Tooltip("チェック項目1行分のプレハブ（Mission_List）")]
    [SerializeField] private TutorialRow rowPrefab;
    [Tooltip("チェック項目を並べる親（Vertical Layout Group を付けた物）")]
    [SerializeField] private Transform listParent;

    [Header("物の近くに出す文字（任意）")]
    [SerializeField] private RectTransform hintRoot;
    [SerializeField] private Text hintText;
    [Tooltip("物のてっぺんから、どれだけ上に出すか（m）")]
    [SerializeField] private float hintHeight = 0.3f;

    [Header("アウトライン（壁の向こうからも見える）")]
    [SerializeField] private Color outlineColor = new Color(1f, 0.85f, 0.2f);
    [SerializeField] private float outlineWidth = 6f;

    [Header("手順が1つできたときの効果音")]
    [Tooltip("空なら、このオブジェクトに 2D の AudioSource を自動で付ける")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip stepClearSE;
    [Tooltip("チェックマークが付いたときの効果音")]
    [SerializeField] private AudioClip checkSE;

    [Header("項目が全部できてから、次の手順に進むまでの時間（秒）")]
    [SerializeField] private float nextStepDelay = 1f;

    [Header("ここに並べた項目が全部できるまで、鑑定から交渉に進めない")]
    [SerializeField] private List<string> negotiationLockIds = new List<string> { "treasure_Get", "treasure_direction", "Customer_Q", "check" };

    [Header("手順（上から順に進む）")]
    [SerializeField] private List<TutorialStep> steps = new List<TutorialStep>();

    [Header("全部終わったときに呼ばれる")]
    public UnityEvent onFinished;

    // 今チュートリアルで光らせている物（KeyHintUI がアウトラインを消さないようにする）
    private static readonly HashSet<GameObject> highlighted = new HashSet<GameObject>();
    public static bool IsHighlighted(GameObject go) { return go != null && highlighted.Contains(go); }

    // 今の手順で、看板を操作できないようにしているか（OpenSignSwitch が見る）
    public static bool IsSignLocked =>
        Instance != null && IsRunning && Instance.CurrentStep != null && Instance.CurrentStep.lockSign;

    // チュートリアル中かどうか
    public static bool IsRunning => Instance != null && Instance.currentIndex >= 0 && Instance.currentIndex < Instance.steps.Count;

    private readonly HashSet<string> doneIds = new HashSet<string>();
    // 一度でもできた合図（古いチェックを消しても、こちらは消さない）
    // 「まだやっていないか」（IsPending・交渉のロック）は、こちらで見る
    private readonly HashSet<string> everDoneIds = new HashSet<string>();
    // それぞれの合図が、何番目の手順のときにできたか（古いチェックを消すため）
    private readonly Dictionary<string, int> doneAtStep = new Dictionary<string, int>();
    private readonly List<TutorialRow> rows = new List<TutorialRow>();
    private readonly List<Outline> outlines = new List<Outline>();
    private int currentIndex = -1;
    private bool advancing;

    // 次の手順を出すのを待っている間は true（画面は隠れている）
    private bool waiting;

    // 画面だけを隠している間は true（チュートリアルの処理は動き続ける）
    private bool panelHidden;
    private Coroutine hideRoutine;

    private void Awake()
    {
        Instance = this;
        if (audioSource == null)
        {
            audioSource = gameObject.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;   // 2D（距離で小さくならない）
        }
        if (hintRoot != null) hintRoot.gameObject.SetActive(false);
        if (!playOnStart && panelRoot != null) panelRoot.SetActive(false);
    }

    private void Start()
    {
        if (playOnStart) StartTutorial();
    }

    private void OnDestroy()
    {
        ClearHighlight();
        if (Instance == this) Instance = null;
    }

    /// <summary>
    /// 最初からチュートリアルを始める
    /// </summary>
    public void StartTutorial()
    {
        StopAllCoroutines();
        advancing = false;
        waiting = false;
        hideRoutine = null;
        doneIds.Clear();
        everDoneIds.Clear();
        doneAtStep.Clear();
        currentIndex = -1;
        NextStep();
    }

    /// <summary>
    /// 「できた」を知らせる（どのスクリプトからでも1行で呼べる）
    /// 例：TutorialManager.Complete("Shop_Open");
    /// </summary>
    public static void Complete(string id)
    {
        if (Instance != null) Instance.CompleteTask(id);
    }

    /// <summary>
    /// 今やっている（チェックがまだの一番上の）項目かどうか
    /// </summary>
    public static bool IsCurrentTask(string id)
    {
        if (Instance == null) return false;
        TutorialTask task = Instance.CurrentTask;
        return task != null && task.id == id;
    }

    /// <summary>
    /// 交渉に進めない間は true（チュートリアル中で、Negotiation Lock Ids の項目がまだのとき）
    /// </summary>
    public static bool IsNegotiationLocked
    {
        get
        {
            if (Instance == null || !IsRunning) return false;
            foreach (string id in Instance.negotiationLockIds)
            {
                if (!string.IsNullOrEmpty(id) && !Instance.everDoneIds.Contains(id)) return true;
            }
            return false;
        }
    }

    /// <summary>
    /// 今表示している手順の中の項目かどうか（チェック済みも含む）
    /// </summary>
    public static bool IsInCurrentStep(string id)
    {
        if (Instance == null) return false;
        TutorialStep step = Instance.CurrentStep;
        if (step == null) return false;
        foreach (TutorialTask task in step.tasks) if (task.id == id) return true;
        return false;
    }

    /// <summary>
    /// まだできていない項目かどうか（チュートリアルが終わっていたら false）
    /// </summary>
    public static bool IsPending(string id)
    {
        return Instance != null && IsRunning && !Instance.everDoneIds.Contains(id);
    }

    /// <summary>
    /// 光らせる物を、ゲーム中に入れかえる（お客さんのように毎回ちがう物に使う）
    /// </summary>
    public static void SetTarget(string id, GameObject target)
    {
        if (Instance == null) return;
        foreach (TutorialStep step in Instance.steps)
        {
            foreach (TutorialTask task in step.tasks)
            {
                if (task.id != id) continue;
                task.targets.Clear();
                if (target != null) task.targets.Add(target);
            }
        }
        if (IsCurrentTask(id)) Instance.RefreshHighlight();
    }

    public void CompleteTask(string id)
    {
        if (string.IsNullOrEmpty(id)) return;
        everDoneIds.Add(id);
        if (!doneIds.Add(id)) return;   // もうできている
        doneAtStep[id] = currentIndex;

        TutorialStep step = CurrentStep;
        if (step == null) return;       // 先にやっておいた分は覚えておき、その手順が来たらチェック済みにする

        for (int i = 0; i < step.tasks.Count && i < rows.Count; i++)
        {
            if (step.tasks[i].id == id && rows[i] != null) rows[i].SetDone(true, true);
        }

        // チェックが付いた音（手順が全部できたときは、クリアの音だけ鳴らす）
        bool checkedNow = false;
        foreach (TutorialTask task in step.tasks) if (task.id == id) checkedNow = true;
        if (checkedNow && !IsStepDone(step) && audioSource != null && checkSE != null) audioSource.PlayOneShot(checkSE);

        RefreshHighlight();

        // 隠していた画面は、チェックが付いたらまた出す
        if (panelHidden) SetPanelHidden(false);

        if (IsStepDone(step) && !advancing)
        {
            // 手順クリアの音
            if (audioSource != null && stepClearSE != null) audioSource.PlayOneShot(stepClearSE);
            StartCoroutine(GoNext());
        }
    }

    private TutorialStep CurrentStep =>
        !waiting && currentIndex >= 0 && currentIndex < steps.Count ? steps[currentIndex] : null;

    // 待つ条件がそろったか
    private bool IsWaitOver(TutorialWait wait)
    {
        switch (wait)
        {
            case TutorialWait.RepaymentDay:
                return DayManager.Instance != null && DayManager.Instance.IsRepaymentDay;
            default:
                return true;
        }
    }

    private void Update()
    {
        // 待っている手順の条件がそろったら、画面を出す
        if (!waiting || currentIndex < 0 || currentIndex >= steps.Count) return;
        if (!IsWaitOver(steps[currentIndex].waitUntil)) return;

        waiting = false;
        ShowStep(steps[currentIndex]);
        if (IsStepDone(steps[currentIndex])) StartCoroutine(GoNext());
    }

    // 今の手順で、まだできていない最初の項目
    private TutorialTask CurrentTask
    {
        get
        {
            TutorialStep step = CurrentStep;
            if (step == null) return null;
            foreach (TutorialTask task in step.tasks)
            {
                if (!doneIds.Contains(task.id)) return task;
            }
            return null;
        }
    }

    private bool IsStepDone(TutorialStep step)
    {
        foreach (TutorialTask task in step.tasks)
        {
            if (!doneIds.Contains(task.id)) return false;
        }
        return true;
    }

    private IEnumerator GoNext()
    {
        advancing = true;
        yield return new WaitForSecondsRealtime(nextStepDelay);
        advancing = false;
        NextStep();
    }

    /// <summary>
    /// この手順の番号より前にできた合図を、できていないことにする
    /// </summary>
    private void ClearOldDone(int keepFromStep)
    {
        if (currentIndex < 0 || currentIndex >= steps.Count) return;

        foreach (TutorialTask task in steps[currentIndex].tasks)
        {
            string id = task.id;
            if (string.IsNullOrEmpty(id)) continue;
            if (!doneAtStep.TryGetValue(id, out int doneStep)) continue;
            if (doneStep >= keepFromStep) continue;          // すぐ前の手順のあいだにやった分は残す
            if (!UsedInEarlierStep(id, currentIndex)) continue;   // この手順で初めて出てくる合図は残す

            doneIds.Remove(id);
            doneAtStep.Remove(id);
        }
    }

    /// <summary>
    /// この合図が、前の手順のチェック項目にも入っているか
    /// </summary>
    private bool UsedInEarlierStep(string id, int stepIndex)
    {
        for (int i = 0; i < stepIndex && i < steps.Count; i++)
        {
            foreach (TutorialTask task in steps[i].tasks)
            {
                if (task.id == id) return true;
            }
        }
        return false;
    }

    private void NextStep()
    {
        ClearHighlight();
        currentIndex++;

        // 前の手順でも使った合図（get_money など）は、古いチェックを消す（もう一度やらないとチェックが付かない）
        // ・すぐ前の手順のあいだに先にやっておいた分は、そのまま残す
        // ・この手順で初めて出てくる合図（time_finish など）は、前にできていてもそのまま残す
        ClearOldDone(currentIndex - 1);

        if (currentIndex >= steps.Count)
        {
            Finish();
            return;
        }

        // 待つ条件があるときは、そろうまで画面を隠しておく
        if (!IsWaitOver(steps[currentIndex].waitUntil))
        {
            waiting = true;
            if (panelRoot != null) panelRoot.SetActive(false);
            if (hintRoot != null) hintRoot.gameObject.SetActive(false);
            return;
        }

        ShowStep(steps[currentIndex]);
        if (IsStepDone(steps[currentIndex])) StartCoroutine(GoNext());
    }

    private void ShowStep(TutorialStep step)
    {
        if (hideRoutine != null) StopCoroutine(hideRoutine);
        hideRoutine = null;
        SetPanelHidden(false);

        // しばらくしたら画面を隠す手順（ずっと出ていると邪魔なもの）
        if (step.hideAfterSeconds > 0f) hideRoutine = StartCoroutine(HideLater(step.hideAfterSeconds));

        if (titleText != null) titleText.text = step.title;

        if (photoImage != null)
        {
            photoImage.gameObject.SetActive(step.photo != null);
            photoImage.sprite = step.photo;
        }

        // チェック項目を作り直す
        if (listParent != null)
        {
            foreach (Transform child in listParent) Destroy(child.gameObject);
        }
        rows.Clear();

        if (rowPrefab != null && listParent != null)
        {
            foreach (TutorialTask task in step.tasks)
            {
                TutorialRow row = Instantiate(rowPrefab, listParent);
                row.gameObject.SetActive(true);
                row.Setup(task.label, doneIds.Contains(task.id));
                rows.Add(row);
            }
        }

        RefreshHighlight();
    }

    private IEnumerator HideLater(float seconds)
    {
        yield return new WaitForSecondsRealtime(seconds);
        hideRoutine = null;
        SetPanelHidden(true);
    }

    // 画面とヒントだけを隠す・出す（アウトラインやチェックの処理はそのまま動く）
    private void SetPanelHidden(bool hidden)
    {
        panelHidden = hidden;
        if (panelRoot != null)
        {
            if (hidden) panelRoot.SetActive(false);
            else ActivateWithParents(panelRoot.transform);   // Hierarchy で親ごと非表示にしてあっても出す
        }
        if (hidden && hintRoot != null) hintRoot.gameObject.SetActive(false);
    }

    // 自分と、その上の親のチェックを全部入れる（Canvas まで）
    private static void ActivateWithParents(Transform t)
    {
        while (t != null)
        {
            if (!t.gameObject.activeSelf) t.gameObject.SetActive(true);
            if (t.GetComponent<Canvas>() != null) break;
            t = t.parent;
        }
    }

    private void Finish()
    {
        ClearHighlight();
        if (hintRoot != null) hintRoot.gameObject.SetActive(false);
        if (panelRoot != null) panelRoot.SetActive(false);
        onFinished?.Invoke();
    }

    // まだの項目の物だけを光らせる
    private void RefreshHighlight()
    {
        ClearHighlight();

        TutorialTask task = CurrentTask;
        if (task != null)
        {
            foreach (GameObject target in task.targets) Highlight(target);
        }

        if (hintText != null) hintText.text = task != null ? task.hint : "";
    }

    private void Highlight(GameObject go)
    {
        if (go == null) return;
        highlighted.Add(go);

        if (!CanOutline(go))
        {
            if (go.GetComponentsInChildren<MeshFilter>(true).Length == 0 &&
                go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length == 0) return;   // 板の絵などは光らせない
            Debug.LogWarning("[Tutorial] " + go.name + " はモデルの Read/Write がオフなので、アウトラインを付けられません");
            return;
        }

        Outline outline = go.GetComponent<Outline>();
        if (outline == null) outline = go.AddComponent<Outline>();
        outline.OutlineMode = Outline.Mode.OutlineAll;   // 壁の向こうからも透けて見える
        outline.OutlineColor = outlineColor;
        outline.OutlineWidth = outlineWidth;
        outline.enabled = true;
        outlines.Add(outline);
    }

    private void ClearHighlight()
    {
        foreach (Outline outline in outlines)
        {
            if (outline != null) outline.enabled = false;
        }
        outlines.Clear();
        highlighted.Clear();
    }

    // 形のデータが読めないモデルに Outline を付けるとエラーで止まるので調べる
    private bool CanOutline(GameObject go)
    {
        if (go.GetComponentsInChildren<MeshFilter>(true).Length == 0 &&
            go.GetComponentsInChildren<SkinnedMeshRenderer>(true).Length == 0) return false;

        foreach (MeshFilter mf in go.GetComponentsInChildren<MeshFilter>(true))
        {
            if (mf.sharedMesh != null && !mf.sharedMesh.isReadable) return false;
        }
        foreach (SkinnedMeshRenderer smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
        {
            if (smr.sharedMesh != null && !smr.sharedMesh.isReadable) return false;
        }
        return true;
    }

    // 物の近くに文字を出す（画面の外・カメラの後ろなら隠す）
    private void LateUpdate()
    {
        if (hintRoot == null) return;
        if (panelHidden) { hintRoot.gameObject.SetActive(false); return; }

        TutorialTask task = CurrentTask;
        GameObject target = task != null && task.targets.Count > 0 ? task.targets[0] : null;
        Camera cam = Camera.main;

        if (target == null || cam == null || string.IsNullOrEmpty(task.hint))
        {
            hintRoot.gameObject.SetActive(false);
            return;
        }

        Vector3 top = target.transform.position;
        Renderer[] renderers = target.GetComponentsInChildren<Renderer>();
        if (renderers.Length > 0)
        {
            Bounds b = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            top = new Vector3(b.center.x, b.max.y, b.center.z);
        }

        Vector3 screen = cam.WorldToScreenPoint(top + Vector3.up * hintHeight);
        if (screen.z <= 0f)
        {
            hintRoot.gameObject.SetActive(false);
            return;
        }

        if (!hintRoot.gameObject.activeInHierarchy) ActivateWithParents(hintRoot);
        RectTransform parent = hintRoot.parent as RectTransform;
        Canvas canvas = hintRoot.GetComponentInParent<Canvas>();
        Camera uiCam = canvas != null && canvas.renderMode != RenderMode.ScreenSpaceOverlay ? canvas.worldCamera : null;

        if (parent != null && RectTransformUtility.ScreenPointToLocalPointInRectangle(parent, screen, uiCam, out Vector2 local))
        {
            hintRoot.localPosition = local;
        }
    }
}
