using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
///     TerrainTest シーン専用。マウスで地面を削って、手触りと重さを確かめる。
///     ゲーム本編では使わない。
/// </summary>
public class TerrainDigTest : MonoBehaviour
{
    [SerializeField] private TerrainGrid _terrain;
    [SerializeField] private Camera _camera;

    [SerializeField, Range(0.1f, 3f), Tooltip("1回で削れる円の半径（ブロック）")]
    private float _radius = 0.6f;

    [SerializeField, Range(1, 20), Tooltip("1回で減らす耐久")]
    private int _power = 1;

    [SerializeField, Range(0.01f, 0.5f), Tooltip("押しっぱなしのとき、何秒ごとに削るか")]
    private float _digInterval = 0.05f;

    [SerializeField, Range(1f, 30f), Tooltip("下へ進む速さ（ブロック/秒）")]
    private float _scrollSpeed = 8f;

    [SerializeField, Range(0, 200), Tooltip("自動で削る回数（1秒あたり）")]
    private int _autoDigsPerSecond = 40;

    private readonly string[] _strataNames = { "土", "岩盤", "マントル" };
    private TerrainGenerator _generator;
    private int _strataIndex;

    private int _oreCount;
    private int _oreLumpCount;

    private float _digTimer;
    private float _autoDigCount;
    private bool _isAutoDigging;
    private float _averageFrameTime;

    private void Awake()
    {
        if (_terrain != null)
        {
            _generator = _terrain.GetComponent<TerrainGenerator>();
        }
    }

    private void Update()
    {
        // 1フレームにかかった時間を、なだらかにならす。
        _averageFrameTime = Mathf.Lerp(_averageFrameTime, Time.unscaledDeltaTime, 0.05f);

        ReadKeys();
        DigWithMouse();

        if (_isAutoDigging)
        {
            DigAutomatically();
        }
    }

    private void ReadKeys()
    {
        Keyboard keyboard = Keyboard.current;
        if (keyboard == null)
        {
            return;
        }

        if (keyboard.digit1Key.wasPressedThisFrame) ShowStrata(0);
        if (keyboard.digit2Key.wasPressedThisFrame) ShowStrata(1);
        if (keyboard.digit3Key.wasPressedThisFrame) ShowStrata(2);
        if (keyboard.rKey.wasPressedThisFrame) ShowStrata(_strataIndex);
        if (keyboard.tKey.wasPressedThisFrame) _isAutoDigging = !_isAutoDigging;
        if (keyboard.sKey.isPressed) ScrollDown();
    }

    private void ShowStrata(int index)
    {
        _strataIndex = index;
        int firstChunkNumber = _generator != null ? _generator.GetSampleChunkNumber(index) : 0;
        _terrain.Rebuild(firstChunkNumber);

        // 作り直した地面の上の端が、画面の上のほうに来るようにする。
        float surface = -firstChunkNumber * TerrainGrid.ChunkHeightInBlocks;
        _camera.transform.position = new Vector3(0f, surface - 7f, -10f);
    }

    private void ScrollDown()
    {
        _camera.transform.position += Vector3.down * (_scrollSpeed * Time.deltaTime);
        _terrain.ScrollTo(_camera.transform.position.y + _camera.orthographicSize);
    }

    private void Dig(Vector2 position)
    {
        DigResult result = _terrain.Dig(position, _radius, _power);
        _oreCount += result.OreCount;
        _oreLumpCount += result.OreLumpCount;
    }

    private void DigWithMouse()
    {
        Mouse mouse = Mouse.current;
        if (mouse == null)
        {
            return;
        }

        // ホイールで削れる大きさを変える。
        float scroll = mouse.scroll.ReadValue().y;
        if (scroll != 0f)
        {
            _radius = Mathf.Clamp(_radius + Mathf.Sign(scroll) * 0.1f, 0.1f, 3f);
        }

        _digTimer -= Time.deltaTime;
        if (mouse.leftButton.isPressed && _digTimer <= 0f)
        {
            Vector2 position = _camera.ScreenToWorldPoint(mouse.position.ReadValue());
            Dig(position);
            _digTimer = _digInterval;
        }
    }

    private void DigAutomatically()
    {
        // 1秒に _autoDigsPerSecond 回になるよう、このフレームの回数をためて使う。
        _autoDigCount += _autoDigsPerSecond * Time.deltaTime;
        while (_autoDigCount >= 1f)
        {
            _autoDigCount -= 1f;

            // 画面に映っている範囲の、でたらめな位置を削る。
            float x = Random.Range(-8f, 8f);
            float y = _camera.transform.position.y + Random.Range(-9f, 9f);
            Dig(new Vector2(x, y));
        }
    }

    private void OnGUI()
    {
        GUI.skin.label.fontSize = Screen.height / 45;
        string text =
            "左クリック（押しっぱなし可）：削る\n" +
            $"ホイール：削れる半径 {_radius:F1} ブロック\n" +
            $"1 / 2 / 3：土 / 岩盤 / マントル（今は {_strataNames[_strataIndex]}）\n" +
            "R：地面を作り直す\n" +
            "S：下へ進む\n" +
            $"T：自動で1秒に{_autoDigsPerSecond}回削る（{(_isAutoDigging ? "オン" : "オフ")}）\n" +
            $"鉱石：{_oreLumpCount} 個（{_oreCount} 粒）\n" +
            $"記録した区切り：{PlayResult.DugChunks.Count}\n" +
            $"1フレーム {_averageFrameTime * 1000f:F1} ミリ秒";
        GUI.Label(new Rect(10, 10, Screen.width / 3f, Screen.height / 2f), text);
    }
}
