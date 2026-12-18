using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     PlayResult.DugChunks を Texture2D の帯として縦に並べ、
///     地表から到達点までスクロール表示する。
/// </summary>
public class DugTrailView : MonoBehaviour
{
    private const int ChunkWidthCells = 128;
    private const int ChunkHeightCells = 64;
    private const float BlocksPerChunk = 8f;

    [Header("データ")]
    [SerializeField, Tooltip("ステージの長さなどのスクロール設定")]
    private ScrollData _scrollData;

    [SerializeField, Tooltip("土ブロックの設定")]
    private BlockData _soilBlock;

    [SerializeField, Tooltip("岩ブロックの設定")]
    private BlockData _rockBlock;

    [SerializeField, Tooltip("壊せないブロックの設定")]
    private BlockData _unbreakableBlock;

    [SerializeField, Tooltip("鉱石ブロックの設定")]
    private BlockData _oreBlock;

    [SerializeField, Tooltip("地層の設定（浅い順に並べる）")]
    private StrataData[] _strataList;

    [Header("UI参照")]
    [SerializeField, Tooltip("帯を切り抜く表示枠（RectMask2D が付いた RectTransform）")]
    private RectTransform _viewport;

    [SerializeField, Tooltip("区切りごとの RawImage を縦に並べる親")]
    private RectTransform _chunksContainer;

    [SerializeField, Tooltip("帯の後ろの背景（今の層に合わせて暗い色に変える）")]
    private Image _backdropImage;

    [SerializeField, Tooltip("到達点に出す線とラベルの親")]
    private RectTransform _reachedMarker;

    [SerializeField, Tooltip("到達点のラベル文字")]
    private TMP_Text _reachedMarkerText;

    [Header("見た目・時間")]
    [SerializeField, Tooltip("帯の横幅（px）")]
    private float _stripWidth = 400f;

    [SerializeField, Tooltip("掘った所（Empty）の色")]
    private Color _emptyColor = new Color(0.06f, 0.05f, 0.09f, 1f);

    [SerializeField, Range(0f, 1f), Tooltip("帯の後ろの背景に層の色をどれくらい混ぜるか")]
    private float _backdropTintStrength = 0.25f;

    [SerializeField, Range(1f, 10f), Tooltip("いちばん浅いときの帯スクロール秒数")]
    private float _minScrollDuration = 3f;

    [SerializeField, Range(1f, 15f), Tooltip("いちばん深い（6400km）ときの帯スクロール秒数")]
    private float _maxScrollDuration = 8f;

    private readonly List<Texture2D> _createdTextures = new List<Texture2D>();
    private float _chunkHeightPx;
    private float _kmPerChunk;
    private int _firstChunkNumber;

    public bool HasChunks => _createdTextures.Count > 0;

    /// <summary>
    ///     深さに応じた帯スクロール秒数（3〜8秒）を返す。
    /// </summary>
    public float GetScrollDuration(float targetDepthKm)
    {
        float ratio = Mathf.Clamp01(targetDepthKm / ScrollData.GoalDepthKm);
        return Mathf.Lerp(_minScrollDuration, _maxScrollDuration, ratio);
    }

    /// <summary>
    ///     PlayResult.DugChunks から帯の画像を組み立てる。
    /// </summary>
    public void Build()
    {
        ClearBuiltObjects();

        int stageLengthBlocks = _scrollData != null ? _scrollData.StageLengthInBlocks : 900;
        _kmPerChunk = BlocksPerChunk / Mathf.Max(1f, stageLengthBlocks) * ScrollData.GoalDepthKm;
        _chunkHeightPx = _stripWidth * ((float)ChunkHeightCells / ChunkWidthCells);
        _firstChunkNumber = PlayResult.FirstChunkNumber;

        if (_reachedMarker != null)
        {
            _reachedMarker.gameObject.SetActive(false);
        }

        if (_reachedMarkerText != null)
        {
            _reachedMarkerText.text = "ここまで掘った！";
        }

        if (_chunksContainer == null || PlayResult.DugChunks == null || PlayResult.DugChunks.Count == 0)
        {
            UpdateBackdrop(0f);
            return;
        }

        Color32[] pixelBuffer = new Color32[ChunkWidthCells * ChunkHeightCells];

        for (int i = 0; i < PlayResult.DugChunks.Count; i++)
        {
            CellType[] cells = PlayResult.DugChunks[i];
            if (cells == null || cells.Length == 0) continue;

            float chunkDepthKm = (_firstChunkNumber + i) * _kmPerChunk;
            Color soilTint = GetStrataTint(chunkDepthKm);

            Texture2D tex = CreateChunkTexture(cells, soilTint, pixelBuffer);
            _createdTextures.Add(tex);

            GameObject itemObj = new GameObject($"Chunk_{i}", typeof(RectTransform), typeof(RawImage));
            itemObj.transform.SetParent(_chunksContainer, false);

            RectTransform rt = itemObj.GetComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 1f);
            rt.anchorMax = new Vector2(0.5f, 1f);
            rt.pivot = new Vector2(0.5f, 1f);
            rt.sizeDelta = new Vector2(_stripWidth, _chunkHeightPx);
            rt.anchoredPosition = new Vector2(0f, -i * _chunkHeightPx);

            RawImage rawImage = itemObj.GetComponent<RawImage>();
            rawImage.texture = tex;
            rawImage.color = Color.white;
        }

        SetDepth(0f);
    }

    /// <summary>
    ///     指定した深さ（km）が帯の見やすい位置に来るようにスクロールし、背景色も更新する。
    /// </summary>
    public void SetDepth(float currentDepthKm)
    {
        UpdateBackdrop(currentDepthKm);

        if (_chunksContainer == null || _viewport == null || _kmPerChunk <= 0f) return;

        float targetYFromTop = DepthToLocalY(currentDepthKm);
        float viewportHeight = _viewport.rect.height;
        // 到達点が帯の下から約35%の位置に来るようにスクロールする（地表付近では0で止める）。
        float scrollY = Mathf.Max(0f, targetYFromTop - viewportHeight * 0.65f);
        _chunksContainer.anchoredPosition = new Vector2(0f, scrollY);
    }

    /// <summary>
    ///     到達点の線と「ここまで掘った！」を表示する。
    /// </summary>
    public RectTransform ReachedMarker => _reachedMarker;

    public void ShowReachedMarker(float reachedDepthKm, bool visible)
    {
        if (_reachedMarker == null) return;

        _reachedMarker.gameObject.SetActive(visible);
        if (!visible) return;

        float yFromTop = DepthToLocalY(reachedDepthKm);
        _reachedMarker.anchoredPosition = new Vector2(0f, -yFromTop);
        _reachedMarker.SetAsLastSibling();
    }

    private float DepthToLocalY(float depthKm)
    {
        if (_kmPerChunk <= 0f) return 0f;
        float chunkOffset = (depthKm / _kmPerChunk) - _firstChunkNumber;
        return Mathf.Max(0f, chunkOffset * _chunkHeightPx);
    }

    private Texture2D CreateChunkTexture(CellType[] cells, Color soilTint, Color32[] buffer)
    {
        Color soilColor = (_soilBlock != null ? _soilBlock.Color : new Color(0.55f, 0.36f, 0.22f, 1f)) * soilTint;
        Color rockColor = _rockBlock != null ? _rockBlock.Color : new Color(0.45f, 0.45f, 0.5f, 1f);
        Color unbreakableColor = _unbreakableBlock != null ? _unbreakableBlock.Color : new Color(0.25f, 0.25f, 0.3f, 1f);
        Color oreColor = _oreBlock != null ? _oreBlock.Color : new Color(1f, 0.85f, 0.2f, 1f);

        Color32 empty32 = _emptyColor;
        Color32 soil32 = soilColor;
        Color32 rock32 = rockColor;
        Color32 unbreakable32 = unbreakableColor;
        Color32 ore32 = oreColor;
        empty32.a = 255;
        soil32.a = 255;
        rock32.a = 255;
        unbreakable32.a = 255;
        ore32.a = 255;

        int count = Mathf.Min(cells.Length, buffer.Length);
        for (int i = 0; i < count; i++)
        {
            switch (cells[i])
            {
                case CellType.Soil:
                    buffer[i] = soil32;
                    break;
                case CellType.Rock:
                    buffer[i] = rock32;
                    break;
                case CellType.Unbreakable:
                    buffer[i] = unbreakable32;
                    break;
                case CellType.Ore:
                    buffer[i] = ore32;
                    break;
                default:
                    buffer[i] = empty32;
                    break;
            }
        }

        Texture2D tex = new Texture2D(ChunkWidthCells, ChunkHeightCells, TextureFormat.RGBA32, false);
        tex.filterMode = FilterMode.Point;
        tex.wrapMode = TextureWrapMode.Clamp;
        tex.SetPixels32(buffer);
        tex.Apply(false, false);
        return tex;
    }

    private Color GetStrataTint(float depthKm)
    {
        if (_strataList == null || _strataList.Length == 0)
        {
            return Color.white;
        }

        StrataData selected = _strataList[0];
        for (int i = 0; i < _strataList.Length; i++)
        {
            StrataData strata = _strataList[i];
            if (strata != null && depthKm >= strata.StartDepthKm)
            {
                selected = strata;
            }
        }

        return selected != null ? selected.SoilTint : Color.white;
    }

    private void UpdateBackdrop(float depthKm)
    {
        if (_backdropImage == null) return;

        Color tint = GetStrataTint(depthKm);
        Color darkColor = Color.Lerp(new Color(0.05f, 0.05f, 0.08f, 1f), tint, _backdropTintStrength);
        darkColor.a = 1f;
        _backdropImage.color = darkColor;
    }

    private void ClearBuiltObjects()
    {
        for (int i = 0; i < _createdTextures.Count; i++)
        {
            if (_createdTextures[i] != null)
            {
                Destroy(_createdTextures[i]);
            }
        }
        _createdTextures.Clear();

        if (_chunksContainer != null)
        {
            for (int i = _chunksContainer.childCount - 1; i >= 0; i--)
            {
                Transform child = _chunksContainer.GetChild(i);
                if (_reachedMarker != null && child == _reachedMarker) continue;
                Destroy(child.gameObject);
            }
        }
    }

    private void OnDestroy()
    {
        for (int i = 0; i < _createdTextures.Count; i++)
        {
            if (_createdTextures[i] != null)
            {
                Destroy(_createdTextures[i]);
            }
        }
        _createdTextures.Clear();
    }
}
