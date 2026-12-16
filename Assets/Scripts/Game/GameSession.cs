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

    [SerializeField, Tooltip("回復に必要な鉱石のかたまり数などの自機設定")]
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

    [SerializeField, Tooltip("自機のHP")]
    private PlayerHealth _playerHealth;

    [SerializeField, Tooltip("敵の出現管理")]
    private EnemySpawner _enemySpawner;

    [SerializeField, Tooltip("掘った跡を記録する地形")]
    private TerrainGrid _terrain;

    [SerializeField, Tooltip("クリア時に画面を白く光らせるための仮のオーバーレイ")]
    private SpriteRenderer _clearFlashRenderer;

    private int _score;
    private int _oreLumpProgress;
    private bool _isEnded;
    private bool _isClear;
    private float _endWaitTimer;
    private bool _hasRequestedResult;

    /// <summary>現在のスコア。</summary>
    public int Score => _score;

    /// <summary>自機がいちばん深く進んだブロック数。</summary>
    public float DepthBlocks => _playerMover != null ? _playerMover.MaxDepthBlocks : 0f;

    /// <summary>自機がいちばん深く進んだ深さ（km）。6400km を超えない。</summary>
    public float DepthKm => _playerMover != null ? _playerMover.MaxDepthKm : 0f;

    /// <summary>現在のHP。</summary>
    public int CurrentHp => _playerHealth != null ? _playerHealth.CurrentHp : 0;

    /// <summary>最大HP。</summary>
    public int MaxHp => _playerHealth != null ? _playerHealth.MaxHp : 0;

    /// <summary>プレイが終了したか（クリア・ゲームオーバー共通）。</summary>
    public bool IsEnded => _isEnded;

    /// <summary>地球の中心に到達してクリアしたか。</summary>
    public bool IsClear => _isClear;

    /// <summary>ゲームオーバーになったか。</summary>
    public bool IsGameOver => _isEnded && !_isClear;

    /// <summary>シーン内の ScrollRig。</summary>
    public ScrollRig ScrollRig => _scrollRig;

    /// <summary>シーン内の PlayerMover。</summary>
    public PlayerMover PlayerMover => _playerMover;

    /// <summary>シーン内の PlayerHealth。</summary>
    public PlayerHealth PlayerHealth => _playerHealth;

    private void Awake()
    {
        if (_clearFlashRenderer != null)
        {
            Color color = _clearFlashRenderer.color;
            color.a = 0f;
            _clearFlashRenderer.color = color;
        }
    }

    private void Update()
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        if (_isEnded)
        {
            UpdateEndTransition();
            return;
        }

        if (_scrollData != null && _playerMover != null && _playerMover.MaxDepthBlocks >= _scrollData.StageLengthInBlocks)
        {
            EndGame(isClear: true);
            return;
        }

        bool reachedTop = _scrollRig != null && _playerMover != null && _playerMover.HitBoxTopY >= _scrollRig.ScreenTopY;
        bool isDead = _playerHealth != null && _playerHealth.IsDead;
        if (reachedTop || isDead)
        {
            EndGame(isClear: false);
        }
    }

    /// <summary>
    ///     地面を削った結果から、スコアと鉱石によるHP回復を反映する。
    ///     弾が削ったときと、敵の爆発で削ったときだけ呼ぶ。
    /// </summary>
    public void ApplyDigResult(DigResult result)
    {
        if (_isEnded)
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

        if (result.OreLumpCount > 0 && _playerData != null && _playerHealth != null)
        {
            _oreLumpProgress += result.OreLumpCount;
            int requiredLumps = _playerData.OreLumpsPerHeal;
            if (requiredLumps > 0 && _oreLumpProgress >= requiredLumps)
            {
                int healAmount = _oreLumpProgress / requiredLumps;
                _oreLumpProgress %= requiredLumps;
                _playerHealth.Heal(healAmount);
            }
        }
    }

    /// <summary>
    ///     敵を倒したときなどのスコアを加算する。
    /// </summary>
    public void AddScore(int points)
    {
        if (_isEnded || points <= 0)
        {
            return;
        }

        _score += points;
    }

    private void EndGame(bool isClear)
    {
        if (_isEnded)
        {
            return;
        }

        _isEnded = true;
        _isClear = isClear;
        _endWaitTimer = 0f;
        _hasRequestedResult = false;

        if (_scrollRig != null)
        {
            _scrollRig.enabled = false;
        }

        if (_playerMover != null)
        {
            _playerMover.enabled = false;
        }

        if (_playerShooter != null)
        {
            _playerShooter.enabled = false;
        }

        if (_enemySpawner != null)
        {
            _enemySpawner.enabled = false;
        }

        if (_terrain != null)
        {
            _terrain.RecordRemainingChunks();
        }

        PlayResult.Score = _score;
        PlayResult.DepthKm = DepthKm;
        PlayResult.IsClear = _isClear;

        string label = _isClear ? "クリア" : "ゲームオーバー";
        Debug.Log($"{label}：スコア {_score} / 到達深さ {DepthKm:F1} km（{DepthBlocks:F1} ブロック）");
    }

    private void UpdateEndTransition()
    {
        _endWaitTimer += Time.deltaTime;

        if (_isClear && _clearFlashRenderer != null)
        {
            Color color = _clearFlashRenderer.color;
            color.a = Mathf.Clamp01(_endWaitTimer / EndTransitionDuration);
            _clearFlashRenderer.color = color;
        }

        if (_endWaitTimer >= EndTransitionDuration && !_hasRequestedResult)
        {
            _hasRequestedResult = true;
            _ = Attacca.LoadAsync(ResultSceneName, mode: LoadSceneMode.Single);
        }
    }
}
