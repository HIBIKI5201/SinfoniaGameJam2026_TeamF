using SymphonyFramework.FermataModule;
using UnityEngine;

/// <summary>
///     地面を掘りながら画面を横切る敵。
///     HP が 0 になると爆発して周りの地面を大きく削る。
/// </summary>
public class Enemy : MonoBehaviour
{
    // プレイエリアの外へどれだけ出たら消すか（ブロック）。
    private const float OffscreenMargin = 1.5f;

    [SerializeField, Tooltip("HP・速さ・掘削・爆発の設定")]
    private EnemyData _enemyData;

    [SerializeField, Tooltip("被弾時に白く大きくする見た目（未設定なら子オブジェクトから取得）")]
    private SpriteRenderer _visualRenderer;

    private TerrainGrid _terrain;
    private ScrollRig _scrollRig;
    private GameSession _gameSession;
    private FeedbackPlayer _feedbackPlayer;

    private float _moveDirectionX = 1f;
    private int _currentHp;
    private float _distanceSinceLastDig;
    private bool _isDead;

    private Color _baseVisualColor = Color.white;
    private Vector3 _baseVisualScale = Vector3.one;
    private bool _hasBaseVisual;
    private float _hitFlashRemaining;

    // 次の弾を撃つまでの残り時間（撃てる位置にいる間だけ減らす）。
    private float _shotTimer;
    // 撃つ前の予告の残り時間（0 なら予告中ではない）。
    private float _shotWarningRemaining;

    /// <summary>現在のHP。</summary>
    public int CurrentHp => _currentHp;

    /// <summary>進んでいる横向き（左へ -1、右へ +1）。</summary>
    public float MoveDirectionX => _moveDirectionX;

    private void Awake()
    {
        _currentHp = _enemyData != null ? _enemyData.MaxHp : 1;
        CacheVisualDefaults();
    }

    /// <summary>
    ///     出現直後に向きと参照を設定する。
    /// </summary>
    public void Initialize(
        float moveDirectionX,
        TerrainGrid terrain,
        ScrollRig scrollRig,
        GameSession gameSession,
        FeedbackPlayer feedbackPlayer = null)
    {
        _moveDirectionX = moveDirectionX >= 0f ? 1f : -1f;
        _terrain = terrain;
        _scrollRig = scrollRig;
        _gameSession = gameSession;
        _feedbackPlayer = feedbackPlayer;
        _currentHp = _enemyData != null ? _enemyData.MaxHp : 1;
        _distanceSinceLastDig = 0f;
        _isDead = false;
        _shotTimer = _enemyData != null ? _enemyData.FirstShotDelay : 0f;
        _shotWarningRemaining = 0f;
        ResetHitFlash();
    }

    private void Update()
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        if (_isDead || _enemyData == null)
        {
            return;
        }

        if (_gameSession != null && _gameSession.IsEnded)
        {
            return;
        }

        UpdateHitFlash(Time.deltaTime);

        float scrollSpeed = _scrollRig != null ? _scrollRig.CurrentSpeed : 0f;
        float verticalSpeed = _enemyData.UpwardSpeedInScreen - scrollSpeed;
        Vector2 previousPosition = transform.position;
        Vector2 delta = new Vector2(_moveDirectionX * _enemyData.MoveSpeed, verticalSpeed) * Time.deltaTime;
        Vector2 nextPosition = previousPosition + delta;

        transform.position = new Vector3(nextPosition.x, nextPosition.y, transform.position.z);

        DigAlongPath(previousPosition, nextPosition, delta.magnitude);
        UpdateShooting(Time.deltaTime);

        if (IsOutOfBounds(transform.position))
        {
            Destroy(gameObject);
        }
    }

    /// <summary>
    ///     ダメージを受ける。HP が 0 以下になると爆発して消える。
    /// </summary>
    public void TakeDamage(int amount)
    {
        if (_isDead || amount <= 0 || _enemyData == null)
        {
            return;
        }

        if (_gameSession != null && _gameSession.IsEnded)
        {
            return;
        }

        _currentHp -= amount;
        if (_currentHp <= 0)
        {
            ExplodeAndDestroy();
            return;
        }

        StartHitFlash();
        if (_feedbackPlayer != null)
        {
            _feedbackPlayer.Play(_enemyData.HitFeedback, transform.position);
        }
    }

    private void DigAlongPath(Vector2 previousPosition, Vector2 nextPosition, float movedDistance)
    {
        if (_terrain == null || movedDistance <= 0f)
        {
            return;
        }

        float digRadius = _enemyData.DigRadius;
        if (digRadius <= 0f)
        {
            return;
        }

        float interval = _enemyData.DigIntervalDistance;
        Vector2 moveDirection = (nextPosition - previousPosition) / movedDistance;
        _distanceSinceLastDig += movedDistance;

        while (_distanceSinceLastDig >= interval)
        {
            _distanceSinceLastDig -= interval;
            Vector2 digPosition = nextPosition - moveDirection * _distanceSinceLastDig;
            // 敵が通って壊した鉱石は敵に取られるため、GameSession には渡さない。
            _terrain.Dig(digPosition, digRadius, _enemyData.DigPower);
        }
    }

    /// <summary>
    ///     撃つまでの時間を数え、予告のあとに自機へ向けて弾を1発撃つ。
    /// </summary>
    private void UpdateShooting(float deltaTime)
    {
        if (_enemyData.BulletPrefab == null || _gameSession == null || !_gameSession.IsStarted)
        {
            return;
        }

        PlayerContact player = _gameSession.PlayerContact;
        if (player == null)
        {
            return;
        }

        // 予告中：光ってふくらませ、終わったら撃つ。
        if (_shotWarningRemaining > 0f)
        {
            _shotWarningRemaining -= deltaTime;
            if (_shotWarningRemaining > 0f)
            {
                ShowShotWarning();
                return;
            }

            ResetHitFlash();
            _shotTimer = _enemyData.ShotInterval;
            // 予告のあいだに画面の外へ出たら撃たない。
            if (CanShoot())
            {
                Shoot(player.transform.position);
            }

            return;
        }

        // 画面の外や上の端の近くにいる間は、時間を数えない。
        if (!CanShoot())
        {
            return;
        }

        _shotTimer -= deltaTime;
        if (_shotTimer <= 0f)
        {
            _shotWarningRemaining = _enemyData.ShotWarningDuration;
            if (_shotWarningRemaining <= 0f)
            {
                _shotTimer = _enemyData.ShotInterval;
                Shoot(player.transform.position);
            }
        }
    }

    /// <summary>
    ///     いまの位置から弾を撃ってよいか。画面の中にいて、上の端の近くでないときだけ撃つ。
    /// </summary>
    private bool CanShoot()
    {
        if (_scrollRig == null)
        {
            return false;
        }

        Vector3 position = transform.position;
        float halfWidth = TerrainGrid.WidthInBlocks * 0.5f;
        if (position.x < -halfWidth || position.x > halfWidth)
        {
            return false;
        }

        if (position.y < _scrollRig.ScreenBottomY)
        {
            return false;
        }

        if (position.y > _scrollRig.ScreenTopY - _enemyData.NoShotTopMargin)
        {
            return false;
        }

        return true;
    }

    private void Shoot(Vector3 targetPosition)
    {
        Vector2 direction = targetPosition - transform.position;
        if (direction.sqrMagnitude < 0.0001f)
        {
            direction = Vector2.down;
        }

        EnemyBullet bullet = Instantiate(_enemyData.BulletPrefab, transform.position, Quaternion.identity);
        bullet.Launch(direction, _enemyData.BulletSpeed, _enemyData.BulletLifetime, _scrollRig, _gameSession);

        if (_feedbackPlayer != null)
        {
            _feedbackPlayer.Play(_enemyData.ShotFeedback, transform.position);
        }
    }

    /// <summary>
    ///     撃つ前の予告。予告の色に近づけながら、だんだん大きくする。
    /// </summary>
    private void ShowShotWarning()
    {
        CacheVisualDefaults();
        if (_visualRenderer == null || _enemyData.ShotWarningDuration <= 0f)
        {
            return;
        }

        // 0（予告の始まり）から 1（撃つ直前）まで進む値。
        float progress = 1f - _shotWarningRemaining / _enemyData.ShotWarningDuration;
        _visualRenderer.color = Color.Lerp(_baseVisualColor, _enemyData.ShotWarningColor, progress);
        float scale = Mathf.Lerp(1f, _enemyData.ShotWarningScaleMultiplier, progress);
        _visualRenderer.transform.localScale = _baseVisualScale * scale;
    }

    private bool IsOutOfBounds(Vector3 position)
    {
        float despawnX = TerrainGrid.WidthInBlocks * 0.5f + OffscreenMargin;
        if (_moveDirectionX > 0f && position.x > despawnX)
        {
            return true;
        }

        if (_moveDirectionX < 0f && position.x < -despawnX)
        {
            return true;
        }

        if (_scrollRig != null && position.y > _scrollRig.ScreenTopY + OffscreenMargin)
        {
            return true;
        }

        return false;
    }

    private void ExplodeAndDestroy()
    {
        _isDead = true;

        if (_feedbackPlayer != null)
        {
            _feedbackPlayer.Play(_enemyData.ExplodeFeedback, transform.position);
        }

        if (_terrain != null && _enemyData.ExplosionRadius > 0f)
        {
            DigResult result = _terrain.Dig(transform.position, _enemyData.ExplosionRadius, _enemyData.ExplosionPower);
            if (_gameSession != null)
            {
                // 爆発で壊した鉱石は、自機が撃ったときと同じようにスコア・成長・ダッシュ短縮へ反映する。
                _gameSession.ApplyDigResult(result, transform.position);
            }
        }

        if (_gameSession != null)
        {
            _gameSession.AddScore(_enemyData.Score);
        }

        Destroy(gameObject);
    }

    private void CacheVisualDefaults()
    {
        if (_visualRenderer == null)
        {
            _visualRenderer = GetComponentInChildren<SpriteRenderer>();
        }

        if (_visualRenderer != null && !_hasBaseVisual)
        {
            _baseVisualColor = _visualRenderer.color;
            _baseVisualScale = _visualRenderer.transform.localScale;
            _hasBaseVisual = true;
        }
    }

    private void StartHitFlash()
    {
        CacheVisualDefaults();
        if (_visualRenderer == null || _enemyData == null)
        {
            return;
        }

        _hitFlashRemaining = _enemyData.HitFlashDuration;
        _visualRenderer.color = Color.white;
        _visualRenderer.transform.localScale = _baseVisualScale * _enemyData.HitFlashScaleMultiplier;
    }

    private void UpdateHitFlash(float deltaTime)
    {
        if (_hitFlashRemaining <= 0f)
        {
            return;
        }

        _hitFlashRemaining -= deltaTime;
        if (_hitFlashRemaining <= 0f)
        {
            ResetHitFlash();
        }
    }

    private void ResetHitFlash()
    {
        _hitFlashRemaining = 0f;
        if (_visualRenderer != null && _hasBaseVisual)
        {
            _visualRenderer.color = _baseVisualColor;
            _visualRenderer.transform.localScale = _baseVisualScale;
        }
    }
}
