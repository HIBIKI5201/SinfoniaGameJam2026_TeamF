using SymphonyFramework.FermataModule;
using UnityEngine;

/// <summary>
///     自機が敵に触れたときの罰（減速・ためた鉱石の消失・演出・無敵時間と点滅）を管理する。
/// </summary>
public class PlayerContact : MonoBehaviour
{
    // 無敵中に点滅を切り替える間隔（秒）。
    private const float BlinkInterval = 0.08f;

    [SerializeField, Tooltip("無敵時間・減速・当たり判定の大きさ・演出の設定")]
    private PlayerData _playerData;

    [SerializeField, Tooltip("無敵中に点滅させる見た目")]
    private SpriteRenderer _spriteRenderer;

    [SerializeField, Tooltip("敵との当たり判定に使うトリガー（大きさを PlayerData に合わせる）")]
    private BoxCollider2D _hitBoxCollider;

    [SerializeField, Tooltip("プレイ中かを調べる進行管理")]
    private GameSession _gameSession;

    [SerializeField, Tooltip("ダッシュの無敵状態を読むための参照")]
    private PlayerDash _playerDash;

    [SerializeField, Tooltip("敵に触れたときにためた鉱石を 0 にする成長管理")]
    private PlayerGrowth _playerGrowth;

    [SerializeField, Tooltip("敵に触れたときの演出を再生する演出プレイヤー")]
    private FeedbackPlayer _feedbackPlayer;

    private float _invincibleRemaining;
    private float _slowRemaining;
    private float _blinkTimer;

    /// <summary>いま無敵中か（接触後の無敵、またはダッシュの無敵）。</summary>
    public bool IsInvincible => _invincibleRemaining > 0f || (_playerDash != null && _playerDash.IsDashInvincible);

    /// <summary>敵に触れたあとの無敵時間が残っているか。</summary>
    public bool IsContactInvincible => _invincibleRemaining > 0f;

    /// <summary>敵に触れたあとの無敵の残り時間（秒）。</summary>
    public float InvincibleRemaining => _invincibleRemaining;

    /// <summary>敵に触れて減速しているか。</summary>
    public bool IsSlowed => _slowRemaining > 0f;

    /// <summary>減速の残り時間（秒）。</summary>
    public float SlowRemaining => _slowRemaining;

    /// <summary>通常移動に掛ける移動速度の倍率（減速中でなければ 1）。</summary>
    public float MoveSpeedMultiplier => _slowRemaining > 0f && _playerData != null
        ? _playerData.SlowSpeedMultiplier
        : 1f;

    private void Awake()
    {
        if (_spriteRenderer == null)
        {
            _spriteRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (_hitBoxCollider == null)
        {
            _hitBoxCollider = GetComponent<BoxCollider2D>();
        }

        if (_playerDash == null)
        {
            _playerDash = GetComponent<PlayerDash>();
        }

        if (_playerGrowth == null)
        {
            _playerGrowth = GetComponent<PlayerGrowth>();
        }

        SyncColliderSize();
    }

    private void Update()
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        SyncColliderSize();

        if (_gameSession != null && _gameSession.IsEnded)
        {
            _slowRemaining = 0f;
            _invincibleRemaining = 0f;
            SetSpriteVisible(true);
            return;
        }

        if (_slowRemaining > 0f)
        {
            _slowRemaining = Mathf.Max(0f, _slowRemaining - Time.deltaTime);
        }

        if (_invincibleRemaining <= 0f)
        {
            return;
        }

        _invincibleRemaining -= Time.deltaTime;
        if (_invincibleRemaining <= 0f)
        {
            _invincibleRemaining = 0f;
            SetSpriteVisible(true);
            return;
        }

        _blinkTimer += Time.deltaTime;
        if (_blinkTimer >= BlinkInterval)
        {
            _blinkTimer -= BlinkInterval;
            if (_spriteRenderer != null)
            {
                _spriteRenderer.enabled = !_spriteRenderer.enabled;
            }
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryHandleEnemyContact(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryHandleEnemyContact(other);
    }

    /// <summary>
    ///     敵に触れたときの罰を与える。無敵中やプレイ中でないときは何もしない。
    /// </summary>
    public void HandleEnemyContact()
    {
        if (IsInvincible || _playerData == null)
        {
            return;
        }

        if (_gameSession != null && (!_gameSession.IsStarted || _gameSession.IsEnded))
        {
            return;
        }

        _slowRemaining = _playerData.SlowDuration;
        int lostOreLumps = _playerGrowth != null ? _playerGrowth.ClearOreProgress() : 0;

        if (_feedbackPlayer != null)
        {
            _feedbackPlayer.Play(_playerData.DamageFeedback, transform.position);
            if (lostOreLumps > 0)
            {
                _feedbackPlayer.Play(_playerData.OreLostFeedback, transform.position);
            }
        }

        _invincibleRemaining = _playerData.InvincibleDuration;
        _blinkTimer = 0f;
    }

    private void TryHandleEnemyContact(Collider2D other)
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        if (_gameSession != null && (!_gameSession.IsStarted || _gameSession.IsEnded))
        {
            return;
        }

        if (other.TryGetComponent(out Enemy _))
        {
            HandleEnemyContact();
        }
    }

    private void SyncColliderSize()
    {
        if (_hitBoxCollider == null || _playerData == null)
        {
            return;
        }

        float size = _playerData.HitBoxSize;
        if (!Mathf.Approximately(_hitBoxCollider.size.x, size) || !Mathf.Approximately(_hitBoxCollider.size.y, size))
        {
            _hitBoxCollider.size = new Vector2(size, size);
        }
    }

    private void SetSpriteVisible(bool visible)
    {
        if (_spriteRenderer != null)
        {
            _spriteRenderer.enabled = visible;
        }
    }
}
