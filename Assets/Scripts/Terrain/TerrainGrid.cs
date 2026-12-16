using System.Collections.Generic;
using UnityEngine;

/// <summary>
///     地形の窓口。ほかのスクリプトは TerrainChunk を直接触らず、ここを使う。
///     このオブジェクトの位置が、地表の真ん中になる。
/// </summary>
/// <remarks>
///     列は左から、行は地表から数える。区切りは数枚だけ用意し、
///     画面の上へ過ぎたものを下へ移して使い回す。
/// </remarks>
public class TerrainGrid : MonoBehaviour
{
    public const int WidthInBlocks = 16;
    public const int ChunkHeightInBlocks = 8;
    public const int CellsPerBlock = 8; // 1ブロックの1辺は8粒

    private const int ColumnCount = WidthInBlocks * CellsPerBlock;
    private const int RowsPerChunk = ChunkHeightInBlocks * CellsPerBlock;

    [SerializeField, Tooltip("地面の一区切りのプレハブ")]
    private TerrainChunk _chunkPrefab;

    [SerializeField, Tooltip("区切りの中身を決めるもの")]
    private TerrainGenerator _generator;

    [SerializeField, Range(4, 10), Tooltip("用意する区切りの数。1つで縦8ブロック分。画面の高さ（18ブロック）より十分多くする")]
    private int _chunkCount = 5;

    // 上から順に並んでいる。先頭が、いちばん上の区切り。
    private readonly List<TerrainChunk> _chunks = new List<TerrainChunk>();

    // いちばん上の区切りが、地表から数えて何番目か（0から）。
    private int _firstChunkNumber;

    // これから調べる鉱石の粒。毎回作らずに使い回す。
    private readonly Stack<Vector2Int> _oreCells = new Stack<Vector2Int>();

    private void Awake()
    {
        CreateChunks(0);
    }

    private void LateUpdate()
    {
        // このフレームで削れた分を、最後にまとめて画像へ反映する。
        foreach (TerrainChunk chunk in _chunks)
        {
            chunk.UpdateTexture();
        }
    }

    /// <summary>
    ///     地面を最初から作り直す。
    /// </summary>
    /// <param name="firstChunkNumber">何番目の区切りから作るか（0が地表）。</param>
    public void Rebuild(int firstChunkNumber)
    {
        foreach (TerrainChunk chunk in _chunks)
        {
            Destroy(chunk.gameObject);
        }

        _chunks.Clear();
        CreateChunks(firstChunkNumber);
    }

    /// <summary>
    ///     画面の上へ過ぎた区切りを記録し、下へ移して作り直す。画面が進むたびに呼ぶ。
    /// </summary>
    /// <param name="screenTop">画面の上端の高さ（ワールド座標の y）。</param>
    public void ScrollTo(float screenTop)
    {
        while (GetChunkBottom(_firstChunkNumber) > screenTop)
        {
            TerrainChunk chunk = _chunks[0];
            PlayResult.DugChunks.Add(chunk.CopyCells());

            _chunks.RemoveAt(0);
            _chunks.Add(chunk);
            _firstChunkNumber++;

            PlaceChunk(chunk, _firstChunkNumber + _chunks.Count - 1);
        }
    }

    /// <summary>
    ///     まだ残っている区切りも記録する。ゲームが終わったときに1回だけ呼ぶ。
    /// </summary>
    public void RecordRemainingChunks()
    {
        foreach (TerrainChunk chunk in _chunks)
        {
            PlayResult.DugChunks.Add(chunk.CopyCells());
        }
    }

    /// <summary>
    ///     その位置に粒があるかを調べる。弾のように小さいもの用。
    /// </summary>
    public bool IsSolid(Vector2 position)
    {
        Vector2 cell = ToCellPosition(position);
        return GetCell(Mathf.FloorToInt(cell.x), Mathf.FloorToInt(cell.y)) != CellType.Empty;
    }

    /// <summary>
    ///     四角の範囲に粒が1つでもあるかを調べる。自機のように大きさのあるもの用。
    /// </summary>
    public bool IsAreaSolid(Vector2 center, Vector2 size)
    {
        return HasCellInArea(center, size, onlyUnbreakable: false);
    }

    /// <summary>
    ///     四角の範囲に、壊せない粒（左右の壁を含む）が1つでもあるかを調べる。
    /// </summary>
    public bool HasUnbreakableInArea(Vector2 center, Vector2 size)
    {
        return HasCellInArea(center, size, onlyUnbreakable: true);
    }

    private bool HasCellInArea(Vector2 center, Vector2 size, bool onlyUnbreakable)
    {
        // 行は下へ向かって増えるので、四角の左上がいちばん小さい番号になる。
        Vector2 topLeft = ToCellPosition(center + new Vector2(-size.x, size.y) / 2f);
        Vector2 bottomRight = ToCellPosition(center + new Vector2(size.x, -size.y) / 2f);

        int firstColumn = Mathf.FloorToInt(topLeft.x);
        int lastColumn = Mathf.CeilToInt(bottomRight.x) - 1;
        int firstRow = Mathf.FloorToInt(topLeft.y);
        int lastRow = Mathf.CeilToInt(bottomRight.y) - 1;

        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                CellType cell = GetCell(column, row);
                if (onlyUnbreakable)
                {
                    if (cell == CellType.Unbreakable)
                    {
                        return true;
                    }
                }
                else if (cell != CellType.Empty)
                {
                    return true;
                }
            }
        }

        return false;
    }

    /// <summary>
    ///     円の中の粒を削る。鉱石は、1粒でも壊れるとかたまりごとはじける。
    /// </summary>
    /// <param name="center">円の中心（ワールド座標）。</param>
    /// <param name="radius">円の半径（ブロック）。</param>
    /// <param name="power">粒の耐久を減らす量。</param>
    public DigResult Dig(Vector2 center, float radius, int power)
    {
        Vector2 centerCell = ToCellPosition(center);
        float radiusInCells = radius * CellsPerBlock;

        // 円を囲む四角の範囲だけを調べる。
        int firstColumn = Mathf.FloorToInt(centerCell.x - radiusInCells);
        int lastColumn = Mathf.FloorToInt(centerCell.x + radiusInCells);
        int firstRow = Mathf.FloorToInt(centerCell.y - radiusInCells);
        int lastRow = Mathf.FloorToInt(centerCell.y + radiusInCells);

        DigResult result = new DigResult();
        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                // 粒の真ん中が円の外なら、何もしない。
                float x = column + 0.5f - centerCell.x;
                float y = row + 0.5f - centerCell.y;
                if (x * x + y * y <= radiusInCells * radiusInCells)
                {
                    DamageCell(column, row, power, ref result);
                }
            }
        }

        return result;
    }

    /// <summary>
    ///     粒を1つ削り、壊れたら result に数を足す。
    /// </summary>
    private void DamageCell(int column, int row, int power, ref DigResult result)
    {
        if (!IsInGround(column, row))
        {
            return;
        }

        TerrainChunk chunk = GetChunk(row);
        int rowInChunk = row % RowsPerChunk;
        CellType type = chunk.GetCell(column, rowInChunk);

        if (!chunk.DamageCell(column, rowInChunk, power))
        {
            return;
        }

        switch (type)
        {
            case CellType.Soil:
                result.SoilCount++;
                break;

            case CellType.Rock:
                result.RockCount++;
                break;

            case CellType.Ore:
                // 今壊した1粒と、つながっている残りを足す。
                result.OreCount += 1 + BreakConnectedOre(column, row);
                result.OreLumpCount++;
                break;
        }
    }

    /// <summary>
    ///     壊れた鉱石の粒から上下左右にたどって、つながっている鉱石を全部壊す。
    /// </summary>
    /// <returns>壊した粒の数（最初の1粒は含まない）。</returns>
    private int BreakConnectedOre(int column, int row)
    {
        int brokenCount = 0;
        _oreCells.Push(new Vector2Int(column, row));

        while (_oreCells.Count > 0)
        {
            Vector2Int cell = _oreCells.Pop();
            brokenCount += BreakOreCell(cell.x - 1, cell.y);
            brokenCount += BreakOreCell(cell.x + 1, cell.y);
            brokenCount += BreakOreCell(cell.x, cell.y - 1);
            brokenCount += BreakOreCell(cell.x, cell.y + 1);
        }

        return brokenCount;
    }

    /// <summary>
    ///     鉱石の粒なら壊して、その隣も調べるように予約する。
    /// </summary>
    /// <returns>壊したら 1、鉱石でなければ 0。</returns>
    private int BreakOreCell(int column, int row)
    {
        if (!IsInGround(column, row) || GetCell(column, row) != CellType.Ore)
        {
            return 0;
        }

        GetChunk(row).BreakCell(column, row % RowsPerChunk);
        _oreCells.Push(new Vector2Int(column, row));
        return 1;
    }

    /// <summary>
    ///     粒の種類を調べる。地面の外の場所にも答える。
    /// </summary>
    private CellType GetCell(int column, int row)
    {
        if (IsInGround(column, row))
        {
            return GetChunk(row).GetCell(column, row % RowsPerChunk);
        }

        // 地表より上と、画面の上へ過ぎた所は空。左右の外側と、まだ作っていない下は壁。
        bool isAbove = row < _firstChunkNumber * RowsPerChunk;
        bool isBesideGround = column < 0 || column >= ColumnCount;
        return isAbove && !isBesideGround ? CellType.Empty : CellType.Unbreakable;
    }

    /// <summary>
    ///     今ある区切りの中の粒なら true。
    /// </summary>
    private bool IsInGround(int column, int row)
    {
        int firstRow = _firstChunkNumber * RowsPerChunk;
        int endRow = firstRow + _chunks.Count * RowsPerChunk;
        return column >= 0 && column < ColumnCount && row >= firstRow && row < endRow;
    }

    private TerrainChunk GetChunk(int row)
    {
        return _chunks[row / RowsPerChunk - _firstChunkNumber];
    }

    /// <summary>
    ///     ワールド座標を「左から何列目、地表から何行目」に直す。
    /// </summary>
    private Vector2 ToCellPosition(Vector2 position)
    {
        Vector2 surface = transform.position;
        return new Vector2(
            (position.x - surface.x + WidthInBlocks / 2f) * CellsPerBlock,
            (surface.y - position.y) * CellsPerBlock);
    }

    private float GetChunkBottom(int chunkNumber)
    {
        return transform.position.y - (chunkNumber + 1) * ChunkHeightInBlocks;
    }

    private void CreateChunks(int firstChunkNumber)
    {
        PlayResult.Clear();
        PlayResult.FirstChunkNumber = firstChunkNumber;
        _generator.ChooseNewPath();
        _firstChunkNumber = firstChunkNumber;

        for (int i = 0; i < _chunkCount; i++)
        {
            TerrainChunk chunk = Instantiate(_chunkPrefab, transform);
            chunk.Initialize(ColumnCount, RowsPerChunk, CellsPerBlock);
            _chunks.Add(chunk);
            PlaceChunk(chunk, firstChunkNumber + i);
        }
    }

    /// <summary>
    ///     区切りを正しい深さに置いて、中身を作る。
    /// </summary>
    private void PlaceChunk(TerrainChunk chunk, int chunkNumber)
    {
        chunk.transform.localPosition = new Vector3(0f, -chunkNumber * ChunkHeightInBlocks, 0f);
        _generator.Fill(chunk, chunkNumber);
    }
}
