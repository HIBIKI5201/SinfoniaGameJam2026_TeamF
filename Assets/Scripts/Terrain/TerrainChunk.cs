using UnityEngine;

/// <summary>
///     地面の一区切り。粒の配列と、それを映す画像を1枚ずつ持つ。
/// </summary>
[RequireComponent(typeof(SpriteRenderer))]
public class TerrainChunk : MonoBehaviour
{
    // 粒はすべて1列の配列に入れる。番号は GetIndex で求める。
    private CellType[] _cells;
    private byte[] _durabilities;
    private Color32[] _pixels;

    private int _columnCount;
    private int _rowCount;
    private int _cellsPerBlock = 8;

    private Texture2D _texture;
    private Sprite _sprite;

    // 粒が変わって、画像の書き換えが必要になったら true にする。
    private bool _isDirty;

    // 粒が置かれたり壊れたりして、影の形の作り直しが必要になったら true にする。
    private bool _isShadowDirty;

    public int ColumnCount => _columnCount;
    public int RowCount => _rowCount;
    public int CellsPerBlock => _cellsPerBlock;
    public bool IsInitialized => _cells != null && _columnCount > 0 && _rowCount > 0;
    public bool IsShadowDirty => _isShadowDirty;

    /// <summary>
    ///     配列と画像を用意する。作った直後に1回だけ呼ぶ。
    /// </summary>
    public void Initialize(int columnCount, int rowCount, int cellsPerBlock)
    {
        _columnCount = columnCount;
        _rowCount = rowCount;
        _cellsPerBlock = Mathf.Max(1, cellsPerBlock);

        int cellCount = columnCount * rowCount;
        _cells = new CellType[cellCount];
        _durabilities = new byte[cellCount];
        _pixels = new Color32[cellCount];

        _texture = new Texture2D(columnCount, rowCount, TextureFormat.RGBA32, false);
        _texture.filterMode = FilterMode.Point; // 粒の輪郭をぼかさない
        _texture.wrapMode = TextureWrapMode.Clamp;

        // 1ブロック = 1 unit になる大きさで、上の辺の真ん中を基準に置く。
        _sprite = Sprite.Create(
            _texture,
            new Rect(0, 0, columnCount, rowCount),
            new Vector2(0.5f, 1f),
            cellsPerBlock,
            0,
            SpriteMeshType.FullRect);
        GetComponent<SpriteRenderer>().sprite = _sprite;
    }

    /// <summary>
    ///     粒を1つ置く。元の粒は上書きする。
    /// </summary>
    /// <param name="tint">ブロックの色に掛ける、地層の色。</param>
    public void SetCell(int column, int row, BlockData block, Color tint)
    {
        int index = GetIndex(column, row);
        _cells[index] = block.Type;
        _durabilities[index] = (byte)block.Durability;

        // 粒ごとに明るさを少し変えて、ざらざらに見せる。
        float brightness = 1f - Random.Range(0f, block.ColorVariation);
        Color color = block.Color * tint * brightness;
        color.a = 1f;
        _pixels[index] = color;
        _isDirty = true;
        _isShadowDirty = true;
    }

    /// <summary>
    ///     粒の耐久を減らす。0 になった粒は空にする。
    /// </summary>
    /// <returns>この1回で粒が壊れたら true。</returns>
    public bool DamageCell(int column, int row, int power)
    {
        int index = GetIndex(column, row);
        if (_cells[index] == CellType.Empty || _cells[index] == CellType.Unbreakable)
        {
            return false;
        }

        if (_durabilities[index] > power)
        {
            _durabilities[index] -= (byte)power;

            // 壊れる前でも当たったと分かるように、少し暗くする。
            _pixels[index] = Color32.Lerp(_pixels[index], new Color32(0, 0, 0, 255), 0.25f);
            _isDirty = true;
            return false;
        }

        BreakCell(column, row);
        return true;
    }

    /// <summary>
    ///     耐久に関係なく、粒を空にする。
    /// </summary>
    public void BreakCell(int column, int row)
    {
        int index = GetIndex(column, row);
        _cells[index] = CellType.Empty;
        _durabilities[index] = 0;
        _pixels[index] = new Color32(0, 0, 0, 0);
        _isDirty = true;
        _isShadowDirty = true;
    }

    public CellType GetCell(int column, int row)
    {
        return _cells[GetIndex(column, row)];
    }

    /// <summary>
    ///     今の粒の並びを写しとる。掘った跡の記録に使う。
    /// </summary>
    public CellType[] CopyCells()
    {
        return (CellType[])_cells.Clone();
    }

    /// <summary>
    ///     粒が変わっていたら、画像を書き換える。1フレームに1回だけ呼ぶ。
    /// </summary>
    public void UpdateTexture()
    {
        if (!_isDirty)
        {
            return;
        }

        _texture.SetPixelData(_pixels, 0);
        _texture.Apply(false);
        _isDirty = false;
    }

    /// <summary>
    ///     影の形の作り直しが終わったあとにフラグを戻す。
    /// </summary>
    public void ClearShadowDirty()
    {
        _isShadowDirty = false;
    }

    private void OnDestroy()
    {
        // コードで作った画像は自動では消えないので、自分で消す。
        Destroy(_sprite);
        Destroy(_texture);
    }

    /// <summary>
    ///     列と行から配列の番号を求める。行は上から数える。
    /// </summary>
    private int GetIndex(int column, int row)
    {
        // 画像は下の行から順に並ぶので、上下を逆にする。
        int rowFromBottom = _rowCount - 1 - row;
        return rowFromBottom * _columnCount + column;
    }
}
