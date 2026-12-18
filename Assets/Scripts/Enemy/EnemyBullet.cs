using SymphonyFramework.FermataModule;
using UnityEngine;

/// <summary>
///     敵が撃つ弾。撃った瞬間の自機の方向へ、画面の中をまっすぐ進む。
///     地形はすり抜けて壊さない。自機の弾では消せない。
/// </summary>
public class EnemyBullet : MonoBehaviour
{
    // プレイエリアや画面の外へどれだけ出たら消すか（ブロック）。
    private const float OffscreenMargin = 1f;

    private Vector2 _direction;
    private float _speed;
    private float _lifeRemaining;
    private ScrollRig _scrollRig;
    private GameSession _gameSession;

    /// <summary>
    ///     弾を飛ばし始める。生成した直後に呼ぶ。
    /// </summary>
    public void Launch(Vector2 direction, float speed, float lifetime, ScrollRig scrollRig, GameSession gameSession)
    {
        _direction = direction.normalized;
        _speed = speed;
        _lifeRemaining = lifetime;
        _scrollRig = scrollRig;
        _gameSession = gameSession;
    }

    private void Update()
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        if (_gameSession != null && _gameSession.IsEnded)
        {
            return;
        }

        _lifeRemaining -= Time.deltaTime;
        if (_lifeRemaining <= 0f)
        {
            Destroy(gameObject);
            return;
        }

        // 画面は下へスクロールしているので、その分だけ下へずらすと、画面の中ではまっすぐ進んで見える。
        float scrollSpeed = _scrollRig != null ? _scrollRig.CurrentSpeed : 0f;
        Vector2 velocity = _direction * _speed + Vector2.down * scrollSpeed;
        transform.position += (Vector3)(velocity * Time.deltaTime);

        if (IsOutOfScreen(transform.position))
        {
            Destroy(gameObject);
        }
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        TryHitPlayer(other);
    }

    private void OnTriggerStay2D(Collider2D other)
    {
        TryHitPlayer(other);
    }

    private void TryHitPlayer(Collider2D other)
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        if (_gameSession != null && (!_gameSession.IsStarted || _gameSession.IsEnded))
        {
            return;
        }

        if (!other.TryGetComponent(out PlayerContact playerContact))
        {
            return;
        }

        // 無敵中（ぶつかったあとの無敵・ダッシュの無敵）は、罰を与えずにすり抜ける。
        if (playerContact.IsInvincible)
        {
            return;
        }

        // 罰は敵に体当たりされたときと同じ。
        playerContact.HandleEnemyContact();
        Destroy(gameObject);
    }

    private bool IsOutOfScreen(Vector3 position)
    {
        float limitX = TerrainGrid.WidthInBlocks * 0.5f + OffscreenMargin;
        if (position.x < -limitX || position.x > limitX)
        {
            return true;
        }

        if (_scrollRig == null)
        {
            return false;
        }

        return position.y > _scrollRig.ScreenTopY + OffscreenMargin
            || position.y < _scrollRig.ScreenBottomY - OffscreenMargin;
    }
}
