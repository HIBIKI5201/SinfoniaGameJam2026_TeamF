using System;
using SymphonyFramework.FermataModule;
using UnityEngine;

/// <summary>
///     自機が撃つ弾。1粒以下の刻みで進み、敵や地面に当たったらプールへ戻る。
/// </summary>
public class Bullet : MonoBehaviour
{
    // 1回の判定で動かす最大の距離（ブロック）。1粒（0.125ブロック）以下にする。
    private const float MaxMoveStep = 1f / TerrainGrid.CellsPerBlock;

    private Vector2 _direction;
    private float _digRadius;
    private int _bulletPower;
    private PlayerData _playerData;
    private TerrainGrid _terrain;
    private ScrollRig _scrollRig;
    private GameSession _gameSession;
    private Action<Bullet> _returnToPool;
    private bool _isActive;

    /// <summary>
    ///     弾を初期化して飛ばし始める。プールから取り出した直後に呼ぶ。
    ///     撃った時点の削る半径と威力を受け取って使う。
    /// </summary>
    public void Launch(
        Vector2 startPosition,
        Vector2 direction,
        float digRadius,
        int bulletPower,
        PlayerData playerData,
        TerrainGrid terrain,
        ScrollRig scrollRig,
        GameSession gameSession,
        Action<Bullet> returnToPool)
    {
        transform.position = new Vector3(startPosition.x, startPosition.y, 0f);
        _direction = direction.normalized;
        // 弾の絵は真下向きが基準。真下から進む向きまでの角度だけ回し、先端を進む向きに合わせる。
        float angle = Vector2.SignedAngle(Vector2.down, _direction);
        transform.rotation = Quaternion.Euler(0f, 0f, angle);
        _digRadius = digRadius;
        _bulletPower = bulletPower;
        _playerData = playerData;
        _terrain = terrain;
        _scrollRig = scrollRig;
        _gameSession = gameSession;
        _returnToPool = returnToPool;
        _isActive = true;
    }

    private void Update()
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        if (!_isActive || _playerData == null)
        {
            return;
        }

        if (_gameSession != null && _gameSession.IsEnded)
        {
            return;
        }

        float remaining = _playerData.BulletSpeed * Time.deltaTime;
        Vector2 position = transform.position;
        float screenBottomY = _scrollRig != null ? _scrollRig.ScreenBottomY : float.NegativeInfinity;

        while (remaining > 0f)
        {
            float step = Mathf.Min(remaining, MaxMoveStep);
            position += _direction * step;
            remaining -= step;

            if (position.y < screenBottomY)
            {
                transform.position = new Vector3(position.x, position.y, 0f);
                ReturnToPool();
                return;
            }

            if (_terrain != null && _terrain.IsSolid(position))
            {
                transform.position = new Vector3(position.x, position.y, 0f);
                DigResult result = _terrain.Dig(position, _digRadius, _bulletPower);
                if (_gameSession != null)
                {
                    _gameSession.ApplyDigResult(result, position);
                }

                ReturnToPool();
                return;
            }
        }

        transform.position = new Vector3(position.x, position.y, 0f);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        if (!_isActive || _playerData == null)
        {
            return;
        }

        if (_gameSession != null && _gameSession.IsEnded)
        {
            return;
        }

        if (other.TryGetComponent(out Enemy enemy))
        {
            enemy.TakeDamage(_bulletPower);
            ReturnToPool();
        }
    }

    private void ReturnToPool()
    {
        if (!_isActive)
        {
            return;
        }

        _isActive = false;
        _returnToPool?.Invoke(this);
    }
}
