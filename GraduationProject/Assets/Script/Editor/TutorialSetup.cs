using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// チュートリアルの設定を、メニュー1つで行う
/// 「Tools/Tutorial/チュートリアルをセットアップ」
/// </summary>
public static class TutorialSetup
{
    private const string RowPrefabPath = "Assets/Prefab/Canvas/Mission_List.prefab";

    [MenuItem("Tools/Tutorial/チュートリアルをセットアップ")]
    private static void Setup()
    {
        // 1) プレハブに TutorialRow を付けて、文字とチェックをつなぐ
        GameObject contents = PrefabUtility.LoadPrefabContents(RowPrefabPath);
        TutorialRow rowComp = contents.GetComponent<TutorialRow>();
        if (rowComp == null) rowComp = contents.AddComponent<TutorialRow>();
        SerializedObject rso = new SerializedObject(rowComp);
        Transform label = contents.transform.Find("Text (Legacy)");
        Transform check = contents.transform.Find("Image_frame/Image_check");
        rso.FindProperty("labelText").objectReferenceValue = label != null ? label.GetComponent<Text>() : null;
        rso.FindProperty("checkMark").objectReferenceValue = check != null ? check.gameObject : null;
        rso.ApplyModifiedPropertiesWithoutUndo();
        PrefabUtility.SaveAsPrefabAsset(contents, RowPrefabPath);
        PrefabUtility.UnloadPrefabContents(contents);
        TutorialRow rowPrefab = AssetDatabase.LoadAssetAtPath<TutorialRow>(RowPrefabPath);

        // 2) シーンの TutorialUI を探す
        Scene scene = SceneManager.GetActiveScene();
        List<Transform> all = new List<Transform>();
        foreach (GameObject root in scene.GetRootGameObjects()) all.AddRange(root.GetComponentsInChildren<Transform>(true));
        Transform Find(string n, Transform under = null)
        {
            foreach (Transform t in all)
                if (t.name == n && (under == null || t.IsChildOf(under))) return t;
            return null;
        }

        Transform ui = Find("TutorialUI");
        if (ui == null) { Debug.LogError("[TutorialSetup] TutorialUI が見つかりません"); return; }
        Transform panel = Find("Panel_BackGround", ui);
        Transform titleBar = Find("Image_TopBackGround", ui);
        Transform title = titleBar != null ? titleBar.Find("Text (Legacy)") : null;
        Transform photo = Find("Image_Photograph", ui);
        Transform sample = Find("Mission_List", ui);

        // 3) チェック項目を並べる親を作る（置いてある Mission_List の場所に重ねる）
        Transform list = Find("List_Mission", ui);
        if (list == null && sample != null)
        {
            RectTransform s = (RectTransform)sample;
            GameObject go = new GameObject("List_Mission", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create List_Mission");
            go.layer = sample.gameObject.layer;
            RectTransform lr = go.GetComponent<RectTransform>();
            lr.SetParent(s.parent, false);
            lr.SetSiblingIndex(s.GetSiblingIndex());
            lr.anchorMin = s.anchorMin;
            lr.anchorMax = s.anchorMax;
            float h = s.rect.height;
            float spacing = 10f;
            lr.pivot = new Vector2(s.pivot.x, 1f);
            lr.sizeDelta = new Vector2(s.sizeDelta.x, h * 4f + spacing * 3f);
            lr.anchoredPosition = s.anchoredPosition + new Vector2(0f, (1f - s.pivot.y) * h);
            lr.localScale = Vector3.one;

            VerticalLayoutGroup v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.childAlignment = TextAnchor.UpperLeft;
            v.childControlWidth = false;
            v.childControlHeight = false;
            v.childForceExpandWidth = false;
            v.childForceExpandHeight = false;
            list = lr;
        }
        // 見本の行がないときは、写真の下に並べる場所を作る
        if (list == null && panel != null)
        {
            GameObject go = new GameObject("List_Mission", typeof(RectTransform));
            Undo.RegisterCreatedObjectUndo(go, "Create List_Mission");
            go.layer = panel.gameObject.layer;
            RectTransform lr = go.GetComponent<RectTransform>();
            lr.SetParent(panel, false);
            lr.anchorMin = lr.anchorMax = new Vector2(0.5f, 0.5f);
            lr.pivot = new Vector2(0.5f, 1f);
            lr.localScale = Vector3.one;

            RectTransform rowRect = rowPrefab != null ? rowPrefab.GetComponent<RectTransform>() : null;
            float rowH = rowRect != null ? rowRect.rect.height : 60f;
            float spacing = 10f;
            float width = ((RectTransform)panel).rect.width - 40f;
            float topY = 0f;
            if (photo != null)
            {
                RectTransform pr = (RectTransform)photo;
                Vector3[] c = new Vector3[4];
                pr.GetWorldCorners(c);
                Vector3 bottomLocal = panel.InverseTransformPoint((c[0] + c[3]) * 0.5f);
                topY = bottomLocal.y - 15f;
                width = pr.rect.width;
                lr.localPosition = new Vector3(bottomLocal.x, topY, 0f);
            }
            lr.sizeDelta = new Vector2(width, rowH * 4f + spacing * 3f);

            VerticalLayoutGroup v = go.AddComponent<VerticalLayoutGroup>();
            v.spacing = spacing;
            v.childAlignment = TextAnchor.UpperLeft;
            v.childControlWidth = false;
            v.childControlHeight = false;
            v.childForceExpandWidth = false;
            v.childForceExpandHeight = false;
            list = lr;
        }
        // 見本として置いてある Mission_List は隠す（ゲーム中はプレハブから作る）
        if (sample != null)
        {
            Undo.RecordObject(sample.gameObject, "Hide sample row");
            sample.gameObject.SetActive(false);
        }

        // 4) TutorialManager を付けて、UIをつなぐ
        // TutorialManager は1つだけにする（Managers などに置いた物があれば、そちらを使う）
        List<TutorialManager> found = new List<TutorialManager>();
        foreach (Transform t in all)
        {
            TutorialManager m = t.GetComponent<TutorialManager>();
            if (m != null) found.Add(m);
        }
        TutorialManager manager = null;
        foreach (TutorialManager m in found) if (m.transform != ui) { manager = m; break; }
        if (manager == null && found.Count > 0) manager = found[0];
        if (manager == null) manager = Undo.AddComponent<TutorialManager>(ui.gameObject);
        foreach (TutorialManager m in found) if (m != manager) Undo.DestroyObjectImmediate(m);
        SerializedObject so = new SerializedObject(manager);
        so.FindProperty("panelRoot").objectReferenceValue = panel != null ? panel.gameObject : null;
        so.FindProperty("titleText").objectReferenceValue = title != null ? title.GetComponent<Text>() : null;
        so.FindProperty("photoImage").objectReferenceValue = photo != null ? photo.GetComponent<Image>() : null;
        so.FindProperty("rowPrefab").objectReferenceValue = rowPrefab;
        so.FindProperty("listParent").objectReferenceValue = list;

        // 5) 手順が空なら、見本の手順を1つ入れる（店員さんに話しかける）
        SerializedProperty steps = so.FindProperty("steps");
        if (steps.arraySize == 0)
        {
            GameObject shopkeeper = null;
            int layer = LayerMask.NameToLayer("Shopkeeper");
            foreach (Transform t in all)
                if (layer >= 0 && t.gameObject.layer == layer && t.GetComponent<Collider>() != null) { shopkeeper = t.gameObject; break; }

            steps.arraySize = 1;
            SerializedProperty step = steps.GetArrayElementAtIndex(0);
            step.FindPropertyRelative("title").stringValue = "お店で買い物をしてみよう！";
            SerializedProperty tasks = step.FindPropertyRelative("tasks");
            tasks.arraySize = 1;
            SerializedProperty task = tasks.GetArrayElementAtIndex(0);
            task.FindPropertyRelative("id").stringValue = "Shop_Open";
            task.FindPropertyRelative("label").stringValue = "店員さんに話しかけてみよう";
            task.FindPropertyRelative("hint").stringValue = "店員さんに話しかけてみよう";
            SerializedProperty targets = task.FindPropertyRelative("targets");
            targets.arraySize = shopkeeper != null ? 1 : 0;
            if (shopkeeper != null) targets.GetArrayElementAtIndex(0).objectReferenceValue = shopkeeper;
        }
        so.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(scene);
        Debug.Log("[TutorialSetup] 完了: Panel=" + (panel != null) + " / Title=" + (title != null) + " / Photo=" + (photo != null) +
                  " / List=" + (list != null) + " / RowPrefab=" + (rowPrefab != null) + " / Steps=" + steps.arraySize);
    }

    /// <summary>
    /// 光っている物の近くに出す文字（ヒント）の UI を作って、TutorialManager につなぐ
    /// </summary>
    [MenuItem("Tools/Tutorial/ヒントの文字を作る")]
    private static void CreateHint()
    {
        TutorialManager manager = null;
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            manager = root.GetComponentInChildren<TutorialManager>(true);
            if (manager != null) break;
        }
        if (manager == null) { Debug.LogError("[TutorialSetup] TutorialManager がありません"); return; }

        // UI の中（チュートリアル画面の親）に作る。Canvas の外だと表示されないため
        Transform ui = null;
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
                if (tr.name == "TutorialUI") { ui = tr; break; }
            if (ui != null) break;
        }
        if (ui == null) { Debug.LogError("[TutorialSetup] TutorialUI が見つかりません"); return; }

        // 前に作ったものは消して作り直す
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            foreach (Transform tr in root.GetComponentsInChildren<Transform>(true))
            {
                if (tr != null && tr.name == "Hint_BackGround") Undo.DestroyObjectImmediate(tr.gameObject);
            }
        }

        // 背景（角の丸い、黒の半透明）。文字の長さに合わせて横に伸びる
        GameObject bg = new GameObject("Hint_BackGround", typeof(RectTransform), typeof(CanvasRenderer), typeof(Image),
            typeof(HorizontalLayoutGroup), typeof(ContentSizeFitter));
        Undo.RegisterCreatedObjectUndo(bg, "Create Hint");
        bg.layer = ui.gameObject.layer;
        RectTransform br = bg.GetComponent<RectTransform>();
        br.SetParent(ui, false);
        br.SetAsLastSibling();
        br.anchorMin = br.anchorMax = new Vector2(0.5f, 0.5f);
        br.pivot = new Vector2(0.5f, 0f);   // 物の上に乗るように、下の真ん中を基準にする
        br.anchoredPosition = Vector2.zero;

        Image img = bg.GetComponent<Image>();
        img.sprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Background.psd");
        img.type = Image.Type.Sliced;
        img.color = new Color(0f, 0f, 0f, 0.65f);
        img.raycastTarget = false;

        HorizontalLayoutGroup h = bg.GetComponent<HorizontalLayoutGroup>();
        h.padding = new RectOffset(40, 40, 12, 12);
        h.childAlignment = TextAnchor.MiddleCenter;
        h.childControlWidth = true;
        h.childControlHeight = true;
        h.childForceExpandWidth = false;
        h.childForceExpandHeight = false;

        ContentSizeFitter fit = bg.GetComponent<ContentSizeFitter>();
        fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
        fit.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

        // 文字（白・中央）
        GameObject txt = new GameObject("Hint_Text", typeof(RectTransform), typeof(CanvasRenderer), typeof(Text));
        txt.layer = bg.layer;
        txt.transform.SetParent(bg.transform, false);
        Text t = txt.GetComponent<Text>();
        SerializedObject mso = new SerializedObject(manager);
        Text title = mso.FindProperty("titleText").objectReferenceValue as Text;
        t.font = title != null && title.font != null ? title.font : Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        t.fontSize = 30;
        t.alignment = TextAnchor.MiddleCenter;
        t.horizontalOverflow = HorizontalWrapMode.Overflow;
        t.verticalOverflow = VerticalWrapMode.Overflow;
        t.color = Color.white;
        t.raycastTarget = false;
        t.text = "看板を調べてみよう";
        Shadow sh = txt.AddComponent<Shadow>();
        sh.effectColor = new Color(0f, 0f, 0f, 0.6f);
        sh.effectDistance = new Vector2(2f, -2f);

        // TutorialManager につなぐ
        mso.FindProperty("hintRoot").objectReferenceValue = br;
        mso.FindProperty("hintText").objectReferenceValue = t;
        mso.ApplyModifiedProperties();

        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        Selection.activeGameObject = bg;
        Debug.Log("[TutorialSetup] ヒントの文字を作りました: " + bg.name);
    }

    /// <summary>
    /// 床の輪（table_position）と、お客さんの見張り役を付ける
    /// </summary>
    [MenuItem("Tools/Tutorial/ミッションの部品を付ける")]
    private static void AddMissionParts()
    {
        TutorialManager manager = null;
        foreach (GameObject root in SceneManager.GetActiveScene().GetRootGameObjects())
        {
            manager = root.GetComponentInChildren<TutorialManager>(true);
            if (manager != null) break;
        }
        if (manager == null) { Debug.LogError("[TutorialSetup] TutorialManager がありません"); return; }

        // お客さんの見張り役
        if (manager.GetComponent<TutorialCustomerWatcher>() == null)
            Undo.AddComponent<TutorialCustomerWatcher>(manager.gameObject);

        // table_position の光らせる物（床の輪）に、入ったらクリアの部品を付ける
        string log = "";
        SerializedObject so = new SerializedObject(manager);
        SerializedProperty steps = so.FindProperty("steps");
        for (int i = 0; i < steps.arraySize; i++)
        {
            SerializedProperty tasks = steps.GetArrayElementAtIndex(i).FindPropertyRelative("tasks");
            for (int j = 0; j < tasks.arraySize; j++)
            {
                SerializedProperty task = tasks.GetArrayElementAtIndex(j);
                string id = task.FindPropertyRelative("id").stringValue;
                if (id != "table_position") continue;

                SerializedProperty targets = task.FindPropertyRelative("targets");
                for (int k = 0; k < targets.arraySize; k++)
                {
                    GameObject go = targets.GetArrayElementAtIndex(k).objectReferenceValue as GameObject;
                    if (go == null) continue;
                    Collider col = go.GetComponentInChildren<Collider>(true);
                    GameObject host = col != null ? col.gameObject : go;
                    if (host.GetComponent<TutorialTrigger>() == null) Undo.AddComponent<TutorialTrigger>(host);
                    log += " 輪=" + host.name + (col != null ? "" : "（コライダーなし）");
                }
            }
        }

        EditorSceneManager.MarkSceneDirty(manager.gameObject.scene);
        Debug.Log("[TutorialSetup] ミッションの部品を付けました: 見張り役=" + manager.name + log);
    }
}
