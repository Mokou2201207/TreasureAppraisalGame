/// <summary>
/// ゲームオーバーで最初からやり直すときに、シーンをまたいで残っている情報を元に戻す※AI担当
/// どこからでも GameRestart.ResetForNewGame(); の1行で呼べる
/// （お金・日にちなどのマネージャーは、それぞれのスクリプトで戻している）
/// </summary>
public static class GameRestart
{
    /// <summary>
    /// 最初からやり直す準備をする
    /// </summary>
    public static void ResetForNewGame()
    {
        // お店の人：1日目から数え直す
        ShopkeeperVisit.ResetAll();

        // お店の並び：次に開いたときに決め直す
        ShopCardSpawner.ResetAll();

        // 持っているカード：全部なくして、持てる枚数も最初に戻す
        ShopItemBag.Clear();
        ShopItemBag.Capacity = 3;

        // 歓迎の言葉とチュートリアルの確認は、もう出さない
        TutorialMasage.SkipNextWelcome();
    }
}
