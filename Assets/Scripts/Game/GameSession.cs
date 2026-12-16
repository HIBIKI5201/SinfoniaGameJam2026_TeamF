using SymphonyFramework.FermataModule;
using UnityEngine;

/// <summary>
///     1回のプレイの進行を管理する。
///     ScrollRig と PlayerMover が動いたあとに、画面上端でのゲームオーバーを判定する。
/// </summary>
[DefaultExecutionOrder(100)]
public class GameSession : MonoBehaviour
{
    [SerializeField, Tooltip("画面のスクロール")]
    private ScrollRig _scrollRig;

    [SerializeField, Tooltip("自機の移動")]
    private PlayerMover _playerMover;

    [SerializeField, Tooltip("自機のショット")]
    private PlayerShooter _playerShooter;

    [SerializeField, Tooltip("掘った跡を記録する地形")]
    private TerrainGrid _terrain;

    private bool _isGameOver;

    /// <summary>ゲームオーバーになったか。</summary>
    public bool IsGameOver => _isGameOver;

    /// <summary>自機がいちばん深く進んだブロック数。</summary>
    public float DepthBlocks => _playerMover != null ? _playerMover.MaxDepthBlocks : 0f;

    /// <summary>自機がいちばん深く進んだ深さ（km）。</summary>
    public float DepthKm => _playerMover != null ? _playerMover.MaxDepthKm : 0f;

    /// <summary>シーン内の ScrollRig。</summary>
    public ScrollRig ScrollRig => _scrollRig;

    /// <summary>シーン内の PlayerMover。</summary>
    public PlayerMover PlayerMover => _playerMover;

    private void Update()
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        if (_isGameOver || _scrollRig == null || _playerMover == null)
        {
            return;
        }

        if (_playerMover.HitBoxTopY >= _scrollRig.ScreenTopY)
        {
            EndGame();
        }
    }

    private void EndGame()
    {
        if (_isGameOver)
        {
            return;
        }

        _isGameOver = true;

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

        if (_terrain != null)
        {
            _terrain.RecordRemainingChunks();
        }

        Debug.Log($"ゲームオーバー：到達深さ {DepthKm:F1} km（{DepthBlocks:F1} ブロック）");
    }
}
