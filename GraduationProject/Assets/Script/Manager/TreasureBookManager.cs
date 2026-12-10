using System.Collections;
using System.Collections.Generic;
using UnityEngine;
/// <summary>
/// 図鑑の情報や更新処理を管理するクラス
/// </summary>
public class TreasureBookManager : MonoBehaviour
{
    private static TreasureBookManager instance;

    ///インスタンス化（シーンに置いていなくても、最初に使ったときに自動で作る）
    public static TreasureBookManager Instance
    {
        get
        {
            if (instance == null)
            {
                instance = new GameObject("TreasureBookManager").AddComponent<TreasureBookManager>();
            }
            return instance;
        }
    }

    //買った情報を入れておく箱（例：「古い壺_Img_BackGround」）
    private HashSet<string> unlocked = new HashSet<string>();

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }
        instance = this;

        //シーンを移動しても、買った情報を忘れないようにする
        transform.SetParent(null);
        DontDestroyOnLoad(gameObject);
    }

    //解放する。
    public void Unlock(string key)
    {
        unlocked.Add(key);
    }

    //解放済みか調べる。
    public bool IsUnlocked(string key)
    {
        return unlocked.Contains(key);
    }
}
