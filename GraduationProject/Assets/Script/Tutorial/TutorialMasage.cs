using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.SceneManagement;
/// <summary>
/// チュートリアルをするかどうかのメッセージ※最初の歓迎の言葉もここに入ります
/// </summary>
public class TutorialMasage : MonoBehaviour
{
    [Header("Textのタイトル"), SerializeField]
    private Text textTitle;
    [Header("Textの説明"), SerializeField]
    private Text textExplanation;
    [Header("Nextボタンのテキスト"), SerializeField]
    private Text textNextButton;

    [Header("次へのボタン"),SerializeField]
    private GameObject buttonNext;
    [Header("チュートリアルに進むボタン"), SerializeField]
    private GameObject buttonTutorialNext;
    [Header("スキップボタン"), SerializeField]
    private GameObject buttonSkip;

    //何番目のテキストか
    private int StartTextCount = 0;

    //メッセージを表示にしているか
    private bool isOpen = true;

    //メッセージを出しているか（出している間は、ESC・C・TAB などほかのキーを効かなくする）※AI追加
    public static bool IsOpenNow { get; private set; }

    private void OnDisable()
    {
        IsOpenNow = false;
    }

    [Header("ふわっと出る・消える時間（秒）※AI担当"), SerializeField]
    private float fadeTime = 0.35f;
    [Header("出るときの最初の大きさ（1が普通の大きさ）"), SerializeField]
    private float startScale = 0.92f;
    [Header("大きさを変える枠（空なら子の Img_Window を探す）"), SerializeField]
    private RectTransform windowRect;

    //ふわっと出す・消すための CanvasGroup（なければ自動で付ける）
    private CanvasGroup canvasGroup;
    //消している途中か（ボタンを2回押しても大丈夫なように）
    private bool isClosing = false;

    [Header("ボタンの音（AudioSource は空なら自動で作る）※AI担当"), SerializeField]
    private AudioSource audioSource;
    [Header("「次へ」を押したときの音"), SerializeField]
    private AudioClip nextSE;
    [Header("「チュートリアルへ」を押したときの音（空なら次へと同じ音）"), SerializeField]
    private AudioClip tutorialSE;
    [Header("「スキップ」を押したときの音（空なら次へと同じ音）"), SerializeField]
    private AudioClip skipSE;
    //歓迎の言葉とチュートリアルの確認を、もう出したか（ゲームを起動して1回だけ出す。
    //ほかのシーンから MainScene に戻ったときや、ゲームオーバーでやり直したときは出さない）
    private static bool welcomeDone = false;

    /// <summary>
    /// 次にゲームを始めたとき、歓迎の言葉とチュートリアルの確認をとばす※AI担当
    /// （ゲームオーバーでやり直すときに呼ぶ）
    /// </summary>
    public static void SkipNextWelcome()
    {
        welcomeDone = true;
    }

    /// <summary>
    /// ゲームが始まる前に、シーンを読み込んだときの処理を登録する※AI担当
    /// </summary>
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void RegisterSceneLoaded()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
    }

    /// <summary>
    /// シーンを読み込んだら、非表示にしてある TutorialConfirmUI を表示する※AI担当
    /// （エディタでは邪魔なので非表示にしておいてよい）
    /// 出すのはゲームを起動して最初の1回だけ。2回目からは（ゲームオーバーでやり直したときも）表示しないでとばす
    /// </summary>
    private static void OnSceneLoaded(UnityEngine.SceneManagement.Scene scene, LoadSceneMode mode)
    {
        //非表示の物も含めて、シーンから探す
        TutorialMasage[] messages = FindObjectsOfType<TutorialMasage>(true);
        if (messages.Length == 0) return;   //このシーンにはメッセージがない（タイトルなど）

        bool skip = welcomeDone;
        welcomeDone = true;

        foreach (TutorialMasage message in messages)
        {
            if (skip)
            {
                //やり直しのときは出さない（チュートリアルもしない）
                message.gameObject.SetActive(false);
                continue;
            }

            //親が非表示でも出るように、親から順に表示する
            Transform t = message.transform;
            while (t != null)
            {
                t.gameObject.SetActive(true);
                t = t.parent;
            }
        }
    }

    private void Start()
    {
        //ボタンを非表示
        buttonTutorialNext.SetActive(false);
        buttonSkip.SetActive(false);

        //ボタンを表示
        buttonNext.SetActive(true);

        //オープンに設定
        isOpen = true;
        IsOpenNow = true;
        StartText();

        //ふわっと出す
        StartCoroutine(Fade(true));
    }

    /// <summary>
    /// ふわっと出す・消す（透明度と大きさを少しずつ変える）※AI担当
    /// </summary>
    private IEnumerator Fade(bool show)
    {
        if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
        if (canvasGroup == null) canvasGroup = gameObject.AddComponent<CanvasGroup>();
        if (windowRect == null)
        {
            Transform t = transform.Find("Img_Window");
            if (t != null) windowRect = t as RectTransform;
        }

        //動いている間は、ボタンを押せないようにする
        canvasGroup.interactable = false;

        //出すときは、最初に透明・小さくしてから、ゲーム開始の重い数フレームを待つ
        //（重いフレームで一気に進んで「ドン」と出ないようにする）
        if (show)
        {
            canvasGroup.alpha = 0f;
            if (windowRect != null) windowRect.localScale = Vector3.one * startScale;
            for (int i = 0; i < 3; i++) yield return null;
        }

        float from = show ? 0f : 1f;
        float to = show ? 1f : 0f;
        float time = 0f;
        while (time < fadeTime)
        {
            //1フレームで進む時間に上限をつけて、重いフレームでも途中を飛ばさない
            time += Mathf.Min(Time.unscaledDeltaTime, 1f / 30f);
            float rate = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(time / fadeTime));
            float value = Mathf.Lerp(from, to, rate);
            canvasGroup.alpha = value;
            if (windowRect != null) windowRect.localScale = Vector3.one * Mathf.Lerp(startScale, 1f, value);
            yield return null;
        }

        canvasGroup.alpha = to;
        if (windowRect != null) windowRect.localScale = Vector3.one * (show ? 1f : startScale);
        canvasGroup.interactable = show;
    }

    private void Update()
    {
        if (!isOpen) return;

        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;

        //表示中は、視点と移動を止める
        SetPlayerControl(false);
    }

    /// <summary>
    /// 最初の挨拶
    /// </summary>
    private void StartText()
    {
        //中身が入っているか確認して、文字を更新
        if (textTitle != null && textExplanation != null)
        {
            textTitle.text = "ようこそ";
            switch (StartTextCount)
            {
                case 0:
                    textExplanation.text = "ようこそ、鑑定屋へ！\r\nあなたは借金をかかえた、駆け出しの鑑定士です。";
                    break;
                case 1:
                    textExplanation.text = "お客さんが持ってくるお宝を鑑定して、\r\n交渉で安く買い取りましょう。\r\n買ったお宝は、鑑定の結果次第でオークションで高く売れます";
                    break;
                case 2:
                    textExplanation.text = "期限までに借金を返せなければ、恐ろしい結末が待っています\r\n最後まで借金返済を目指していきましょう！";
                    break;
                case 3:
                    textExplanation.text = "まずはチュートリアルで、基本の操作を覚えますか？？";
                    //ボタンを表示
                    buttonTutorialNext.SetActive(true);
                    buttonSkip.SetActive(true);
                    //ボタンを表示
                    buttonNext.SetActive(false);
                    break;
            }
        }
        else
        {
            return;
        }
    }

    /// <summary>
    /// 次のステップに進むボタンを押したときの処理
    /// </summary>
    public void NextButton()
    {
        PlaySE(nextSE);
        StartTextCount++;
        StartText();
    }

    /// <summary>
    /// スキップを押したときの処理
    /// </summary>
    public void SkipButton()
    {
        if (isClosing) return;
        PlaySE(skipSE != null ? skipSE : nextSE);
        //画面を閉じる
        CloseMessage();
    }

    /// <summary>
    /// チュートリアルボタンを押した際に呼ばれる処理
    /// </summary>
    public void TutorialNextButton()
    {
        if (isClosing) return;
        PlaySE(tutorialSE != null ? tutorialSE : nextSE);
        //画面を閉じでチュートリアルへ
        if (TutorialManager.Instance != null) TutorialManager.Instance.StartTutorial();
        CloseMessage();
    }


    /// <summary>
    /// ボタンの音を鳴らす※AI担当
    /// このメッセージは閉じるとオフになり、付いている音も止まってしまうので、
    /// AudioSource が空のときは、別に音を鳴らす物を作って鳴らす
    /// </summary>
    private void PlaySE(AudioClip clip)
    {
        if (clip == null) return;

        if (audioSource == null)
        {
            GameObject go = new GameObject("TutorialMessageSE");
            audioSource = go.AddComponent<AudioSource>();
            audioSource.playOnAwake = false;
            audioSource.spatialBlend = 0f;   //2D（距離で小さくならない）
        }
        audioSource.PlayOneShot(clip);
    }

    /// <summary>
    /// メッセージを閉じるときに呼ぶ
    /// </summary>
    public void CloseMessage()
    {
        if (isClosing) return;
        isClosing = true;
        StartCoroutine(CloseRoutine());
    }

    /// <summary>
    /// ふわっと消してから、閉じる※AI担当
    /// </summary>
    private IEnumerator CloseRoutine()
    {
        yield return Fade(false);

        isOpen = false;
        IsOpenNow = false;

        //カーソルを真ん中に固定して消し、視点と移動を戻す
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        SetPlayerControl(true);

        gameObject.SetActive(false);
    }

    /// <summary>
    /// プレイヤーの視点と移動のスクリプトを、オン・オフする
    /// </summary>
    private void SetPlayerControl(bool isActive)
    {
        MouseLook mouseLook = FindObjectOfType<MouseLook>();
        PlayerMove playerMove = FindObjectOfType<PlayerMove>();
        PlayerLook playerLook = FindObjectOfType<PlayerLook>();
        if (mouseLook != null) mouseLook.enabled = isActive;
        if (playerMove != null) playerMove.enabled = isActive;
        if (playerLook != null) playerLook.enabled = isActive;
    }
}


