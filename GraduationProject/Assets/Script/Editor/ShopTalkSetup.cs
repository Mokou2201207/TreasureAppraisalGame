using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// 店長のセリフ（ShopkeeperTalk）の設定を、ボタン1つで行う
/// メニュー「Tools/Shop/店長のセリフをセットアップ」から実行する
/// </summary>
public static class ShopTalkSetup
{
    [MenuItem("Tools/Shop/店長のセリフをセットアップ")]
    private static void Setup()
    {
        Scene scene = SceneManager.GetActiveScene();
        List<Transform> all = new List<Transform>();
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            all.AddRange(root.GetComponentsInChildren<Transform>(true));
        }

        Transform Find(string name)
        {
            foreach (Transform t in all) if (t.name == name) return t;
            return null;
        }

        T FindComp<T>() where T : Component
        {
            foreach (Transform t in all)
            {
                T c = t.GetComponent<T>();
                if (c != null) return c;
            }
            return null;
        }

        RectTransform bubble = Find("Img_Meassge") as RectTransform;
        Transform host = Find("Img_TopBackGround");
        ShopkeeperShop shop = FindComp<ShopkeeperShop>();
        ShopCardSpawner spawner = FindComp<ShopCardSpawner>();
        InvoiceUI invoice = FindComp<InvoiceUI>();

        if (bubble == null || host == null)
        {
            Debug.LogError("[ShopTalkSetup] Img_Meassge か Img_TopBackGround が見つかりません");
            return;
        }

        // 1) 吹き出しの中に Text を作る
        // すでに吹き出しの中に Text があれば、それを使う
        Text text = bubble.GetComponentInChildren<Text>(true);
        if (text == null)
        {
            GameObject go = new GameObject("Txt_Message", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
            Undo.RegisterCreatedObjectUndo(go, "Create Txt_Message");
            go.layer = bubble.gameObject.layer;
            go.transform.SetParent(bubble, false);
            text = go.GetComponent<Text>();
        }
        Undo.RecordObject(text, "Message Text");
        Undo.RecordObject(text.rectTransform, "Message Text Rect");

        RectTransform tr = text.rectTransform;
        tr.anchorMin = Vector2.zero;
        tr.anchorMax = Vector2.one;
        tr.offsetMin = new Vector2(70f, 40f);   // 左はしっぽの分だけ広めにあける
        tr.offsetMax = new Vector2(-40f, -40f);
        tr.localScale = Vector3.one;

        // 請求書の文字と同じフォントを使う（なければ標準）
        Transform sample = Find("txt_invoice");
        Text sampleText = sample != null ? sample.GetComponent<Text>() : null;
        text.font = sampleText != null && sampleText.font != null
            ? sampleText.font
            : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 30;
        text.resizeTextForBestFit = true;
        text.resizeTextMinSize = 14;
        text.resizeTextMaxSize = 34;
        text.alignment = TextAnchor.MiddleCenter;
        text.color = new Color32(60, 40, 25, 255);
        text.raycastTarget = false;
        text.text = "いらっしゃい！";
        EditorUtility.SetDirty(text);

        // 2) 吹き出しの中心を、しっぽ側（左下）にする（見た目の位置は変えない）
        Undo.RecordObject(bubble, "Bubble Pivot");
        Vector2 newPivot = new Vector2(0f, 0.25f);
        Vector2 size = bubble.rect.size;
        Vector2 delta = newPivot - bubble.pivot;
        bubble.pivot = newPivot;
        bubble.anchoredPosition += new Vector2(delta.x * size.x * bubble.localScale.x, delta.y * size.y * bubble.localScale.y);

        // 3) ShopkeeperTalk を付けて、吹き出しと文字をつなぐ
        ShopkeeperTalk talk = host.GetComponent<ShopkeeperTalk>();
        if (talk == null) talk = Undo.AddComponent<ShopkeeperTalk>(host.gameObject);
        SerializedObject so = new SerializedObject(talk);
        so.FindProperty("bubble").objectReferenceValue = bubble;
        so.FindProperty("messageText").objectReferenceValue = text;
        so.ApplyModifiedProperties();

        // 4) ShopCardSpawner と InvoiceUI に、店長をつなぐ
        if (spawner != null)
        {
            SerializedObject s = new SerializedObject(spawner);
            s.FindProperty("talk").objectReferenceValue = talk;
            s.ApplyModifiedProperties();
        }
        if (invoice != null)
        {
            SerializedObject s = new SerializedObject(invoice);
            s.FindProperty("talk").objectReferenceValue = talk;
            s.ApplyModifiedProperties();
        }

        // 5) 店を開いたときに SayOpen() を呼ぶ（まだなければ追加）
        if (shop != null)
        {
            bool exists = false;
            for (int i = 0; i < shop.onOpenShop.GetPersistentEventCount(); i++)
            {
                if (shop.onOpenShop.GetPersistentTarget(i) == talk &&
                    shop.onOpenShop.GetPersistentMethodName(i) == "SayOpen") exists = true;
            }
            if (!exists)
            {
                Undo.RecordObject(shop, "Add SayOpen");
                UnityEventTools.AddPersistentListener(shop.onOpenShop, new UnityAction(talk.SayOpen));
                EditorUtility.SetDirty(shop);
            }
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[ShopTalkSetup] 完了: Text=" + text.name + " / Talk=" + host.name +
                  " / Spawner=" + (spawner != null) + " / Invoice=" + (invoice != null) + " / Shop=" + (shop != null));
    }

    /// <summary>
    /// 今ある ShopkeeperTalk に、ShopCardSpawner・InvoiceUI・店員さんをつなぎ直す（文字の見た目は変えない）
    /// </summary>
    [MenuItem("Tools/Shop/店長をつなぎ直す")]
    private static void Rewire()
    {
        Scene scene = SceneManager.GetActiveScene();
        ShopkeeperTalk talk = null;
        ShopkeeperShop shop = null;
        ShopCardSpawner spawner = null;
        InvoiceUI invoice = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            if (talk == null) talk = root.GetComponentInChildren<ShopkeeperTalk>(true);
            if (shop == null) shop = root.GetComponentInChildren<ShopkeeperShop>(true);
            if (spawner == null) spawner = root.GetComponentInChildren<ShopCardSpawner>(true);
            if (invoice == null) invoice = root.GetComponentInChildren<InvoiceUI>(true);
        }
        if (talk == null)
        {
            Debug.LogError("[ShopTalkSetup] ShopkeeperTalk がシーンにありません");
            return;
        }

        if (spawner != null)
        {
            SerializedObject s = new SerializedObject(spawner);
            s.FindProperty("talk").objectReferenceValue = talk;
            s.ApplyModifiedProperties();
        }
        if (invoice != null)
        {
            SerializedObject s = new SerializedObject(invoice);
            s.FindProperty("talk").objectReferenceValue = talk;
            s.ApplyModifiedProperties();
        }

        if (shop != null)
        {
            Undo.RecordObject(shop, "Rewire SayOpen");
            // 消えた ShopkeeperTalk を指している SayOpen を外す
            for (int i = shop.onOpenShop.GetPersistentEventCount() - 1; i >= 0; i--)
            {
                if (shop.onOpenShop.GetPersistentMethodName(i) == "SayOpen" &&
                    shop.onOpenShop.GetPersistentTarget(i) != talk)
                {
                    UnityEventTools.RemovePersistentListener(shop.onOpenShop, i);
                }
            }
            bool exists = false;
            for (int i = 0; i < shop.onOpenShop.GetPersistentEventCount(); i++)
            {
                if (shop.onOpenShop.GetPersistentTarget(i) == talk &&
                    shop.onOpenShop.GetPersistentMethodName(i) == "SayOpen") exists = true;
            }
            if (!exists) UnityEventTools.AddPersistentListener(shop.onOpenShop, new UnityAction(talk.SayOpen));
            EditorUtility.SetDirty(shop);
        }

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[ShopTalkSetup] つなぎ直し完了: Talk=" + talk.name + " / Spawner=" + (spawner != null) +
                  " / Invoice=" + (invoice != null) + " / Shop=" + (shop != null));
    }
}
