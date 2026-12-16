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

    private TerrainGrid _terrain;
    private ScrollRig _scrollRig;
    private GameSession _gameSession;

    private float _moveDirectionX = 1f;
    private int _currentHp;
    private float _distanceSinceLastDig;
    private bool _isDead;

    /// <summary>現在のHP。</summary>
    public int CurrentHp => _currentHp;

    /// <summary>自機に体当たりしたときのダメージ。</summary>
    public int ContactDamage => _enemyData != null ? _enemyData.ContactDamage : 0;

    /// <summary>進んでいる横向き（左へ -1、右へ +1）。</summary>
    public float MoveDirectionX => _moveDirectionX;

    private void Awake()
    {
        _currentHp = _enemyData != null ? _enemyData.MaxHp : 1;
    }

    /// <summary>
    ///     出現直後に向きと参照を設定する。
    /// </summary>
    public void Initialize(
        float moveDirectionX,
        TerrainGrid terrain,
        ScrollRig scrollRig,
        GameSession gameSession)
    {
        _moveDirectionX = moveDirectionX >= 0f ? 1f : -1f;
        _terrain = terrain;
        _scrollRig = scrollRig;
        _gameSession = gameSession;
        _currentHp = _enemyData != null ? _enemyData.MaxHp : 1;
        _distanceSinceLastDig = 0f;
        _isDead = false;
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

        float scrollSpeed = _scrollRig != null ? _scrollRig.CurrentSpeed : 0f;
        float verticalSpeed = _enemyData.UpwardSpeedInScreen - scrollSpeed;
        Vector2 previousPosition = transform.position;
        Vector2 delta = new Vector2(_moveDirectionX * _enemyData.MoveSpeed, verticalSpeed) * Time.deltaTime;
        Vector2 nextPosition = previousPosition + delta;

        transform.position = new Vector3(nextPosition.x, nextPosition.y, transform.position.z);

        DigAlongPath(previousPosition, nextPosition, delta.magnitude);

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

        if (_terrain != null && _enemyData.ExplosionRadius > 0f)
        {
            DigResult result = _terrain.Dig(transform.position, _enemyData.ExplosionRadius, _enemyData.ExplosionPower);
            if (_gameSession != null)
            {
                // 爆発で壊した鉱石は、自機が撃ったときと同じようにスコアと回復へ反映する。
                _gameSession.ApplyDigResult(result);
            }
        }

        if (_gameSession != null)
        {
            _gameSession.AddScore(_enemyData.Score);
        }

        Destroy(gameObject);
    }
}
