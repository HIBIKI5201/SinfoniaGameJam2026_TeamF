using SymphonyFramework.FermataModule;
using UnityEngine;

/// <summary>
///     自機のHP・被弾後の無敵時間・点滅・回復を管理する。
/// </summary>
public class PlayerHealth : MonoBehaviour
{
    // 無敵中に点滅を切り替える間隔（秒）。
    private const float BlinkInterval = 0.08f;

    [SerializeField, Tooltip("最大HPや無敵時間、当たり判定の大きさの設定")]
    private PlayerData _playerData;

    [SerializeField, Tooltip("無敵中に点滅させる見た目")]
    private SpriteRenderer _spriteRenderer;

    [SerializeField, Tooltip("敵との当たり判定に使うトリガー（大きさを PlayerData に合わせる）")]
    private BoxCollider2D _hitBoxCollider;

    [SerializeField, Tooltip("ゲーム終了後にHPを変えないための参照")]
    private GameSession _gameSession;

    [SerializeField, Tooltip("ダッシュの無敵状態を読むための参照")]
    private PlayerDash _playerDash;

    [SerializeField, Tooltip("被弾の演出を再生する演出プレイヤー")]
    private FeedbackPlayer _feedbackPlayer;

    private int _currentHp;
    private float _invincibleRemaining;
    private float _blinkTimer;

    /// <summary>現在のHP。</summary>
    public int CurrentHp => _currentHp;

    /// <summary>最大HP。</summary>
    public int MaxHp => _playerData != null ? _playerData.MaxHp : 0;

    /// <summary>いま無敵中か（被弾後の無敵、またはダッシュの無敵）。</summary>
    public bool IsInvincible => _invincibleRemaining > 0f || (_playerDash != null && _playerDash.IsDashInvincible);

    /// <summary>被弾後の無敵時間が残っているか。</summary>
    public bool IsDamageInvincible => _invincibleRemaining > 0f;

    /// <summary>HP が 0 になったか。</summary>
    public bool IsDead => _currentHp <= 0;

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

        _currentHp = MaxHp;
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
            SetSpriteVisible(true);
            return;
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
        TryTakeEnemyDamage(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryTakeEnemyDamage(other);
    }

    /// <summary>
    ///     ダメージを受ける。無敵中やゲーム終了後は何もしない。
    /// </summary>
    public void TakeDamage(int amount)
    {
        if (amount <= 0 || IsDead || IsInvincible)
        {
            return;
        }

        if (_gameSession != null && _gameSession.IsEnded)
        {
            return;
        }

        _currentHp = Mathf.Max(0, _currentHp - amount);
        if (_feedbackPlayer != null && _playerData != null)
        {
            _feedbackPlayer.Play(_playerData.DamageFeedback, transform.position);
        }

        if (_currentHp > 0 && _playerData != null)
        {
            _invincibleRemaining = _playerData.InvincibleDuration;
            _blinkTimer = 0f;
        }
        else
        {
            _invincibleRemaining = 0f;
            SetSpriteVisible(true);
        }
    }

    /// <summary>
    ///     HPを回復する。最大HPは超えない。
    /// </summary>
    public void Heal(int amount)
    {
        if (amount <= 0 || IsDead)
        {
            return;
        }

        if (_gameSession != null && _gameSession.IsEnded)
        {
            return;
        }

        _currentHp = Mathf.Min(MaxHp, _currentHp + amount);
    }

    private void TryTakeEnemyDamage(Collider2D other)
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        if (_gameSession != null && _gameSession.IsEnded)
        {
            return;
        }

        if (other.TryGetComponent(out Enemy enemy))
        {
            TakeDamage(enemy.ContactDamage);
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
