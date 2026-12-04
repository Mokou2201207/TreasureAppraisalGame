using System.Collections;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// チュートリアルのチェック項目 1行分（四角い枠・チェックマーク・文字）
/// Mission_List のプレハブに付ける
/// </summary>
public class TutorialRow : MonoBehaviour
{
    [Header("項目の文字")]
    [SerializeField] private Text labelText;

    [Header("チェックマーク（Image_check）")]
    [SerializeField] private GameObject checkMark;

    [Header("できた項目の文字の薄さ（1 がそのまま）")]
    [Range(0f, 1f)][SerializeField] private float doneTextAlpha = 0.6f;

    private Color baseColor = Color.white;
    private bool hasBaseColor;

    /// <summary>
    /// 文字とチェックの状態を入れる
    /// </summary>
    public void Setup(string label, bool done)
    {
        if (labelText != null)
        {
            if (!hasBaseColor) { baseColor = labelText.color; hasBaseColor = true; }
            labelText.text = label;
        }
        SetDone(done, false);
    }

    /// <summary>
    /// チェックを付ける・外す（animate でぽんっと付ける）
    /// </summary>
    public void SetDone(bool done, bool animate)
    {
        if (checkMark != null)
        {
            checkMark.SetActive(done);
            checkMark.transform.localScale = Vector3.one;
            if (done && animate && gameObject.activeInHierarchy) StartCoroutine(Pop());
        }

        if (labelText != null && hasBaseColor)
        {
            Color c = baseColor;
            if (done) c.a *= doneTextAlpha;
            labelText.color = c;
        }
    }

    // 0 → 1.25 → 1 と、はねるように大きくなる
    private IEnumerator Pop()
    {
        Transform tr = checkMark.transform;
        float time = 0.25f;
        float t = 0f;
        while (t < time)
        {
            t += Time.unscaledDeltaTime;
            float rate = Mathf.Clamp01(t / time);
            float s = rate < 0.6f ? Mathf.Lerp(0f, 1.25f, rate / 0.6f) : Mathf.Lerp(1.25f, 1f, (rate - 0.6f) / 0.4f);
            tr.localScale = Vector3.one * s;
            yield return null;
        }
        tr.localScale = Vector3.one;
    }
}
