/// <summary>
///     1回のプレイが終わった理由。
/// </summary>
public enum GameEndReason
{
    /// <summary>まだ終わっていない。</summary>
    None,

    /// <summary>地球の中心に到達してクリアした。</summary>
    Clear,

    /// <summary>画面上端の提出期限に追いつかれた。</summary>
    Deadline,

    /// <summary>HP が 0 になった。</summary>
    OutOfHp,
}
