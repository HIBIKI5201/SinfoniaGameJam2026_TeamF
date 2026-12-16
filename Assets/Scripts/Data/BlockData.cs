using UnityEngine;

/// <summary>
///     ブロック1種類分の設定。
/// </summary>
[CreateAssetMenu(fileName = "BlockData", menuName = "DEEP BURST/ブロック")]
public class BlockData : ScriptableObject
{
    [SerializeField, Tooltip("粒の種類")]
    private CellType _type = CellType.Soil;

    [SerializeField, Range(1, 20), Tooltip("何回当てると壊れるか（威力1のとき）。壊せないブロックでは使わない")]
    private int _durability = 1;

    [SerializeField, Tooltip("粒の色。土だけは、層の色が掛け合わされる")]
    private Color _color = Color.white;

    [SerializeField, Range(0f, 1f), Tooltip("粒ごとの明るさのばらつき")]
    private float _colorVariation = 0.25f;

    [SerializeField, Range(0, 1000), Tooltip("1粒壊したときに増えるスコア")]
    private int _scorePerCell;

    [Header("演出")]
    [SerializeField, Tooltip("このブロックが壊れたときの演出")]
    private FeedbackData _breakFeedback;

    public CellType Type => _type;
    public int Durability => _durability;
    public Color Color => _color;
    public float ColorVariation => _colorVariation;
    public int ScorePerCell => _scorePerCell;
    public FeedbackData BreakFeedback => _breakFeedback;
}
