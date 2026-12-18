using SymphonyFramework.AttaccaModule;
using SymphonyFramework.FermataModule;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
///     1回のプレイの進行・スコア・終了判定・Result シーンへの遷移を管理する。
///     ScrollRig と PlayerMover が動いたあとに、クリアとゲームオーバーを判定する。
/// </summary>
[DefaultExecutionOrder(100)]
public class GameSession : MonoBehaviour
{
    private const string ResultSceneName = "Result";
    private const float EndTransitionDuration = 1f;

    [Header("データ")]
    [SerializeField, Tooltip("ステージの長さなどのスクロール設定")]
    private ScrollData _scrollData;

    [SerializeField, Tooltip("ダッシュのクールタイム短縮などの自機設定")]
    private PlayerData _playerData;

    [SerializeField, Tooltip("土ブロックの設定（スコア計算用）")]
    private BlockData _soilBlock;

    [SerializeField, Tooltip("岩ブロックの設定（スコア計算用）")]
    private BlockData _rockBlock;

    [SerializeField, Tooltip("鉱石ブロックの設定（スコア計算用）")]
    private BlockData _oreBlock;

    [Header("シーン内の参照")]
    [SerializeField, Tooltip("画面のスクロール")]
    private ScrollRig _scrollRig;

    [SerializeField, Tooltip("自機の移動")]
    private PlayerMover _playerMover;

    [SerializeField, Tooltip("自機のショット")]
    private PlayerShooter _playerShooter;

    [SerializeField, Tooltip("自機の敵との接触")]
    private PlayerContact _playerContact;

    [SerializeField, Tooltip("自機の成長")]
    private PlayerGrowth _playerGrowth;

    [SerializeField, Tooltip("自機のダッシュ")]
    private PlayerDash _playerDash;

    [SerializeField, Tooltip("敵の出現管理")]
    private EnemySpawner _enemySpawner;

    [SerializeField, Tooltip("掘った跡を記録する地形")]
    private TerrainGrid _terrain;

    [SerializeField, Tooltip("クリア時に画面を白く光らせるための仮のオーバーレイ")]
    private SpriteRenderer _clearFlashRenderer;

    [SerializeField, Tooltip("破片・SE・揺れ・ヒットストップを再生する演出プレイヤー")]
    private FeedbackPlayer _feedbackPlayer;

    [Header("ゴール演出")]
    [SerializeField, Tooltip("ゴール地点に表示する地球の核")]
    private CoreView _coreView;

    [SerializeField, Tooltip("ゴール時の核の爆発演出")]
    private FeedbackData _coreExplosionFeedback;

    [SerializeField, Tooltip("提出期限に追いつかれたときの演出")]
    private FeedbackData _deadlineReachedFeedback;

    [SerializeField, Range(0f, 3f), Tooltip("核の爆発から画面が白くなり始めるまでの秒数")]
    private float _clearWhiteFadeDelay = 0.8f;

    [SerializeField, Range(0.1f, 3f), Tooltip("クリア時に画面が白くなるのにかける秒数")]
    private float _clearWhiteFadeDuration = 1f;

    [Header("開始カウントダウン")]
    [SerializeField, Range(0, 5), Tooltip("開始前にいくつから数えるか。0 ならカウントダウンなしですぐ始まる")]
    private int _countdownFrom = 3;

    [SerializeField, Range(0.2f, 2f), Tooltip("数字1つにかける秒数（消えたあとの溜めも含む）")]
    private float _countdownStepDuration = 1f;

    private int _score;
    private float _playSeconds;
    private int _timeBonus;
    private GameEndReason _endReason = GameEndReason.None;
    private float _endWaitTimer;
    private bool _hasRequestedResult;
    private bool _isStarted;
    private int _countdownNumber;
    private float _countdownTimer;

    /// <summary>カウントダウンが終わって、プレイが始まったか。</summary>
    public bool IsStarted => _isStarted;

    /// <summary>いま出す数字（3、2、1）。始まったあとは 0。</summary>
    public int CountdownNumber => _isStarted ? 0 : _countdownNumber;

    /// <summary>カウントダウンのあとから数えたプレイ時間（秒）。ポーズ中は数えない。</summary>
    public float PlaySeconds => _playSeconds;

    /// <summary>クリアしたときのタイムボーナス。クリア前と、提出期限切れのときは 0。</summary>
    public int TimeBonus => _timeBonus;

    /// <summary>現在のスコア。</summary>
    public int Score => _score;

    /// <summary>自機がいちばん深く進んだブロック数。</summary>
    public float DepthBlocks => _playerMover != null ? _playerMover.MaxDepthBlocks : 0f;

    /// <summary>自機がいちばん深く進んだ深さ（km）。6400km を超えない。</summary>
    public float DepthKm => _playerMover != null ? _playerMover.MaxDepthKm : 0f;

    /// <summary>現在のレベル（1 から始まる）。</summary>
    public int CurrentLevel => _playerGrowth != null ? _playerGrowth.CurrentLevel : 1;

    /// <summary>到達できる最大レベル。</summary>
    public int MaxLevel => _playerGrowth != null ? _playerGrowth.MaxLevel : 1;

    /// <summary>最大レベルに達しているか。</summary>
    public bool IsMaxLevel => _playerGrowth != null && _playerGrowth.IsMaxLevel;

    /// <summary>次のレベルまでにためた鉱石のかたまりの数（最大レベルでは 0）。</summary>
    public int CurrentOreProgress => _playerGrowth != null ? _playerGrowth.CurrentOreProgress : 0;

    /// <summary>1レベル上がるのに必要な鉱石のかたまりの数。</summary>
    public int OreLumpsPerLevel => _playerGrowth != null ? _playerGrowth.OreLumpsPerLevel : 0;

    /// <summary>次のレベルまでのたまり具合（0〜1。最大レベルでは 1）。</summary>
    public float LevelProgress => _playerGrowth != null ? _playerGrowth.LevelProgress : 0f;

    /// <summary>ダッシュのクールタイムのたまり具合（0〜1。1 で使える）。</summary>
    public float DashCooldownProgress => _playerDash != null ? _playerDash.CooldownProgress : 0f;

    /// <summary>ダッシュのクールタイムの残り秒数。</summary>
    public float DashCooldownRemaining => _playerDash != null ? _playerDash.CooldownRemaining : 0f;

    /// <summary>いまダッシュを使えるか。</summary>
    public bool CanDash => _playerDash != null && _playerDash.CanDash;

    /// <summary>プレイが終わった理由。終了前は None。</summary>
    public GameEndReason EndReason => _endReason;

    /// <summary>プレイが終了したか（クリア・ゲームオーバー共通）。</summary>
    public bool IsEnded => _endReason != GameEndReason.None;

    /// <summary>地球の中心に到達してクリアしたか。</summary>
    public bool IsClear => _endReason == GameEndReason.Clear;

    /// <summary>ゲームオーバーになったか。</summary>
    public bool IsGameOver => IsEnded && !IsClear;

    /// <summary>シーン内の ScrollRig。</summary>
    public ScrollRig ScrollRig => _scrollRig;

    /// <summary>シーン内の PlayerMover。</summary>
    public PlayerMover PlayerMover => _playerMover;

    /// <summary>シーン内の PlayerContact。</summary>
    public PlayerContact PlayerContact => _playerContact;

    /// <summary>シーン内の PlayerGrowth。</summary>
    public PlayerGrowth PlayerGrowth => _playerGrowth;

    /// <summary>シーン内の PlayerDash。</summary>
    public PlayerDash PlayerDash => _playerDash;

    private void Awake()
    {
        if (_clearFlashRenderer != null)
        {
            Color color = _clearFlashRenderer.color;
            color.a = 0f;
            _clearFlashRenderer.color = color;
        }

        if (_countdownFrom <= 0)
        {
            _isStarted = true;
            _countdownNumber = 0;
            SetGameplayComponentsEnabled(true);
        }
        else
        {
            _isStarted = false;
            _countdownNumber = _countdownFrom;
            _countdownTimer = _countdownStepDuration;
            SetGameplayComponentsEnabled(false);
        }
    }

    private void Update()
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        if (IsEnded)
        {
            UpdateEndTransition();
            return;
        }

        if (!_isStarted)
        {
            UpdateCountdown();
            return;
        }

        _playSeconds += Time.deltaTime;

        if (_scrollData != null && _playerMover != null && _playerMover.MaxDepthBlocks >= _scrollData.StageLengthInBlocks)
        {
            EndGame(GameEndReason.Clear);
            return;
        }

        bool reachedTop = _scrollRig != null && _playerMover != null && _playerMover.HitBoxTopY >= _scrollRig.DeadlineY;
        if (reachedTop)
        {
            EndGame(GameEndReason.Deadline);
        }
    }

    /// <summary>
    ///     地面を削った結果から、スコア・成長・ダッシュのクールタイム短縮と破片演出を反映する。
    ///     弾、敵の爆発、ダッシュで削ったときだけ呼ぶ。
    /// </summary>
    public void ApplyDigResult(DigResult result, Vector2 position)
    {
        if (!IsStarted || IsEnded)
        {
            return;
        }

        int gainedScore = 0;
        if (_soilBlock != null)
        {
            gainedScore += result.SoilCount * _soilBlock.ScorePerCell;
        }

        if (_rockBlock != null)
        {
            gainedScore += result.RockCount * _rockBlock.ScorePerCell;
        }

        if (_oreBlock != null)
        {
            gainedScore += result.OreCount * _oreBlock.ScorePerCell;
        }

        if (gainedScore > 0)
        {
            _score += gainedScore;
        }

        if (result.OreLumpCount > 0)
        {
            if (_playerGrowth != null)
            {
                _playerGrowth.AddOreLumps(result.OreLumpCount);
            }

            if (_playerDash != null && _playerData != null)
            {
                float reduction = result.OreLumpCount * _playerData.DashCooldownReductionPerOreLump;
                _playerDash.ReduceCooldown(reduction);
            }
        }

        PlayDigFeedback(result, position);
    }

    private void PlayDigFeedback(DigResult result, Vector2 position)
    {
        if (_feedbackPlayer == null)
        {
            return;
        }

        if (result.SoilCount > 0 && _soilBlock != null)
        {
            _feedbackPlayer.Play(_soilBlock.BreakFeedback, position);
        }

        if (result.RockCount > 0 && _rockBlock != null)
        {
            _feedbackPlayer.Play(_rockBlock.BreakFeedback, position);
        }

        if (result.OreCount > 0 && _oreBlock != null)
        {
            _feedbackPlayer.Play(_oreBlock.BreakFeedback, position);
        }
    }

    /// <summary>
    ///     敵を倒したときなどのスコアを加算する。
    /// </summary>
    public void AddScore(int points)
    {
        if (!IsStarted || IsEnded || points <= 0)
        {
            return;
        }

        _score += points;
    }

    private void EndGame(GameEndReason reason)
    {
        if (IsEnded || reason == GameEndReason.None)
        {
            return;
        }

        _endReason = reason;
        _endWaitTimer = 0f;
        _hasRequestedResult = false;

        if (_playerDash != null)
        {
            _playerDash.StopDash();
        }

        SetGameplayComponentsEnabled(false);

        if (_terrain != null)
        {
            _terrain.RecordRemainingChunks();
        }

        if (_feedbackPlayer != null)
        {
            _feedbackPlayer.ClearHitStop();
            if (reason == GameEndReason.Clear)
            {
                Vector3 explosionPosition = _coreView != null
                    ? _coreView.transform.position
                    : (_playerMover != null ? _playerMover.transform.position : Vector3.zero);
                _feedbackPlayer.Play(_coreExplosionFeedback, explosionPosition);
            }
            else if (reason == GameEndReason.Deadline)
            {
                Vector3 reachedPosition = _playerMover != null ? _playerMover.transform.position : Vector3.zero;
                _feedbackPlayer.Play(_deadlineReachedFeedback, reachedPosition);
            }
        }

        if (reason == GameEndReason.Clear && _coreView != null)
        {
            _coreView.Explode();
        }

        // 早くクリアしたほど、タイムボーナスを足す。提出期限切れのときは足さない。
        if (reason == GameEndReason.Clear && _scrollData != null)
        {
            _timeBonus = _scrollData.GetTimeBonus(_playSeconds);
            _score += _timeBonus;
        }

        PlayResult.Score = _score;
        PlayResult.PlaySeconds = _playSeconds;
        PlayResult.TimeBonus = _timeBonus;
        PlayResult.DepthKm = DepthKm;
        PlayResult.IsClear = IsClear;
        PlayResult.EndReason = _endReason;

        string label = reason switch
        {
            GameEndReason.Clear => "クリア",
            GameEndReason.Deadline => "ゲームオーバー（提出期限切れ）",
            _ => "終了",
        };
        Debug.Log($"{label}：スコア {_score}（タイムボーナス {_timeBonus}） / 時間 {_playSeconds:F1} 秒 / 到達深さ {DepthKm:F1} km（{DepthBlocks:F1} ブロック）");
    }

    private void UpdateEndTransition()
    {
        _endWaitTimer += Time.deltaTime;

        if (IsClear)
        {
            float fadeDuration = Mathf.Max(0.01f, _clearWhiteFadeDuration);
            float fadeElapsed = _endWaitTimer - _clearWhiteFadeDelay;

            if (_clearFlashRenderer != null)
            {
                Color color = _clearFlashRenderer.color;
                color.a = fadeElapsed <= 0f ? 0f : Mathf.Clamp01(fadeElapsed / fadeDuration);
                _clearFlashRenderer.color = color;
            }

            float totalClearDuration = _clearWhiteFadeDelay + fadeDuration;
            if (_endWaitTimer >= totalClearDuration && !_hasRequestedResult)
            {
                _hasRequestedResult = true;
                _ = Attacca.LoadAsync(ResultSceneName, mode: LoadSceneMode.Single);
            }

            return;
        }

        if (_endWaitTimer >= EndTransitionDuration && !_hasRequestedResult)
        {
            _hasRequestedResult = true;
            _ = Attacca.LoadAsync(ResultSceneName, mode: LoadSceneMode.Single);
        }
    }

    private void UpdateCountdown()
    {
        _countdownTimer -= Time.deltaTime;
        while (_countdownTimer <= 0f)
        {
            _countdownNumber--;
            if (_countdownNumber <= 0)
            {
                _countdownNumber = 0;
                _isStarted = true;
                SetGameplayComponentsEnabled(true);
                return;
            }

            _countdownTimer += _countdownStepDuration;
        }
    }

    private void SetGameplayComponentsEnabled(bool enabled)
    {
        if (_scrollRig != null)
        {
            _scrollRig.enabled = enabled;
        }

        if (_playerMover != null)
        {
            _playerMover.enabled = enabled;
        }

        if (_playerDash != null)
        {
            _playerDash.enabled = enabled;
        }

        if (_playerShooter != null)
        {
            _playerShooter.enabled = enabled;
        }

        if (_enemySpawner != null)
        {
            _enemySpawner.enabled = enabled;
        }
    }
}
