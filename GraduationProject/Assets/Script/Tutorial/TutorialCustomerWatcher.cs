using UnityEngine;

/// <summary>
/// チュートリアル中に、最初にお店に来たお客さんを見張る
/// ・そのお客さんを光らせる
/// ・列に並んだら（カウンターで止まった・前の人の後ろで待った）standTaskId をクリア
/// ・お宝を出したら treasureTaskId をクリア
/// TutorialManager と同じオブジェクトに付ける
/// </summary>
public class TutorialCustomerWatcher : MonoBehaviour
{
    [Header("列に並んだらクリアにする項目の ID")]
    [SerializeField] private string standTaskId = "Customer_stand";

    [Header("お宝を出したらクリアにする項目の ID")]
    [SerializeField] private string treasureTaskId = "Customer_treasure";

    // 見張っているお客さん
    private MoveWaypoint customer;
    private CustomerItem item;

    private void Update()
    {
        bool standPending = TutorialManager.IsPending(standTaskId);
        bool treasurePending = TutorialManager.IsPending(treasureTaskId);
        if (!standPending && !treasurePending) return;

        // 見張っていたお客さんがいなくなったら（帰った・消えた）、次のお客さんを探す
        if (customer == null)
        {
            // 「列に並ぶ」の項目になってから来たお客さんを使う
            if (!TutorialManager.IsInCurrentStep(standTaskId) && !TutorialManager.IsInCurrentStep(treasureTaskId)) return;
            FindCustomer();
            if (customer == null) return;
        }

        if (standPending && (customer.isStopped || customer.isWaitingInQueue))
        {
            TutorialManager.Complete(standTaskId);
        }

        if (treasurePending && item != null && item.isItemDropped)
        {
            TutorialManager.Complete(treasureTaskId);
        }
    }

    // お店に向かっているお客さんの中から、1人選ぶ（帰る途中の人は選ばない）
    private void FindCustomer()
    {
        foreach (MoveWaypoint m in FindObjectsOfType<MoveWaypoint>())
        {
            if (m.queuePositionNumber < 0) continue;
            customer = m;
            item = m.GetComponentInChildren<CustomerItem>();
            TutorialManager.SetTarget(standTaskId, m.gameObject);
            TutorialManager.SetTarget(treasureTaskId, m.gameObject);
            return;
        }
    }
}
