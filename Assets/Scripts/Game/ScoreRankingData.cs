using System;
using System.Collections.Generic;
using SymphonyFramework.ManuscriptModule;

/// <summary>
///     スコアランキングのセーブデータ。
///     Symphony Framework のセーブ機能（Manuscript）で、この端末の中に保存する。
/// </summary>
[Serializable]
public class ScoreRankingData : Content
{
    /// <summary>スコアの高い順に並んだ記録。最大 ScoreRanking.MaxCount 件。</summary>
    public List<int> Scores = new List<int>();
}
