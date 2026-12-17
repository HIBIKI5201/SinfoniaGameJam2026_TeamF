using SymphonyFramework.FermataModule;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
///     自機の移動と、地面との当たり判定を行う。
///     横と縦を別々に細かく動かして、壁に沿って滑り、処理落ちしてもすり抜けないようにする。
/// </summary>
public class PlayerMover : MonoBehaviour
{
    // 1回の判定で動かす最大の距離（ブロック）。0.1ブロック以下にしてすり抜けを防ぐ。
    private const float MaxMoveStep = 0.05f;

    // ダッシュ開始時に、下の限界までの残りがこれ未満なら下方向には動けないとみなす（ブロック）。
    private const float MinBottomLimitMarginForDashStart = 0.5f;

    [SerializeField, Tooltip("移動速度と当たり判定の大きさの設定")]
    private PlayerData _playerData;

    [SerializeField, Tooltip("深さ（km）の計算に使うスクロール設定")]
    private ScrollData _scrollData;

    [SerializeField, Tooltip("地面との当たり判定と地表の高さに使う地形")]
    private TerrainGrid _terrain;

    [SerializeField, Tooltip("下へ行ける限界の位置を読むためのスクロール")]
    private ScrollRig _scrollRig;

    [SerializeField, Tooltip("ダッシュ中は通常移動を止めるための参照")]
    private PlayerDash _playerDash;

    [SerializeField, Tooltip("敵に触れたあとの減速倍率を読むための参照")]
    private PlayerContact _playerContact;

    private InputAction _moveAction;
    private InputAction _focusAction;
    private float _maxDepthBlocks;

    /// <summary>地表（TerrainGrid の y）からいちばん深く進んだブロック数。</summary>
    public float MaxDepthBlocks => _maxDepthBlocks;

    /// <summary>いちばん深く進んだ深さ（km）。</summary>
    public float MaxDepthKm => _scrollData != null ? _scrollData.BlocksToDepthKm(_maxDepthBlocks) : 0f;

    /// <summary>自機の当たり判定の上の辺（ワールド y 座標）。</summary>
    public float HitBoxTopY
    {
        get
        {
            float halfHeight = _playerData != null ? _playerData.HitBoxSize * 0.5f : 0f;
            return transform.position.y + halfHeight;
        }
    }

    private void Awake()
    {
        if (_playerDash == null)
        {
            _playerDash = GetComponent<PlayerDash>();
        }

        if (_playerContact == null)
        {
            _playerContact = GetComponent<PlayerContact>();
        }

        UpdateMaxDepth();
    }

    private void OnEnable()
    {
        _moveAction = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Move") : null;
        if (_moveAction != null && !_moveAction.enabled)
        {
            _moveAction.Enable();
        }

        _focusAction = InputSystem.actions != null ? InputSystem.actions.FindAction("Player/Focus") : null;
        if (_focusAction != null && !_focusAction.enabled)
        {
            _focusAction.Enable();
        }
    }

    private void Update()
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        if (_playerData == null)
        {
            return;
        }

        if (_playerDash != null && _playerDash.IsBlockingNormalMove)
        {
            return;
        }

        Vector2 input = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;
        // 斜め入力で長さが 1 を超えないようにし、斜めでも速くならないようにする。
        Vector2 direction = Vector2.ClampMagnitude(input, 1f);
        float speedMultiplier = _playerContact != null ? _playerContact.MoveSpeedMultiplier : 1f;
        if (_focusAction != null && _focusAction.IsPressed())
        {
            // 低速モードと敵に触れた減速は掛け合わせず、小さいほうを使う。
            speedMultiplier = Mathf.Min(speedMultiplier, _playerData.FocusSpeedMultiplier);
        }

        Vector2 delta = direction * (_playerData.MoveSpeed * speedMultiplier * Time.deltaTime);

        MoveBy(delta);
    }

    private void LateUpdate()
    {
        // 自機の位置でスクロールが速くなる。ダッシュ中も含めて、動いたあとの位置を毎フレーム渡す。
        if (_scrollRig != null)
        {
            _scrollRig.SetPlayerY(transform.position.y);
        }
    }

    /// <summary>
    ///     指定した移動量だけ、下の限界と地面の当たり判定を守って動かす。
    ///     実際に動いた量を返し、いちばん深い位置の記録も更新する。
    /// </summary>
    public Vector2 MoveBy(Vector2 delta)
    {
        if (_playerData == null)
        {
            return Vector2.zero;
        }

        delta = ClampDeltaToBottomLimit(delta);

        Vector2 before = transform.position;
        Vector2 hitSize = new Vector2(_playerData.HitBoxSize, _playerData.HitBoxSize);
        MoveAxis(Vector2.right, delta.x, hitSize);
        MoveAxis(Vector2.up, delta.y, hitSize);

        UpdateMaxDepth();
        return (Vector2)transform.position - before;
    }

    /// <summary>
    ///     壊せるブロックを壊しながら進むとき、指定した向きへ少しでも動けるかを調べる。
    ///     壊せないブロック・左右の壁・下の限界のすべてに止められるときだけ false を返す。
    /// </summary>
    public bool CanStartMoveThroughBreakables(Vector2 direction)
    {
        if (_playerData == null)
        {
            return false;
        }

        Vector2 position = transform.position;
        Vector2 hitSize = new Vector2(_playerData.HitBoxSize, _playerData.HitBoxSize);

        if (Mathf.Abs(direction.x) > 0.001f)
        {
            float stepX = Mathf.Sign(direction.x) * MaxMoveStep;
            Vector2 nextX = position + new Vector2(stepX, 0f);
            if (_terrain == null || !_terrain.HasUnbreakableInArea(nextX, hitSize))
            {
                return true;
            }
        }

        if (Mathf.Abs(direction.y) > 0.001f)
        {
            if (direction.y < 0f && _scrollRig != null)
            {
                float remainingToBottomLimit = position.y - _scrollRig.PlayerBottomLimitY;
                if (remainingToBottomLimit < MinBottomLimitMarginForDashStart)
                {
                    return false;
                }
            }

            float stepY = ClampDeltaToBottomLimit(new Vector2(0f, Mathf.Sign(direction.y) * MaxMoveStep)).y;
            if (Mathf.Abs(stepY) > 0.001f)
            {
                Vector2 nextY = position + new Vector2(0f, stepY);
                if (_terrain == null || !_terrain.HasUnbreakableInArea(nextY, hitSize))
                {
                    return true;
                }
            }
        }

        return false;
    }

    private Vector2 ClampDeltaToBottomLimit(Vector2 delta)
    {
        if (_scrollRig != null && delta.y < 0f)
        {
            float limitY = _scrollRig.PlayerBottomLimitY;
            float currentY = transform.position.y;
            if (currentY <= limitY)
            {
                delta.y = 0f;
            }
            else if (currentY + delta.y < limitY)
            {
                delta.y = limitY - currentY;
            }
        }

        return delta;
    }

    /// <summary>
    ///     指定した軸の向きに、細かい刻みで動かす。地面に当たったらその場で止まる。
    /// </summary>
    private void MoveAxis(Vector2 axis, float distance, Vector2 hitSize)
    {
        if (Mathf.Approximately(distance, 0f))
        {
            return;
        }

        float remaining = Mathf.Abs(distance);
        float sign = Mathf.Sign(distance);
        Vector3 position = transform.position;

        while (remaining > 0f)
        {
            float step = Mathf.Min(remaining, MaxMoveStep);
            Vector2 nextPosition = (Vector2)position + axis * (sign * step);

            if (_terrain != null && _terrain.IsAreaSolid(nextPosition, hitSize))
            {
                break;
            }

            position.x = nextPosition.x;
            position.y = nextPosition.y;
            remaining -= step;
        }

        transform.position = position;
    }

    private void UpdateMaxDepth()
    {
        if (_terrain == null)
        {
            return;
        }

        float depthBlocks = Mathf.Max(0f, _terrain.transform.position.y - transform.position.y);
        if (depthBlocks > _maxDepthBlocks)
        {
            _maxDepthBlocks = depthBlocks;
        }
    }
}
