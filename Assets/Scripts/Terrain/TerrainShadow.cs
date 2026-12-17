using System.Collections.Generic;
using Unity.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
///     TerrainChunk の粒の並びから影の線を作り、URP の ShadowShape2D に渡す。
/// </summary>
public class TerrainShadow : MonoBehaviour
{
    [SerializeField, Tooltip("影の形を作る元の地形区切り（未設定なら親から取得）")]
    private TerrainChunk _chunk;

    [SerializeField, Range(0, 4), Tooltip("穴のふちから何粒分を明るく残すか（上下左右にこの数だけ粒が残っている所を影にする）")]
    private int _edgeMarginCells = 2;

    private bool[] _shadowCells;
    private readonly List<Vector3> _vertices = new List<Vector3>();

    /// <summary>最後に作った影の線の本数（計測用）。</summary>
    public int LastSegmentCount { get; private set; }

    private void Awake()
    {
        if (_chunk == null)
        {
            _chunk = GetComponentInParent<TerrainChunk>();
        }
    }

    /// <summary>
    ///     必要なら影の形を作り直して ShadowShape2D に渡す。
    ///     TerrainChunk が初期化前ならエラーを出さずに何もしない。
    /// </summary>
    public void UpdateShadowShape(ShadowShape2D shape2D, bool force)
    {
        if (shape2D == null)
        {
            return;
        }

        if (_chunk == null)
        {
            _chunk = GetComponentInParent<TerrainChunk>();
        }

        if (_chunk == null || !_chunk.IsInitialized)
        {
            SetEmptyShape(shape2D);
            return;
        }

        if (!force && !_chunk.IsShadowDirty)
        {
            return;
        }

        _chunk.ClearShadowDirty();
        BuildSegments();
        ApplySegments(shape2D);
    }

    private void BuildSegments()
    {
        _vertices.Clear();

        int cols = _chunk.ColumnCount;
        int rows = _chunk.RowCount;
        int cellCount = cols * rows;
        if (_shadowCells == null || _shadowCells.Length != cellCount)
        {
            _shadowCells = new bool[cellCount];
        }

        int margin = Mathf.Clamp(_edgeMarginCells, 0, 4);

        // 1. 自分が空でなく、上下左右 margin 粒以内もすべて空でない粒だけを「影を作る粒」にする。
        for (int row = 0; row < rows; row++)
        {
            int rowOffset = row * cols;
            for (int col = 0; col < cols; col++)
            {
                _shadowCells[rowOffset + col] = IsShadowCell(col, row, cols, rows, margin);
            }
        }

        float cellsPerBlock = _chunk.CellsPerBlock;
        float halfWidth = cols * 0.5f;

        // 2. 横の境界線（上辺・下辺）をまっすぐ続く分だけ 1 本にまとめて追加する。
        for (int row = 0; row < rows; row++)
        {
            float topY = -row / cellsPerBlock;
            float bottomY = -(row + 1) / cellsPerBlock;
            int rowOffset = row * cols;

            // 上側の境界（時計回りで左→右：進行方向の右側が影側）
            int startCol = -1;
            for (int col = 0; col <= cols; col++)
            {
                bool hasEdge = col < cols
                    && _shadowCells[rowOffset + col]
                    && (row == 0 || !_shadowCells[(row - 1) * cols + col]);

                if (hasEdge)
                {
                    if (startCol < 0)
                    {
                        startCol = col;
                    }
                }
                else if (startCol >= 0)
                {
                    float x0 = (startCol - halfWidth) / cellsPerBlock;
                    float x1 = (col - halfWidth) / cellsPerBlock;
                    _vertices.Add(new Vector3(x0, topY, 0f));
                    _vertices.Add(new Vector3(x1, topY, 0f));
                    startCol = -1;
                }
            }

            // 下側の境界（時計回りで右→左：進行方向の右側が影側）
            startCol = -1;
            for (int col = 0; col <= cols; col++)
            {
                bool hasEdge = col < cols
                    && _shadowCells[rowOffset + col]
                    && (row == rows - 1 || !_shadowCells[(row + 1) * cols + col]);

                if (hasEdge)
                {
                    if (startCol < 0)
                    {
                        startCol = col;
                    }
                }
                else if (startCol >= 0)
                {
                    float x0 = (startCol - halfWidth) / cellsPerBlock;
                    float x1 = (col - halfWidth) / cellsPerBlock;
                    _vertices.Add(new Vector3(x1, bottomY, 0f));
                    _vertices.Add(new Vector3(x0, bottomY, 0f));
                    startCol = -1;
                }
            }
        }

        // 3. 縦の境界線（左辺・右辺）をまっすぐ続く分だけ 1 本にまとめて追加する。
        for (int col = 0; col < cols; col++)
        {
            float leftX = (col - halfWidth) / cellsPerBlock;
            float rightX = (col + 1 - halfWidth) / cellsPerBlock;

            // 左側の境界（時計回りで下→上：進行方向の右側が影側）
            int startRow = -1;
            for (int row = 0; row <= rows; row++)
            {
                bool hasEdge = row < rows
                    && _shadowCells[row * cols + col]
                    && (col == 0 || !_shadowCells[row * cols + col - 1]);

                if (hasEdge)
                {
                    if (startRow < 0)
                    {
                        startRow = row;
                    }
                }
                else if (startRow >= 0)
                {
                    float yTop = -startRow / cellsPerBlock;
                    float yBottom = -row / cellsPerBlock;
                    _vertices.Add(new Vector3(leftX, yBottom, 0f));
                    _vertices.Add(new Vector3(leftX, yTop, 0f));
                    startRow = -1;
                }
            }

            // 右側の境界（時計回りで上→下：進行方向の右側が影側）
            startRow = -1;
            for (int row = 0; row <= rows; row++)
            {
                bool hasEdge = row < rows
                    && _shadowCells[row * cols + col]
                    && (col == cols - 1 || !_shadowCells[row * cols + col + 1]);

                if (hasEdge)
                {
                    if (startRow < 0)
                    {
                        startRow = row;
                    }
                }
                else if (startRow >= 0)
                {
                    float yTop = -startRow / cellsPerBlock;
                    float yBottom = -row / cellsPerBlock;
                    _vertices.Add(new Vector3(rightX, yTop, 0f));
                    _vertices.Add(new Vector3(rightX, yBottom, 0f));
                    startRow = -1;
                }
            }
        }
    }

    private bool IsShadowCell(int col, int row, int cols, int rows, int margin)
    {
        if (_chunk.GetCell(col, row) == CellType.Empty)
        {
            return false;
        }

        // 区切りの外は「埋まっている」とみなす。
        for (int d = 1; d <= margin; d++)
        {
            if (col - d >= 0 && _chunk.GetCell(col - d, row) == CellType.Empty)
            {
                return false;
            }

            if (col + d < cols && _chunk.GetCell(col + d, row) == CellType.Empty)
            {
                return false;
            }

            if (row - d >= 0 && _chunk.GetCell(col, row - d) == CellType.Empty)
            {
                return false;
            }

            if (row + d < rows && _chunk.GetCell(col, row + d) == CellType.Empty)
            {
                return false;
            }
        }

        return true;
    }

    private void ApplySegments(ShadowShape2D shape2D)
    {
        int vertexCount = _vertices.Count;
        LastSegmentCount = vertexCount / 2;

        if (vertexCount == 0)
        {
            SetEmptyShape(shape2D);
            return;
        }

        NativeArray<Vector3> vertices = new NativeArray<Vector3>(vertexCount, Allocator.Temp);
        NativeArray<int> indices = new NativeArray<int>(vertexCount, Allocator.Temp);
        try
        {
            for (int i = 0; i < vertexCount; i++)
            {
                vertices[i] = _vertices[i];
                indices[i] = i;
            }

            shape2D.SetShape(
                vertices,
                indices,
                ShadowShape2D.OutlineTopology.Lines,
                ShadowShape2D.WindingOrder.Clockwise,
                allowContraction: false);
        }
        finally
        {
            vertices.Dispose();
            indices.Dispose();
        }
    }

    private void SetEmptyShape(ShadowShape2D shape2D)
    {
        LastSegmentCount = 0;
        NativeArray<Vector3> vertices = new NativeArray<Vector3>(0, Allocator.Temp);
        NativeArray<int> indices = new NativeArray<int>(0, Allocator.Temp);
        try
        {
            shape2D.SetShape(
                vertices,
                indices,
                ShadowShape2D.OutlineTopology.Lines,
                ShadowShape2D.WindingOrder.Clockwise,
                allowContraction: false);
        }
        finally
        {
            vertices.Dispose();
            indices.Dispose();
        }
    }
}
