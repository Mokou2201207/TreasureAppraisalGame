using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// タイトル画面のボタンの処理
/// ・開始ボタン：押してから少し待って、ゲームのシーンに移る
/// ・終了ボタン：ゲームを終わる
/// </summary>
public class ChangeScecnManager : MonoBehaviour
{
    [Header("移る先のシーン名"), SerializeField]
    private string sceneName = "MainScene";

    [Header("開始ボタンを押してから、シーンを移るまでの時間（秒）"), SerializeField]
    private float waitTime = 5f;

    [Header("開始ボタンを押したら出すローディングのUI（LoadingUI）"), SerializeField]
    private GameObject loadingUI;

    [Header("開始ボタンを押したら動かす、看板のAnimator"), SerializeField]
    private Animator signAnimator;

    [Header("看板のアニメーションを動かすトリガーの名前"), SerializeField]
    private string signTrigger = "Open";

    [Header("開始ボタンを押したときのSE"), SerializeField]
    private AudioClip startSE;

    [Header("SEを鳴らすAudioSource（空なら自動で作る）"), SerializeField]
    private AudioSource audioSource;

    [Header("開始ボタンを押してから、画面を暗くし始めるまでの時間（秒）"), SerializeField]
    private float fadeDelay = 2f;

    [Header("画面がまっくらになるまでの時間（秒）"), SerializeField]
    private float fadeTime = 1.5f;

    [Header("画面を暗くする黒いImage（空なら自動で作る）"), SerializeField]
    private Image fadeImage;

    //もう押したかどうか（2回押しても大丈夫なように）
    private bool isClicked = false;

    /// <summary>
    /// タイトルではカーソルを出しておく
    /// </summary>
    private void Start()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        //ローディングは、開始ボタンを押すまで隠しておく
        if (loadingUI != null) loadingUI.SetActive(false);

        //暗くする黒いImageは、最初は透明にしておく
        SetFadeAlpha(0f);
        if (fadeImage != null) fadeImage.raycastTarget = false;
    }

    /// <summary>
    /// 開始ボタンを押したときの処理（ボタンの On Click から呼ぶ）
    /// </summary>
    public void StartButton()
    {
        if (isClicked) return;
        isClicked = true;

        //開始のSEを1回鳴らす
        if (startSE != null)
        {
            if (audioSource == null)
            {
                audioSource = gameObject.AddComponent<AudioSource>();
                audioSource.playOnAwake = false;
                audioSource.spatialBlend = 0f;   //2D（距離で小さくならない）
            }
            audioSource.PlayOneShot(startSE);
        }

        //看板のアニメーションを動かす（CLOSE → OPEN）
        if (signAnimator != null) signAnimator.SetTrigger(signTrigger);

        //ローディングを出す（親が非表示でも見えるように、親から順に表示する）
        if (loadingUI != null)
        {
            Transform t = loadingUI.transform;
            while (t != null)
            {
                t.gameObject.SetActive(true);
                t = t.parent;
            }

            //画面を暗くしても見えるように、ローディングを黒い画面より前に出す
            Canvas loadingCanvas = loadingUI.GetComponent<Canvas>();
            if (loadingCanvas == null) loadingCanvas = loadingUI.AddComponent<Canvas>();
            loadingCanvas.overrideSorting = true;
            loadingCanvas.sortingOrder = 1000;
        }

        StartCoroutine(ChangeSceneAfterWait());
    }

    /// <summary>
    /// 決めた秒数だけ待ってから、ゲームのシーンに移る
    /// </summary>
    private IEnumerator ChangeSceneAfterWait()
    {
        float time = 0f;

        //画面を暗くし始めるまで待つ
        while (time < fadeDelay)
        {
            time += Time.deltaTime;
            yield return null;
        }

        //少しずつ画面を暗くする（フェードアウト）
        PrepareFadeImage();
        float fadeStart = time;
        while (time < waitTime || (time - fadeStart) < fadeTime)
        {
            time += Time.deltaTime;
            float rate = fadeTime > 0f ? Mathf.Clamp01((time - fadeStart) / fadeTime) : 1f;
            SetFadeAlpha(rate);
            yield return null;
        }
        SetFadeAlpha(1f);

        SceneManager.LoadScene(sceneName);
    }

    /// <summary>
    /// 画面を暗くする黒いImageを用意する（なければ、画面いっぱいの黒いImageを一番前に作る）
    /// </summary>
    private void PrepareFadeImage()
    {
        if (fadeImage != null)
        {
            fadeImage.gameObject.SetActive(true);
            fadeImage.raycastTarget = true;   //暗くしている間は、ボタンを押せないようにする
            return;
        }

        GameObject canvasObj = new GameObject("FadeCanvas", typeof(Canvas));
        Canvas canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 999;   //ほかのUIより前に出す

        GameObject imageObj = new GameObject("FadeImage", typeof(RectTransform), typeof(Image));
        imageObj.transform.SetParent(canvasObj.transform, false);
        RectTransform rt = imageObj.GetComponent<RectTransform>();
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;

        fadeImage = imageObj.GetComponent<Image>();
        fadeImage.color = new Color(0f, 0f, 0f, 0f);
    }

    /// <summary>
    /// 黒いImageの濃さを変える（0 = 透明、1 = まっくら）
    /// </summary>
    private void SetFadeAlpha(float alpha)
    {
        if (fadeImage == null) return;
        Color c = fadeImage.color;
        c.a = alpha;
        fadeImage.color = c;
    }

    /// <summary>
    /// 終了ボタンを押したときの処理（ボタンの On Click から呼ぶ）
    /// </summary>
    public void QuitButton()
    {
        if (isClicked) return;
        isClicked = true;

#if UNITY_EDITOR
        //エディタで遊んでいるときは、再生を止める
        UnityEditor.EditorApplication.isPlaying = false;
#else
        //ビルドしたゲームでは、アプリを終わる
        Application.Quit();
#endif
    }
}
