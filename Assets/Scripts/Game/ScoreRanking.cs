using System.Collections.Generic;
using SymphonyFramework.ManuscriptModule;
using UnityEngine;

/// <summary>
///     スコアランキングの読み込みと記録の追加をまとめたクラス。
///     保存先は Symphony Framework のセーブ機能（Manuscript）。
/// </summary>
public static class ScoreRanking
{
    /// <summary>ランキングに残す件数。</summary>
    public const int MaxCount = 5;

    /// <summary>
    ///     保存されているスコアを、高い順のリストで読み込む。
    ///     読み込めなかったときは空のリストを返す。
    /// </summary>
    public static async Awaitable<List<int>> LoadScoresAsync()
    {
        ScoreRankingData data = await LoadDataAsync();
        if (data == null)
        {
            return new List<int>();
        }

        return new List<int>(data.Scores);
    }

    /// <summary>
    ///     スコアをランキングに追加して保存する。
    ///     戻り値は、追加したスコアの順位（0 が1位）。ランク外なら -1。
    /// </summary>
    public static async Awaitable<int> AddScoreAsync(int score)
    {
        ScoreRankingData data = await LoadDataAsync();
        if (data == null)
        {
            return -1;
        }

        // 高い順に並んでいるので、自分より低いスコアが最初に出てくる場所に入れる。
        // 同じスコアのときは、前からある記録を上にする。
        int rank = data.Scores.Count;
        for (int i = 0; i < data.Scores.Count; i++)
        {
            if (score > data.Scores[i])
            {
                rank = i;
                break;
            }
        }

        if (rank >= MaxCount)
        {
            return -1;
        }

        data.Scores.Insert(rank, score);

        // 6位以下になった記録を消す。
        while (data.Scores.Count > MaxCount)
        {
            data.Scores.RemoveAt(data.Scores.Count - 1);
        }

        try
        {
            await Manuscript.SaveAsync<ScoreRankingData>();
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"スコアランキングを保存できませんでした：{e.Message}");
        }

        return rank;
    }

    private static async Awaitable<ScoreRankingData> LoadDataAsync()
    {
        try
        {
            ScoreRankingData data = await Manuscript.LoadAsync<ScoreRankingData>();
            if (data.Scores == null)
            {
                data.Scores = new List<int>();
            }

            return data;
        }
        catch (System.Exception e)
        {
            Debug.LogWarning($"スコアランキングを読み込めませんでした：{e.Message}");
            return null;
        }
    }
}
