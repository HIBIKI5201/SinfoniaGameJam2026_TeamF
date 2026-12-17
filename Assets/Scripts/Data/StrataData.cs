using System;
using UnityEngine;

/// <summary>
///     地層1つ分の設定。
/// </summary>
[CreateAssetMenu(fileName = "StrataData", menuName = "DEEP BURST/地層")]
public class StrataData : ScriptableObject
{
    [SerializeField, Range(0f, 6400f), Tooltip("この層が始まる深さ（km）")]
    private float _startDepthKm;

    [SerializeField, Tooltip("この層の土に掛ける色。白なら元の色のまま")]
    private Color _soilTint = Color.white;

    [SerializeField, Tooltip("ばらまくかたまり。重なった所は、下に書いたものが優先される")]
    private LumpSetting[] _lumps;

    [SerializeField, Range(0.5f, 30f), Tooltip("この地層で敵が出る間隔（秒）")]
    private float _enemySpawnInterval = 6f;

    [SerializeField, Range(0f, 1f), Tooltip("この地層の明るさ（Global Light 2D の強さ）")]
    private float _brightness = 1f;

    public float StartDepthKm => _startDepthKm;
    public Color SoilTint => _soilTint;
    public LumpSetting[] Lumps => _lumps;
    public float EnemySpawnInterval => _enemySpawnInterval;
    public float Brightness => _brightness;
}

/// <summary>
///     かたまり1種類分の設定。
/// </summary>
[Serializable]
public class LumpSetting
{
    [SerializeField, Tooltip("何のかたまりか")]
    private BlockData _block;

    [SerializeField, Range(0, 30), Tooltip("1区切り（横16×縦8ブロック）に置く個数")]
    private int _count = 3;

    [SerializeField, Range(0.3f, 3f), Tooltip("いちばん小さい半径（ブロック）")]
    private float _minRadius = 0.5f;

    [SerializeField, Range(0.3f, 3f), Tooltip("いちばん大きい半径（ブロック）")]
    private float _maxRadius = 1.5f;

    public BlockData Block => _block;
    public int Count => _count;
    public float MinRadius => _minRadius;
    public float MaxRadius => _maxRadius;
}
