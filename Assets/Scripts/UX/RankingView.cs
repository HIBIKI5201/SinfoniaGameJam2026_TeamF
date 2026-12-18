using System.Collections.Generic;
using System.Text;
using TMPro;
using UnityEngine;

/// <summary>
///     スコアランキングを1つのテキストに表示する。
///     タイトル画面では読み込んですぐ表示し、リザルト画面では ResultView から表示する。
/// </summary>
public class RankingView : MonoBehaviour
{
    [SerializeField, Tooltip("ランキングを書き込むテキスト（1位〜5位を改行で並べる）")]
    private TMP_Text _rankingText;

    [SerializeField, Tooltip("見出し。空なら出さない")]
    private string _title = "RANKING";

    [SerializeField, Tooltip("オンなら、Start で保存された記録を読み込んで表示する（タイトル画面用）")]
    private bool _loadOnStart = true;

    [SerializeField, Tooltip("ふつうの行の色")]
    private Color _normalColor = Color.white;

    [SerializeField, Tooltip("今回の記録の行の色")]
    private Color _highlightColor = new Color(1f, 0.85f, 0.25f, 1f);

    private async void Start()
    {
        if (!_loadOnStart)
        {
            return;
        }

        List<int> scores = await ScoreRanking.LoadScoresAsync();

        // 読み込みのあいだにシーンが切り替わっていたら何もしない。
        if (this == null)
        {
            return;
        }

        Show(scores, -1);
    }

    /// <summary>
    ///     ランキングを表示する。highlightIndex の行（0 が1位）を目立たせる。-1 ならどの行も目立たせない。
    /// </summary>
    public void Show(List<int> scores, int highlightIndex)
    {
        if (_rankingText == null)
        {
            return;
        }

        StringBuilder builder = new StringBuilder();
        if (!string.IsNullOrEmpty(_title))
        {
            builder.AppendLine(_title);
        }

        for (int i = 0; i < ScoreRanking.MaxCount; i++)
        {
            string scoreLabel = i < scores.Count ? scores[i].ToString("N0") : "---";
            string line = $"{i + 1}位  {scoreLabel}";

            Color color = i == highlightIndex ? _highlightColor : _normalColor;
            string colorCode = ColorUtility.ToHtmlStringRGBA(color);
            builder.Append($"<color=#{colorCode}>{line}</color>");

            if (i < ScoreRanking.MaxCount - 1)
            {
                builder.AppendLine();
            }
        }

        _rankingText.text = builder.ToString();
    }

    /// <summary>
    ///     ランキングの表示・非表示を切り替える。
    /// </summary>
    public void SetVisible(bool visible)
    {
        gameObject.SetActive(visible);
    }
}
