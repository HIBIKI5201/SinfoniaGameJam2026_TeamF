using SymphonyFramework.FermataModule;
using UnityEngine;

/// <summary>
///     今の地層の間隔に合わせて、画面の下のほうから敵を出す。
/// </summary>
public class EnemySpawner : MonoBehaviour
{
    // 画面下端から上へ、どの範囲の高さに出すか（ブロック）。
    private const float SpawnMinHeightFromBottom = 1f;
    private const float SpawnMaxHeightFromBottom = 5f;

    // プレイエリアの左右端からどれだけ外側に出すか（ブロック）。
    private const float SpawnMarginOutsidePlayArea = 1f;

    [SerializeField, Tooltip("出現させる敵のプレハブ")]
    private Enemy _enemyPrefab;

    [SerializeField, Tooltip("敵が掘る地形")]
    private TerrainGrid _terrain;

    [SerializeField, Tooltip("今の地層を調べるための地形生成")]
    private TerrainGenerator _terrainGenerator;

    [SerializeField, Tooltip("画面下端の位置と進んだ深さを読むためのスクロール")]
    private ScrollRig _scrollRig;

    [SerializeField, Tooltip("スコアや終了状態を渡す進行管理")]
    private GameSession _gameSession;

    [SerializeField, Tooltip("敵の演出を再生する演出プレイヤー")]
    private FeedbackPlayer _feedbackPlayer;

    private float _spawnTimer;

    private void Update()
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        if (_enemyPrefab == null || _scrollRig == null || _terrainGenerator == null)
        {
            return;
        }

        StrataData strata = _terrainGenerator.GetStrata(_scrollRig.ScrolledBlocks);
        if (strata == null)
        {
            return;
        }

        float interval = strata.EnemySpawnInterval;
        _spawnTimer += Time.deltaTime;
        if (_spawnTimer >= interval)
        {
            _spawnTimer -= interval;
            SpawnEnemy();
        }
    }

    private void SpawnEnemy()
    {
        bool fromLeft = Random.value < 0.5f;
        float spawnXOffset = TerrainGrid.WidthInBlocks * 0.5f + SpawnMarginOutsidePlayArea;
        float spawnX = fromLeft ? -spawnXOffset : spawnXOffset;
        float spawnY = _scrollRig.ScreenBottomY + Random.Range(SpawnMinHeightFromBottom, SpawnMaxHeightFromBottom);
        float directionX = fromLeft ? 1f : -1f;

        Enemy enemy = Instantiate(_enemyPrefab, new Vector3(spawnX, spawnY, 0f), Quaternion.identity);
        enemy.Initialize(directionX, _terrain, _scrollRig, _gameSession, _feedbackPlayer);
    }
}
