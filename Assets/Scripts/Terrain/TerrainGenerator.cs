using UnityEngine;

/// <summary>
///     地面の区切りの中身を決める。土で埋めてから、岩などのかたまりをばらまく。
/// </summary>
public class TerrainGenerator : MonoBehaviour
{
    // 壊せないかたまりが通り道に重なったとき、別の場所を探し直す回数。
    private const int MaxPlacementTries = 20;

    [SerializeField, Tooltip("地面を埋める土")]
    private BlockData _soil;

    [SerializeField, Tooltip("地層。浅い順に並べる")]
    private StrataData[] _strata;

    [SerializeField, Tooltip("ステージの長さなどのスクロール設定")]
    private ScrollData _scrollData;

    [SerializeField, Range(1f, 6f), Tooltip("必ず通れる道の幅（ブロック）")]
    private float _pathWidth = 2f;

    [SerializeField, Range(0.005f, 0.06f), Tooltip("道の曲がりやすさ。大きいほど急に曲がる")]
    private float _pathCurve = 0.03f;

    // 道の形を決める数。プレイのたびに変える。
    private float _pathSeed;

    /// <summary>
    ///     通り道の形を新しく決める。地面を最初から作るときに呼ぶ。
    /// </summary>
    public void ChooseNewPath()
    {
        _pathSeed = Random.Range(0f, 1000f);
    }

    /// <summary>
    ///     区切り1つ分の地面を作る。
    /// </summary>
    /// <param name="chunk">中身を入れる区切り。</param>
    /// <param name="chunkNumber">地表から数えて何番目の区切りか（0から）。</param>
    public void Fill(TerrainChunk chunk, int chunkNumber)
    {
        float topDepth = chunkNumber * TerrainGrid.ChunkHeightInBlocks;
        StrataData strata = GetStrata(topDepth);

        FillWithSoil(chunk, strata.SoilTint);

        foreach (LumpSetting lump in strata.Lumps)
        {
            for (int i = 0; i < lump.Count; i++)
            {
                TryPlaceLump(chunk, lump, topDepth);
            }
        }
    }

    /// <summary>
    ///     通り道の真ん中が、左右どこにあるかを求める（画面の中央が0）。
    /// </summary>
    /// <param name="depth">地表からの深さ（ブロック）。</param>
    public float GetPathCenter(float depth)
    {
        // PerlinNoise は、なめらかに変わる 0〜1 の数を返す。
        float noise = Mathf.Clamp01(Mathf.PerlinNoise(depth * _pathCurve, _pathSeed));
        float maxOffset = (TerrainGrid.WidthInBlocks - _pathWidth) / 2f;
        return Mathf.Lerp(-maxOffset, maxOffset, noise);
    }

    /// <summary>
    ///     指定した地層を確認しやすい区切り番号を返す（テスト用）。
    /// </summary>
    public int GetSampleChunkNumber(int strataIndex)
    {
        if (_scrollData == null || _strata == null || _strata.Length == 0 || strataIndex <= 0)
        {
            return 0;
        }

        int index = Mathf.Clamp(strataIndex, 0, _strata.Length - 1);
        float startKm = _strata[index].StartDepthKm;
        float endKm = index + 1 < _strata.Length
            ? _strata[index + 1].StartDepthKm
            : ScrollData.GoalDepthKm;
        float sampleBlocks = _scrollData.DepthKmToBlocks((startKm + endKm) * 0.5f);
        return Mathf.FloorToInt(sampleBlocks / TerrainGrid.ChunkHeightInBlocks);
    }

    /// <summary>
    ///     その深さ（ブロック）の地層を探す。
    /// </summary>
    public StrataData GetStrata(float depth)
    {
        if (_scrollData == null || _strata == null || _strata.Length == 0)
        {
            return null;
        }

        float depthKm = _scrollData.BlocksToDepthKm(depth);
        StrataData result = _strata[0];
        foreach (StrataData strata in _strata)
        {
            if (depthKm >= strata.StartDepthKm)
            {
                result = strata;
            }
        }

        return result;
    }

    private void FillWithSoil(TerrainChunk chunk, Color tint)
    {
        for (int row = 0; row < chunk.RowCount; row++)
        {
            for (int column = 0; column < chunk.ColumnCount; column++)
            {
                chunk.SetCell(column, row, _soil, tint);
            }
        }
    }

    private void TryPlaceLump(TerrainChunk chunk, LumpSetting lump, float topDepth)
    {
        float radius = Random.Range(lump.MinRadius, lump.MaxRadius);

        for (int i = 0; i < MaxPlacementTries; i++)
        {
            // 上下は区切りからはみ出さない位置にする。左右の端は、はみ出してもよい。
            float x = Random.Range(-TerrainGrid.WidthInBlocks / 2f, TerrainGrid.WidthInBlocks / 2f);
            float y = Random.Range(radius, TerrainGrid.ChunkHeightInBlocks - radius);

            bool canPlace = lump.Block.Type != CellType.Unbreakable
                || !IsOnPath(x, topDepth + y, radius);
            if (canPlace)
            {
                PlaceLump(chunk, lump.Block, new Vector2(x, y), radius);
                return;
            }
        }

        // 場所が見つからなければ置かない。道をふさぐより、1個少ないほうがよい。
    }

    /// <summary>
    ///     円が通り道に重なるかを調べる。
    /// </summary>
    private bool IsOnPath(float x, float depth, float radius)
    {
        float neededDistance = radius + _pathWidth / 2f;

        // 道は曲がっているので、円の上から下まで1粒ずつ調べる。
        float step = 1f / TerrainGrid.CellsPerBlock;
        for (float y = -radius; y <= radius + step; y += step)
        {
            if (Mathf.Abs(x - GetPathCenter(depth + y)) < neededDistance)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>
    ///     かたまりを1つ置く。
    /// </summary>
    /// <param name="center">x は画面の中央から、y は区切りの上の辺から測った位置（ブロック）。</param>
    private void PlaceLump(TerrainChunk chunk, BlockData block, Vector2 center, float radius)
    {
        // かたまりごとに違う形にするための数。
        float shapeSeed = Random.Range(0f, 1000f);

        // かたまりを囲む四角の範囲だけを調べる。
        float centerColumn = (center.x + TerrainGrid.WidthInBlocks / 2f) * TerrainGrid.CellsPerBlock;
        float centerRow = center.y * TerrainGrid.CellsPerBlock;
        float radiusInCells = radius * TerrainGrid.CellsPerBlock;
        int firstColumn = Mathf.Max(0, Mathf.FloorToInt(centerColumn - radiusInCells));
        int lastColumn = Mathf.Min(chunk.ColumnCount - 1, Mathf.FloorToInt(centerColumn + radiusInCells));
        int firstRow = Mathf.Max(0, Mathf.FloorToInt(centerRow - radiusInCells));
        int lastRow = Mathf.Min(chunk.RowCount - 1, Mathf.FloorToInt(centerRow + radiusInCells));

        for (int row = firstRow; row <= lastRow; row++)
        {
            for (int column = firstColumn; column <= lastColumn; column++)
            {
                // 粒の真ん中が、かたまりの中心からどれだけ離れているか（ブロック）。
                float x = (column + 0.5f - centerColumn) / TerrainGrid.CellsPerBlock;
                float y = (row + 0.5f - centerRow) / TerrainGrid.CellsPerBlock;
                float distance = Mathf.Sqrt(x * x + y * y);
                if (distance > radius)
                {
                    continue;
                }

                // 場所によって半径を縮めて、ふちをでこぼこにする。
                float noise = Mathf.PerlinNoise(shapeSeed + x * 1.5f, shapeSeed + y * 1.5f);
                if (distance <= radius * Mathf.Lerp(0.6f, 1f, noise))
                {
                    // どの層でも見分けられるように、層の色は掛けない。
                    chunk.SetCell(column, row, block, Color.white);
                }
            }
        }
    }
}
