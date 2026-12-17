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

    [SerializeField, Tooltip("スコアや深さを読む進行管理")] private GameSession _gameSession;

    private void Update()
    {
        if (_gameSession == null)
        {
            return;
        }

        Show(
            _gameSession.DepthKm,
            _gameSession.Score,
            _gameSession.CurrentLevel,
            _gameSession.LevelProgress,
            _gameSession.DashCooldownProgress);
    }

    private void Show(float depthKm, int score, int level, float levelRatio, float dashRatio)
    {
        _depthText.text = $"{depthKm:N0} km";
        _remainText.text = $"{GoalDepthKm - depthKm:N0} km";
        _depthGauge.value = depthKm / GoalDepthKm;
        _scoreText.text = $"{score:N0}";
        _levelText.text = $"{level}";
        _levelGauge.value = levelRatio;
        _dashGauge.value = dashRatio;
    }
}
