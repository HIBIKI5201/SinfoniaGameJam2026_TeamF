using System.Collections.Generic;

/// <summary>
///     1回のプレイの結果。Game シーンで書き込み、Result シーンで読む。
/// </summary>
public static class PlayResult
{
    /// <summary>
    ///     掘り終わった地面の形。浅い所から順に、区切り1つ分ずつ入っている。
    ///     粒は、いちばん下の行の左端から順に並ぶ（画像と同じ並び）。
    /// </summary>
    public static readonly List<CellType[]> DugChunks = new List<CellType[]>();

    /// <summary>
    ///     DugChunks の先頭が、地表から数えて何番目の区切りか。ふつうは 0（地表）。
    ///     途中の深さから始めたときも、正しい深さに表示できるように残す。
    /// </summary>
    public static int FirstChunkNumber { get; set; }

    /// <summary>獲得したスコア。</summary>
    public static int Score { get; set; }

    /// <summary>カウントダウンのあとから終わるまでにかかった秒数（ポーズ中は数えない）。</summary>
    public static float PlaySeconds { get; set; }

    /// <summary>クリアしたときのタイムボーナス。Score にはすでに足してある。</summary>
    public static int TimeBonus { get; set; }

    /// <summary>いちばん深く進んだ深さ（km）。</summary>
    public static float DepthKm { get; set; }

    /// <summary>地球の中心（ゴール）に到達してクリアしたか。</summary>
    public static bool IsClear { get; set; }

    /// <summary>プレイが終わった理由。</summary>
    public static GameEndReason EndReason { get; set; }

    /// <summary>
    ///     前のプレイの結果を消す。プレイを始めるときに呼ぶ。
    /// </summary>
    public static void Clear()
    {
        DugChunks.Clear();
        FirstChunkNumber = 0;
        Score = 0;
        PlaySeconds = 0f;
        TimeBonus = 0;
        DepthKm = 0f;
        IsClear = false;
        EndReason = GameEndReason.None;
    }
}
