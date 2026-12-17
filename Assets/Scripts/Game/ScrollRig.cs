using SymphonyFramework.FermataModule;
using UnityEngine;

/// <summary>
///     地面を動かさず、カメラの親として下へ自動で進む。
///     自機より先に動かして、画面の上端・下端・下の限界の位置を最新にする。
/// </summary>
[DefaultExecutionOrder(-100)]
public class ScrollRig : MonoBehaviour
{
    private const float DefaultHalfScreenHeight = 9f;
    private const float DefaultPlayerBottomLimitRatio = 0.667f;

    [SerializeField, Tooltip("ステージの長さやスクロール速度の設定")]
    private ScrollData _scrollData;

    [SerializeField, Tooltip("スクロールに合わせて区切りを更新する地形")]
    private TerrainGrid _terrain;

    [SerializeField, Tooltip("画面の縦の大きさを読むためのカメラ（位置は使わない）")]
    private Camera _camera;

    private float _startY;
    private float _currentSpeed;
    private float _playerY;
    private bool _hasPlayerY;

    /// <summary>開始位置から下へ進んだブロック数。</summary>
    public float ScrolledBlocks => Mathf.Max(0f, _startY - transform.position.y);

    /// <summary>現在の深さ（km）。</summary>
    public float DepthKm => _scrollData != null ? _scrollData.BlocksToDepthKm(ScrolledBlocks) : 0f;

    /// <summary>現在のスクロール速度（ブロック/秒）。</summary>
    public float CurrentSpeed => _currentSpeed;

    /// <summary>自機の位置による、今のスクロール速度の倍率。自機の位置をまだ受け取っていないときは 1。</summary>
    public float SpeedMultiplier
    {
        get
        {
            if (!_hasPlayerY || _scrollData == null)
            {
                return 1f;
            }

            float screenHeight = ScreenTopY - ScreenBottomY;
            float positionRatio = (ScreenTopY - _playerY) / screenHeight;
            return _scrollData.GetBoostMultiplier(positionRatio);
        }
    }

    /// <summary>自機の y 座標を受け取る。PlayerMover が毎フレーム呼ぶ。</summary>
    public void SetPlayerY(float y)
    {
        _playerY = y;
        _hasPlayerY = true;
    }

    /// <summary>画面上端のワールド y 座標。カメラが揺れても変わらないよう、ScrollRig の位置から計算する。</summary>
    public float ScreenTopY => transform.position.y + HalfScreenHeight;

    /// <summary>提出期限の線（帯の下端）のワールド y 座標。_scrollData が無ければ ScreenTopY を返す。</summary>
    public float DeadlineY => ScreenTopY - (_scrollData != null ? _scrollData.DeadlineBandHeight : 0f);

    /// <summary>画面下端のワールド y 座標。カメラが揺れても変わらないよう、ScrollRig の位置から計算する。</summary>
    public float ScreenBottomY => transform.position.y - HalfScreenHeight;

    /// <summary>自機が下へ行ける限界のワールド y 座標。</summary>
    public float PlayerBottomLimitY
    {
        get
        {
            float ratio = _scrollData != null ? _scrollData.PlayerBottomLimitRatio : DefaultPlayerBottomLimitRatio;
            return Mathf.Lerp(ScreenTopY, ScreenBottomY, ratio);
        }
    }

    private float HalfScreenHeight => _camera != null ? _camera.orthographicSize : DefaultHalfScreenHeight;

    private void Awake()
    {
        _startY = transform.position.y;
        if (_camera == null)
        {
            _camera = GetComponentInChildren<Camera>();
        }

        _currentSpeed = _scrollData != null ? _scrollData.GetSpeed(0f) : 0f;
    }

    private void Update()
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            _currentSpeed = 0f;
            return;
        }

        if (_scrollData == null)
        {
            _currentSpeed = 0f;
            return;
        }

        float stageLength = _scrollData.StageLengthInBlocks;
        float scrolled = ScrolledBlocks;
        if (scrolled >= stageLength)
        {
            _currentSpeed = 0f;
            return;
        }

        float progress = scrolled / stageLength;
        float speed = _scrollData.GetSpeed(progress) * SpeedMultiplier;
        _currentSpeed = speed;

        float nextScrolled = Mathf.Min(scrolled + speed * Time.deltaTime, stageLength);
        Vector3 position = transform.position;
        position.y = _startY - nextScrolled;
        transform.position = position;

        if (nextScrolled >= stageLength)
        {
            _currentSpeed = 0f;
        }

        if (_terrain != null)
        {
            _terrain.ScrollTo(ScreenTopY);
        }
    }
}
