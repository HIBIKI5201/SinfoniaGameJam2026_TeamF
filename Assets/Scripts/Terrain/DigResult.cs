/// <summary>
///     1回削って、何がどれだけ壊れたか。
/// </summary>
public struct DigResult
{
    /// <summary>壊れた土の粒の数。</summary>
    public int SoilCount;

    /// <summary>壊れた岩の粒の数。</summary>
    public int RockCount;

    /// <summary>壊れた鉱石の粒の数。スコアに使う。</summary>
    public int OreCount;

    /// <summary>はじけた鉱石のかたまりの数。成長とダッシュ短縮に使う。</summary>
    public int OreLumpCount;
}
