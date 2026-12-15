using System.Collections.Generic;

/// <summary>
///     1回のプレイの結果。Game シーンで書き込み、Result シーンで読む。
/// </summary>
public static class PlayResult
{
    /// <summary>
    ///     掘り終わった地面の形。地表から順に、区切り1つ分ずつ入っている。
    ///     粒は、いちばん下の行の左端から順に並ぶ（画像と同じ並び）。
    /// </summary>
    public static readonly List<CellType[]> DugChunks = new List<CellType[]>();

    /// <summary>
    ///     前のプレイの結果を消す。プレイを始めるときに呼ぶ。
    /// </summary>
    public static void Clear()
    {
        DugChunks.Clear();
    }
}
