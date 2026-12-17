using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
///     プレイ中の画面に、深さ・スコア・レベル・ダッシュを表示する。
/// </summary>
public class Hud : MonoBehaviour
{
    private const float GoalDepthKm = 6400f;

    [Header("画面の部品")]
    [SerializeField] private TMP_Text _depthText;
    [SerializeField] private TMP_Text _remainText;
    [SerializeField] private Slider _depthGauge;
    [SerializeField] private TMP_Text _scoreText;
    [SerializeField] private TMP_Text _levelText;
    [SerializeField] private Slider _levelGauge;
    [SerializeField] private Slider _dashGauge;

    [Header("仮の値（あとで本物の値に差し替える）")]
    [SerializeField, Range(0f, 6400f)] private float _testDepthKm = 1234f;
    [SerializeField] private int _testScore = 5000;
    [SerializeField, Range(1, 10)] private int _testLevel = 3;
    [SerializeField, Range(0f, 1f)] private float _testLevelRatio = 0.4f;
    [SerializeField, Range(0f, 1f)] private float _testDashRatio = 0.5f;

    private void Update()
    {
        Show(_testDepthKm, _testScore, _testLevel, _testLevelRatio, _testDashRatio);
    }

    private void Show(float depthKm, int score, int level, float levelRatio, float dashRatio)
    {
        _depthText.text = $"{depthKm:N0} km";
        _remainText.text = $"あと {GoalDepthKm - depthKm:N0} km";
        _depthGauge.value = depthKm / GoalDepthKm;
        _scoreText.text = $"{score:N0}";
        _levelText.text = $"Lv {level}";
        _levelGauge.value = levelRatio;
        _dashGauge.value = dashRatio;
    }
}
