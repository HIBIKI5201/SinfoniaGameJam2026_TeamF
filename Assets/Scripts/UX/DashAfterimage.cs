using System.Collections.Generic;
using SymphonyFramework.FermataModule;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
///     ダッシュ中に自機の見た目の写しを一定間隔で残し、薄くして消す（残像）。
///     写しは ObjectPool で使い回す。
/// </summary>
public class DashAfterimage : MonoBehaviour
{
    private struct ActiveGhost
    {
        public SpriteRenderer Renderer;
        public Color BaseColor;
        public float Remaining;
        public float Duration;
    }

    [Header("参照")]
    [SerializeField, Tooltip("ダッシュ中かどうかを読むための自機のダッシュ")]
    private PlayerDash _playerDash;

    [SerializeField, Tooltip("写し元にする自機の見た目（SpriteRenderer）")]
    private SpriteRenderer _sourceRenderer;

    [Header("残像の設定")]
    [SerializeField, Range(0.01f, 0.2f), Tooltip("残像を残す間隔（秒）")]
    private float _spawnInterval = 0.03f;

    [SerializeField, Range(0.05f, 1f), Tooltip("残像が薄くなって消えるまでの秒数")]
    private float _fadeDuration = 0.2f;

    [SerializeField, Range(0.05f, 1f), Tooltip("出た直後の残像の不透明度")]
    private float _startAlpha = 0.55f;

    [SerializeField, Range(1, 30), Tooltip("同時に出せる残像の最大数")]
    private int _maxActiveGhosts = 16;

    private ObjectPool<SpriteRenderer> _ghostPool;
    private readonly List<ActiveGhost> _activeGhosts = new List<ActiveGhost>();

    private bool _wasDashing;
    private float _spawnTimer;

    /// <summary>いま表示されている残像の数。</summary>
    public int ActiveGhostCount => _activeGhosts.Count;

    private void Awake()
    {
        _ghostPool = new ObjectPool<SpriteRenderer>(
            createFunc: CreateGhost,
            actionOnGet: ghost => ghost.gameObject.SetActive(true),
            actionOnRelease: ghost =>
            {
                if (ghost != null)
                {
                    ghost.gameObject.SetActive(false);
                }
            },
            actionOnDestroy: ghost =>
            {
                if (ghost != null)
                {
                    Destroy(ghost.gameObject);
                }
            },
            collectionCheck: false,
            defaultCapacity: 8,
            maxSize: Mathf.Max(1, _maxActiveGhosts));
    }

    private void OnDestroy()
    {
        _activeGhosts.Clear();
        _ghostPool?.Dispose();
    }

    private void Update()
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        UpdateActiveGhosts(Time.deltaTime);

        bool isDashing = _playerDash != null && _playerDash.IsDashing;
        if (isDashing)
        {
            if (!_wasDashing)
            {
                SpawnGhost();
                _spawnTimer = _spawnInterval;
            }
            else
            {
                _spawnTimer -= Time.deltaTime;
                while (_spawnTimer <= 0f)
                {
                    SpawnGhost();
                    _spawnTimer += _spawnInterval;
                }
            }
        }

        _wasDashing = isDashing;
    }

    private void UpdateActiveGhosts(float deltaTime)
    {
        for (int i = _activeGhosts.Count - 1; i >= 0; i--)
        {
            ActiveGhost ghost = _activeGhosts[i];
            if (ghost.Renderer == null)
            {
                _activeGhosts.RemoveAt(i);
                continue;
            }

            ghost.Remaining -= deltaTime;
            if (ghost.Remaining <= 0f)
            {
                _activeGhosts.RemoveAt(i);
                _ghostPool.Release(ghost.Renderer);
                continue;
            }

            float alpha = _startAlpha * (ghost.Remaining / ghost.Duration);
            Color color = ghost.BaseColor;
            color.a = alpha;
            ghost.Renderer.color = color;
            _activeGhosts[i] = ghost;
        }
    }

    private void SpawnGhost()
    {
        if (_sourceRenderer == null || _sourceRenderer.sprite == null)
        {
            return;
        }

        while (_activeGhosts.Count >= _maxActiveGhosts && _activeGhosts.Count > 0)
        {
            ActiveGhost oldest = _activeGhosts[0];
            _activeGhosts.RemoveAt(0);
            if (oldest.Renderer != null)
            {
                _ghostPool.Release(oldest.Renderer);
            }
        }

        SpriteRenderer ghost = _ghostPool.Get();
        Transform sourceTransform = _sourceRenderer.transform;

        ghost.transform.position = sourceTransform.position;
        ghost.transform.rotation = sourceTransform.rotation;
        ghost.transform.localScale = sourceTransform.lossyScale;

        ghost.sprite = _sourceRenderer.sprite;
        ghost.sharedMaterial = _sourceRenderer.sharedMaterial;
        ghost.flipX = _sourceRenderer.flipX;
        ghost.flipY = _sourceRenderer.flipY;
        ghost.sortingLayerID = _sourceRenderer.sortingLayerID;
        ghost.sortingOrder = _sourceRenderer.sortingOrder - 1;

        Color baseColor = _sourceRenderer.color;
        Color initialColor = baseColor;
        initialColor.a = _startAlpha;
        ghost.color = initialColor;

        float duration = Mathf.Max(0.01f, _fadeDuration);
        _activeGhosts.Add(new ActiveGhost
        {
            Renderer = ghost,
            BaseColor = baseColor,
            Remaining = duration,
            Duration = duration,
        });
    }

    private SpriteRenderer CreateGhost()
    {
        GameObject ghostObject = new GameObject("DashGhost");
        ghostObject.transform.SetParent(transform, false);
        return ghostObject.AddComponent<SpriteRenderer>();
    }
}
