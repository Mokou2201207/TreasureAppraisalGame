using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// お店の看板をOpenにするかCloseにするかのスイッチ
/// </summary>
public class OpenSignSwitch : MonoBehaviour
{
    private AudioSource audioSource;
    [Header("持ち上げる音"),SerializeField]
    private AudioClip liftSE;
    [Header("落とす音"), SerializeField]
    private AudioClip dropSE;

    private Animator animator;
    //看板をOpenにするかCloseにするかのフラグ
    public bool isOpen = false;
    //お店を開けられるか（返済日は開けられない）
    public bool CanOpen => DayManager.Instance == null || !DayManager.Instance.IsRepaymentDay;
    //看板が動き終わるまでの時間
    [SerializeField] private float moveTime = 0.6f;
    //次に押せるようになる時間
    private float nextToggleTime = 0f;

    private void Start()
    {
        if (animator == null)
        {
            animator = GetComponent<Animator>();
        }

        if (audioSource==null)
        {
            audioSource = GetComponent<AudioSource>();
        }
    }

    /// <summary>
    /// 看板のOpenとCloseを切りかえる
    /// </summary>
    public void ToggleSign()
    {
        // 動いている途中は押しても受け付けない
        if (Time.time < nextToggleTime) return;

        //返済日は、お店を開けられない（閉めるのはできる）
        if (!isOpen && !CanOpen) return;

        //チュートリアルで看板を止めている手順の間は、操作できない※AI追加
        if (TutorialManager.IsSignLocked) return;

        nextToggleTime = Time.time + moveTime;
        isOpen = !isOpen;
        animator.SetBool("isOpen", isOpen);

        //チュートリアル：看板をOpenにした
        if (isOpen) TutorialManager.Complete("Shop_Open");
        if (isOpen) TutorialManager.Complete("open_sign");

        //チュートリアル：看板をCloseにした
        if (!isOpen) TutorialManager.Complete("shop_close");

        //閉店にしたら、並んでいるお客さんには帰ってもらう
        if (!isOpen) SendWaitingCustomersHome();
    }

    /// <summary>
    /// 列に並んでいるお客さんを帰らせる処理（お宝を出しているお客さんは残す）
    /// </summary>
    private void SendWaitingCustomersHome()
    {
        foreach (MoveWaypoint customer in FindObjectsOfType<MoveWaypoint>())
        {
            //お宝をもう出しているお客さんは、取引が終わるまで残す
            CustomerItem item = customer.GetComponentInChildren<CustomerItem>();
            if (item != null && item.isItemDropped) continue;

            //それ以外のお客さんは出口へ帰る（帰っている途中の人はGoHomeの中で何もしない）
            customer.GoHome();
        }
    }

    /// <summary>
    /// animationイベントで呼ばれるSE再生用の関数（持ち上げる）
    /// </summary>
    public void LiftSE()
    {
        audioSource.PlayOneShot(liftSE);
    }

    /// <summary>
    /// animationイベントで呼ばれるSE再生用の関数（落とす）
    /// </summary>
    public void DropSE()
    {
        audioSource.PlayOneShot(dropSE);
    }
}
