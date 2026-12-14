using UnityEngine;

/// <summary>
/// お店の人（店員さん）が、今日来ているかを決める
/// ・ふだんは、新しい日になるたびに 40% の確率で来る
/// ・チュートリアル中は、1日目は絶対に来ない。2日目は絶対に来る
/// ・返済日は来ない
/// ・新しい日になるたびに、お店の商品の並びも新しくする
/// 来ていない日は、店員さんの見た目と当たり判定を消す（オブジェクトはオフにしないので、このスクリプトは止まらない）
/// 店員さん本体か、いつも表示されている物に付ける
/// </summary>
public class ShopkeeperVisit : MonoBehaviour
{
    [Header("店員さん（空ならこのスクリプトが付いている物）")]
    [SerializeField] private GameObject shopkeeper;

    [Header("お店の人が来る確率（0〜1）")]
    [Range(0f, 1f)][SerializeField] private float visitChance = 0.4f;

    // 今日、お店の人が来ているか
    public static bool TodayHere { get; private set; }

    // 今日は何日目か（1日目から数える）
    public static int DayNumber { get; private set; } = 1;

    // 次のフレームで、来るかを決め直すか
    private static bool needsRoll = true;

    private bool? shownState;   // 今の見た目（来ている・いない）

    /// <summary>
    /// 新しい日になったとき（寝たとき）に呼ぶ。来るかを決め直す
    /// </summary>
    public static void RollForNewDay()
    {
        DayNumber++;
        needsRoll = true;

        // お店の人が来るたびに、商品の並びを新しくする（次にお店を開いたときに決め直す）
        ShopCardSpawner.RollForNewDay();
    }

    /// <summary>
    /// 最初からやり直すとき（1日目に戻す）
    /// </summary>
    public static void ResetAll()
    {
        DayNumber = 1;
        needsRoll = true;
    }

    // エディタで続けて再生しても、1日目から始まるようにする
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetOnPlay()
    {
        ResetAll();
        TodayHere = false;
    }

    private void Update()
    {
        if (needsRoll)
        {
            needsRoll = false;
            TodayHere = Random.value < visitChance;
        }

        // チュートリアル中は、1日目は来ない・2日目は必ず来る（ランダムより優先）
        if (TutorialManager.IsRunning)
        {
            if (DayNumber <= 1) TodayHere = false;
            else if (DayNumber == 2) TodayHere = true;
        }

        // 返済日は来ない（ほかの決まりより優先）
        if (DayManager.Instance != null && DayManager.Instance.IsRepaymentDay) TodayHere = false;

        if (shownState != TodayHere)
        {
            shownState = TodayHere;
            SetVisible(TodayHere);
        }
    }

    // 見た目と当たり判定を出す・消す
    private void SetVisible(bool visible)
    {
        GameObject root = shopkeeper != null ? shopkeeper : gameObject;

        foreach (Renderer r in root.GetComponentsInChildren<Renderer>(true)) r.enabled = visible;
        foreach (Collider c in root.GetComponentsInChildren<Collider>(true)) c.enabled = visible;
        foreach (Canvas c in root.GetComponentsInChildren<Canvas>(true)) c.enabled = visible;
    }
}
