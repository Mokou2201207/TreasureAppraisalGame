using UnityEngine;

/// <summary>
/// プレイヤーがこのコライダーの中に入ったら、チュートリアルの項目をクリアにする
/// （床の輪など。コライダーは Is Trigger をオン）
/// </summary>
public class TutorialTrigger : MonoBehaviour
{
    [Header("クリアにする項目の ID")]
    [SerializeField] private string taskId = "table_position";

    [Header("その項目の手順を表示している間だけ、入ったらクリアにする")]
    [SerializeField] private bool onlyWhileCurrent = true;

    [Header("その項目の手順を表示している間だけ、見た目（輪）を出す")]
    [SerializeField] private bool showOnlyWhileCurrent = true;

    private Collider area;
    private Renderer[] renderers;
    private Transform player;

    private void Awake()
    {
        area = GetComponent<Collider>();
        if (area == null) area = GetComponentInChildren<Collider>();
        renderers = GetComponentsInChildren<Renderer>(true);
    }

    private void Update()
    {
        bool inStep = TutorialManager.IsInCurrentStep(taskId);
        bool pending = TutorialManager.IsPending(taskId);

        // 輪は、その手順の間だけ出す（クリアしたら消す）
        if (showOnlyWhileCurrent)
        {
            bool show = inStep && pending;
            foreach (Renderer r in renderers) if (r != null) r.enabled = show;
        }

        if (!pending) return;
        if (onlyWhileCurrent && !inStep) return;

        if (player == null)
        {
            PlayerMove pm = FindObjectOfType<PlayerMove>();
            if (pm != null) player = pm.transform;
        }
        if (player == null || area == null) return;

        // プレイヤーが中にいるか（高さは見ずに、床の上の位置で判断する）
        Vector3 p = player.position;
        p.y = area.bounds.center.y;
        if ((area.ClosestPoint(p) - p).sqrMagnitude < 0.0001f)
        {
            TutorialManager.Complete(taskId);
        }
    }
}
