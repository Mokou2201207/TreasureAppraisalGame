using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

/// <summary>
/// タイトル画面用：お客さんをランダムな間隔で出して、決めたポイントを順番に歩かせ、最後のポイントに着いたら消す※AI担当
/// ・ポイントは、空のオブジェクトを置いて Route Points に順番に入れる（1つ目が出てくる場所、最後が消える場所）
/// ・NavMesh があれば NavMeshAgent で歩く（ゲームのお客さんと同じ）。なければ、まっすぐ歩いて向かう
/// ・お客さんのプレハブに付いている、ゲーム用のスクリプト（MoveWaypoint など）は止めて、歩くだけにする
/// ・アニメーションは、Animator の「isMoving」を歩いている間オンにする（CustomerAnim と同じ）
/// </summary>
public class TitleWalkerSpawner : MonoBehaviour
{
    [Header("出てくるお客さんのプレハブ（ランダムで選ぶ）")]
    [SerializeField] private List<GameObject> customerPrefabs = new List<GameObject>();

    [Header("歩くルート（1つ目が出てくる場所、最後が消える場所）")]
    [SerializeField] private List<Transform> routePoints = new List<Transform>();

    [Header("出てくる間隔（秒）：最小〜最大のあいだでランダム")]
    [SerializeField] private float intervalMin = 3f;
    [SerializeField] private float intervalMax = 8f;

    [Header("最初の1人が出てくるまでの時間（秒）")]
    [SerializeField] private float firstDelay = 1f;

    [Header("同時に歩いていい人数")]
    [SerializeField] private int maxCount = 3;

    [Header("歩く速さ（NavMesh がないときに使う）")]
    [SerializeField] private float walkSpeed = 1.5f;

    [Header("ポイントに着いたとみなす距離")]
    [SerializeField] private float arriveDistance = 0.3f;

    // 今歩いているお客さん
    private readonly List<GameObject> walkers = new List<GameObject>();

    private void Start()
    {
        StartCoroutine(SpawnLoop());
    }

    // ランダムな間隔で、お客さんを出し続ける
    private IEnumerator SpawnLoop()
    {
        yield return new WaitForSeconds(firstDelay);

        while (true)
        {
            walkers.RemoveAll(w => w == null);
            if (walkers.Count < maxCount) Spawn();

            yield return new WaitForSeconds(Random.Range(intervalMin, Mathf.Max(intervalMin, intervalMax)));
        }
    }

    // お客さんを1人出す
    private void Spawn()
    {
        if (customerPrefabs.Count == 0 || routePoints.Count < 2 || routePoints[0] == null) return;

        GameObject prefab = customerPrefabs[Random.Range(0, customerPrefabs.Count)];
        if (prefab == null) return;

        Transform start = routePoints[0];
        GameObject customer = Instantiate(prefab, start.position, start.rotation);

        // ゲーム用のスクリプトは止める（お客さんの列・お宝・会話などはタイトルでは使わない）
        foreach (MonoBehaviour mb in customer.GetComponentsInChildren<MonoBehaviour>(true)) mb.enabled = false;

        Walker walker = customer.AddComponent<Walker>();
        walker.Setup(routePoints, walkSpeed, arriveDistance);
        walkers.Add(customer);
    }

    /// <summary>
    /// 1人分の歩く処理（ルートを順番に歩いて、最後に着いたら消える）
    /// </summary>
    private class Walker : MonoBehaviour
    {
        private List<Transform> route;
        private float speed;
        private float arrive;
        private int index = 1;          // 次に向かうポイント（0 は出てきた場所）
        private NavMeshAgent agent;
        private Animator animator;
        private bool useAgent;
        private bool hasMovingParam;   // Animator に isMoving があるか（ないのに呼ぶと警告が出続けるため）

        public void Setup(List<Transform> points, float walkSpeed, float arriveDistance)
        {
            route = points;
            speed = walkSpeed;
            arrive = arriveDistance;

            animator = GetComponentInChildren<Animator>();
            hasMovingParam = false;
            if (animator != null)
            {
                foreach (AnimatorControllerParameter p in animator.parameters)
                {
                    if (p.name == "isMoving" && p.type == AnimatorControllerParameterType.Bool) hasMovingParam = true;
                }
            }
            agent = GetComponent<NavMeshAgent>();

            // NavMesh の上にいれば、ゲームのお客さんと同じく NavMeshAgent で歩く
            useAgent = agent != null && agent.isOnNavMesh;
            if (agent != null && !useAgent) agent.enabled = false;
            if (useAgent)
            {
                agent.isStopped = false;
                agent.obstacleAvoidanceType = ObstacleAvoidanceType.NoObstacleAvoidance;
            }

            GoToNext();
        }

        private void GoToNext()
        {
            // 消えたポイントは飛ばす
            while (index < route.Count && route[index] == null) index++;

            if (index >= route.Count)
            {
                Destroy(gameObject);
                return;
            }

            if (useAgent) agent.SetDestination(route[index].position);
        }

        private void Update()
        {
            if (index >= route.Count || route[index] == null) { GoToNext(); return; }

            Vector3 target = route[index].position;
            bool arrived;

            if (useAgent)
            {
                arrived = !agent.pathPending && agent.remainingDistance <= Mathf.Max(arrive, agent.stoppingDistance);
            }
            else
            {
                // まっすぐ歩いて向かう（向きもなめらかに変える）
                Vector3 pos = transform.position;
                Vector3 flatTarget = new Vector3(target.x, pos.y, target.z);
                Vector3 dir = flatTarget - pos;
                if (dir.sqrMagnitude > 0.0001f)
                {
                    Quaternion look = Quaternion.LookRotation(dir.normalized, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, look, 1f - Mathf.Exp(-8f * Time.deltaTime));
                }
                transform.position = Vector3.MoveTowards(pos, flatTarget, speed * Time.deltaTime);
                arrived = Vector3.Distance(transform.position, flatTarget) <= arrive;
            }

            // 歩いている間は、歩くアニメーション
            if (animator != null && hasMovingParam) animator.SetBool("isMoving", true);

            if (arrived)
            {
                index++;
                GoToNext();
            }
        }
    }

    // シーンビューで、ルートを線で見えるようにする
    private void OnDrawGizmos()
    {
        Gizmos.color = Color.cyan;
        for (int i = 0; i < routePoints.Count; i++)
        {
            if (routePoints[i] == null) continue;
            Gizmos.DrawWireSphere(routePoints[i].position, 0.2f);
            if (i + 1 < routePoints.Count && routePoints[i + 1] != null)
                Gizmos.DrawLine(routePoints[i].position, routePoints[i + 1].position);
        }
    }
}
