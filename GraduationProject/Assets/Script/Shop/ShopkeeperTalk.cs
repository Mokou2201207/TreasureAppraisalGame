using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// 店長のセリフを吹き出しに出す
/// 1文字ずつ出して、言い切ったら少し待ってから吹き出しを消す
/// SayOpen()・SaySelect()・SayBuy()・SayNothingSelected() をイベントやスクリプトから呼ぶ
/// このスクリプトは ShopUI の中の、いつも表示されている物に付ける（吹き出し自体には付けない）
/// </summary>
public class ShopkeeperTalk : MonoBehaviour
{
    [Header("吹き出しの画像（Img_Meassge）")]
    [SerializeField] private RectTransform bubble;

    [Header("セリフを出す文字（吹き出しの中の Text）")]
    [SerializeField] private Text messageText;

    [Header("1文字を出す時間（秒）")]
    [SerializeField] private float charInterval = 0.05f;
    [Header("言い切ってから消えるまでの時間（秒）")]
    [SerializeField] private float holdTime = 1.5f;
    [Header("出る・消える演出の時間（秒）")]
    [SerializeField] private float popTime = 0.25f;

    [Header("しゃべるときの効果音（AudioSource は店員さんなど、いつも表示されている物）")]
    [SerializeField] private AudioSource audioSource;
    [SerializeField] private AudioClip talkSE;
    [Tooltip("オン：文字が出るたびに鳴らす（ポポポ…）／オフ：しゃべり始めに1回だけ鳴らす")]
    [SerializeField] private bool playEveryChar = false;
    [Tooltip("文字ごとに鳴らすとき、何文字ごとに鳴らすか")]
    [SerializeField] private int charsPerSE = 2;

    [Header("店を開いたとき")]
    [TextArea(2, 4)]
    [SerializeField] private string[] openLines =
    {
        "いらっしゃい！\n色々な品が\nそろってるよ。",
        "おっ、いらっしゃい。\nゆっくり見ていきな。",
        "今日もいい品が\n入ってるよ。",
        "よく来たね！\n気になる物は\nあるかい？",
        "いらっしゃい。\n掘り出し物が\nあるかもよ？",
    };

    [Header("カードを選んだとき")]
    [TextArea(2, 4)]
    [SerializeField] private string[] selectLines =
    {
        "おお、\n見る目あるね！",
        "それを選ぶとは、\nお目が高い。",
        "いいねえ、\nそいつはおすすめだよ。",
        "へえ、\nそれに目をつけたか。",
        "うんうん、\nいい選択だ。",
    };

    [Header("買ったとき")]
    [TextArea(2, 4)]
    [SerializeField] private string[] buyLines =
    {
        "ありがとう！\nまた来てね。",
        "毎度あり！\n大事に使ってくれよ。",
        "ありがとさん。\nまたのお越しを。",
        "いい買い物したね！\nまた寄ってくれ。",
    };

    [Header("これ以上カードを持てないとき")]
    [TextArea(2, 4)]
    [SerializeField] private string[] fullLines =
    {
        "おっと、\nそれ以上は持てないよ。",
        "もう手がいっぱいだろ？\nまずは使ってからにしな。",
        "欲張りだねえ。\nそれ以上は無理だよ。",
    };

    [Header("何も選ばずに会計を押したとき")]
    [TextArea(2, 4)]
    [SerializeField] private string[] nothingLines =
    {
        "おいおい、\nまだ何も選んでないのに\n会計してもな…",
        "まずは欲しい物を\n選んでくれよ。",
        "お客さん、\n何も選んでないぞ？",
        "会計の前に、\n品物を選んでくれ。",
    };

    private CanvasGroup group;
    private Coroutine talkRoutine;
    private string lastLine = "";

    private void Awake()
    {
        if (bubble == null) return;

        // ふわっと出すために CanvasGroup を使う（なければ付ける）
        group = bubble.GetComponent<CanvasGroup>();
        if (group == null) group = bubble.gameObject.AddComponent<CanvasGroup>();

        // 吹き出しがカードのクリックをじゃましないようにする
        group.blocksRaycasts = false;
        group.interactable = false;

        HideNow();
    }

    private void OnDisable()
    {
        // 店を閉じたら、吹き出しもすぐ消す
        HideNow();
    }

    // しゃべっている途中かどうか（吹き出しが消えるまで）
    public bool IsTalking => talkRoutine != null;

    // 店を開いたとき・買ったときは、しゃべっている途中でも話し始める
    public void SayOpen() { Say(openLines, true); }
    public void SayBuy() { Say(buyLines, true); }

    // カードを選んだとき・何も選ばず会計したときは、しゃべり終わるまで次を言わない
    public void SaySelect() { Say(selectLines, false); }
    public void SayNothingSelected() { Say(nothingLines, false); }

    // これ以上持てないとき（何度押しても、しゃべり終わるまで次を言わない）
    public void SayBagFull() { Say(fullLines, false); }

    /// <summary>
    /// 吹き出しをすぐに消す
    /// </summary>
    public void HideNow()
    {
        if (talkRoutine != null) StopCoroutine(talkRoutine);
        talkRoutine = null;

        // 吹き出しは非表示にせず、透明にして隠す
        // （このスクリプトが吹き出しに付いていても、止まらないようにするため）
        if (bubble == null || group == null) return;
        group.alpha = 0f;
        bubble.localScale = Vector3.one;
        if (messageText != null) messageText.text = "";
    }

    // セリフの中からランダムに1つ選んで話す（前と同じセリフはなるべく避ける）
    private void Say(string[] lines, bool interrupt)
    {
        if (bubble == null || lines == null || lines.Length == 0) return;
        if (!gameObject.activeInHierarchy) return;

        // 割り込まないセリフは、しゃべり終わるまで待つ（何回も出さない）
        if (!interrupt && IsTalking) return;

        string line = lines[Random.Range(0, lines.Length)];
        if (lines.Length > 1 && line == lastLine)
        {
            line = lines[Random.Range(0, lines.Length)];
        }
        lastLine = line;

        if (talkRoutine != null) StopCoroutine(talkRoutine);
        talkRoutine = StartCoroutine(Talk(line));
    }

    private IEnumerator Talk(string line)
    {
        bubble.gameObject.SetActive(true);
        bubble.SetAsLastSibling();
        group.alpha = 0f;
        if (messageText != null) messageText.text = "";

        // 1) ぽんっと出る（少し大きくなってから戻る）
        float t = 0f;
        while (t < popTime)
        {
            t += Time.unscaledDeltaTime;
            float rate = Mathf.Clamp01(t / popTime);
            group.alpha = rate;
            bubble.localScale = Vector3.one * PopScale(rate);
            yield return null;
        }
        group.alpha = 1f;
        bubble.localScale = Vector3.one;

        // 2) 1文字ずつ出す
        if (!playEveryChar) PlaySE();
        for (int i = 1; i <= line.Length; i++)
        {
            if (messageText != null) messageText.text = line.Substring(0, i);

            // 文字ごとに鳴らす（空白・改行・記号では鳴らさない）
            char c = line[i - 1];
            if (playEveryChar && charsPerSE > 0 && i % charsPerSE == 1 % charsPerSE &&
                !char.IsWhiteSpace(c) && !char.IsPunctuation(c))
            {
                PlaySE();
            }
            yield return new WaitForSecondsRealtime(charInterval);
        }

        // 3) 言い切ったら少し待つ
        yield return new WaitForSecondsRealtime(holdTime);

        // 4) しぼんで消える
        t = 0f;
        while (t < popTime)
        {
            t += Time.unscaledDeltaTime;
            float rate = Mathf.Clamp01(t / popTime);
            group.alpha = 1f - rate;
            bubble.localScale = Vector3.one * Mathf.Lerp(1f, 0.8f, rate);
            yield return null;
        }

        group.alpha = 0f;
        bubble.localScale = Vector3.one;
        if (messageText != null) messageText.text = "";
        talkRoutine = null;
    }

    // 0 → 1.08 → 1 と、少しはねるように大きくなる
    private float PopScale(float rate)
    {
        if (rate < 0.7f) return Mathf.Lerp(0f, 1.08f, rate / 0.7f);
        return Mathf.Lerp(1.08f, 1f, (rate - 0.7f) / 0.3f);
    }

    private void PlaySE()
    {
        if (audioSource != null && talkSE != null) audioSource.PlayOneShot(talkSE);
    }
}
