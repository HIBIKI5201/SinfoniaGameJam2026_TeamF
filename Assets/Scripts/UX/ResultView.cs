using System.Collections.Generic;
using SymphonyFramework.AttaccaModule;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
///     リザルト画面の表示とボタン操作を管理する。
///     PlayResult から結果を受け取り、「もう一度」「タイトルへ」でシーンを切り替える。
/// </summary>
public class ResultView : MonoBehaviour
{
    private const float TokyoTowerHeightMeters = 333f;

    [Header("演出")]
    [SerializeField, Tooltip("演出を再生する ResultAnimator（未設定なら即座に表示）")]
    private ResultAnimator _animator;

    [Header("表示")]
    [SerializeField, Tooltip("クリア／提出期限切れの見出し")]
    private TMP_Text _headlineText;

    [SerializeField, Tooltip("掘った深さ（km）")]
    private TMP_Text _depthText;

    [SerializeField, Tooltip("東京タワー換算のテキスト")]
    private TMP_Text _tokyoTowerText;

    [SerializeField, Tooltip("獲得スコアのテキスト")]
    private TMP_Text _scoreText;

    [SerializeField, Tooltip("クリアタイムとタイムボーナスのテキスト（なくても動く）。提出期限切れのときは空にする")]
    private TMP_Text _timeBonusText;

    [Header("ランキング")]
    [SerializeField, Tooltip("スコアランキングの表示（スコア演出のあとに出す）。RankingView の Load On Start はオフにする")]
    private RankingView _rankingView;

    [Header("ボタン")]
    [SerializeField, Tooltip("もう一度遊ぶボタン（最初に選択される）")]
    private Button _retryButton;

    [SerializeField, Tooltip("タイトルへ戻るボタン")]
    private Button _titleButton;

    [Header("シーン名")]
    [SerializeField, Tooltip("もう一度遊ぶときに読み込むシーン名")]
    private string _gameSceneName = "Game";

    [SerializeField, Tooltip("タイトルへ戻るときに読み込むシーン名")]
    private string _titleSceneName = "Cabbage.title";

    [Header("見出しの色")]
    [SerializeField, Tooltip("クリア時の見出しの色")]
    private Color _clearHeadlineColor = new Color(1f, 0.85f, 0.25f, 1f);

    [SerializeField, Tooltip("提出期限切れ時の見出しの色")]
    private Color _deadlineHeadlineColor = new Color(0.95f, 0.25f, 0.2f, 1f);

    private bool _isLoading;
    private List<int> _rankingScores;
    private int _rankIndex = -1;
    private bool _isRankingShown;

    private void Start()
    {
        // 万一ヒットストップ等で時間が止まったまま遷移しても、UIが動くように戻す。
        Time.timeScale = 1f;

        SetupButtons();

        bool isClear = PlayResult.IsClear || PlayResult.EndReason == GameEndReason.Clear;
        float depthKm = Mathf.Max(0f, PlayResult.DepthKm);
        int score = Mathf.Max(0, PlayResult.Score);

        SetTimeBonusDisplay(isClear, PlayResult.PlaySeconds, PlayResult.TimeBonus);

        if (_rankingView != null)
        {
            _rankingView.SetVisible(false);
        }

        _ = RegisterScoreAsync(score);

        if (_animator != null)
        {
            _animator.Play(isClear, depthKm, score);
        }
        else
        {
            SetHeadline(isClear);
            SetDepthDisplay(depthKm);
            SetScoreDisplay(score);
            SetButtonsInteractable(true);
            SelectInitialButton();
            ShowRanking();
        }
    }

    /// <summary>
    ///     今回のスコアをランキングに追加して保存し、順位を覚えておく。
    /// </summary>
    private async Awaitable RegisterScoreAsync(int score)
    {
        // Result シーンを直接開いたとき（プレイしていないとき）は記録しない。
        bool hasPlayed = PlayResult.EndReason != GameEndReason.None;
        int rankIndex = hasPlayed ? await ScoreRanking.AddScoreAsync(score) : -1;
        List<int> scores = await ScoreRanking.LoadScoresAsync();

        // 読み込みのあいだにシーンが切り替わっていたら何もしない。
        if (this == null)
        {
            return;
        }

        _rankIndex = rankIndex;
        _rankingScores = scores;

        // 演出が先にランキングを出していたら、ここで中身を書き込む。
        if (_isRankingShown && _rankingView != null)
        {
            _rankingView.Show(_rankingScores, _rankIndex);
        }
    }

    /// <summary>
    ///     ランキングを表示する。ResultAnimator がボタンを出すときに呼ぶ。
    /// </summary>
    public void ShowRanking()
    {
        if (_rankingView == null)
        {
            return;
        }

        _isRankingShown = true;
        _rankingView.SetVisible(true);
        if (_rankingScores != null)
        {
            _rankingView.Show(_rankingScores, _rankIndex);
        }
    }

    public void SetHeadline(bool isClear)
    {
        if (_headlineText == null) return;
        _headlineText.text = isClear ? "提出先、消滅。" : "提出期限切れ！";
        _headlineText.color = isClear ? _clearHeadlineColor : _deadlineHeadlineColor;
    }

    public void SetDepthDisplay(float depthKm)
    {
        float clampedDepth = Mathf.Max(0f, depthKm);
        int tokyoTowers = Mathf.RoundToInt(clampedDepth * 1000f / TokyoTowerHeightMeters);

        if (_depthText != null)
        {
            _depthText.text = $"{clampedDepth:N1} km";
        }

        if (_tokyoTowerText != null)
        {
            _tokyoTowerText.text = $"東京タワー 約 {tokyoTowers:N0} 個分";
        }
    }

    /// <summary>
    ///     クリアタイムとタイムボーナスを表示する。クリアしていないときは何も出さない。
    /// </summary>
    public void SetTimeBonusDisplay(bool isClear, float playSeconds, int timeBonus)
    {
        if (_timeBonusText == null)
        {
            return;
        }

        if (!isClear)
        {
            _timeBonusText.text = string.Empty;
            return;
        }

        int totalSeconds = Mathf.FloorToInt(Mathf.Max(0f, playSeconds));
        int minutes = totalSeconds / 60;
        int seconds = totalSeconds % 60;
        _timeBonusText.text = $"クリアタイム {minutes}:{seconds:00}  タイムボーナス +{timeBonus:N0}";
    }

    public void SetScoreDisplay(int score)
    {
        if (_scoreText != null)
        {
            _scoreText.text = $"{Mathf.Max(0, score):N0}";
        }
    }

    public void SetButtonsInteractable(bool interactable)
    {
        if (_retryButton != null)
        {
            _retryButton.interactable = interactable;
        }

        if (_titleButton != null)
        {
            _titleButton.interactable = interactable;
        }
    }

    public void SelectInitialButton()
    {
        if (_retryButton != null && EventSystem.current != null)
        {
            EventSystem.current.SetSelectedGameObject(_retryButton.gameObject);
        }
    }

    private void SetupButtons()
    {
        if (_retryButton != null)
        {
            _retryButton.onClick.AddListener(OnRetryClicked);
        }

        if (_titleButton != null)
        {
            _titleButton.onClick.AddListener(OnTitleClicked);
        }
    }

    public void OnRetryClicked()
    {
        LoadSceneOnce(_gameSceneName);
    }

    public void OnTitleClicked()
    {
        LoadSceneOnce(_titleSceneName);
    }

    private async void LoadSceneOnce(string sceneName)
    {
        // 連打しても、読み込みは1回だけにする。
        if (_isLoading) return;
        _isLoading = true;

        if (_animator != null)
        {
            _animator.PlaySubmitSe();
        }

        await Attacca.LoadAsync(sceneName, mode: LoadSceneMode.Single);
    }
}
