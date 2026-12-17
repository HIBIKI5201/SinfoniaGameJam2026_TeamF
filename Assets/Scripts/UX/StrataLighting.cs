using SymphonyFramework.FermataModule;
using UnityEngine;
using UnityEngine.Rendering.Universal;

/// <summary>
///     現在の地層に合わせて Global Light 2D の強さを変える。
///     開始時はすぐ地層の明るさにし、プレイ中に地層が変わったらゆっくり近づける。
/// </summary>
public class StrataLighting : MonoBehaviour
{
    [Header("参照")]
    [SerializeField, Tooltip("強さを変える Global Light 2D（未設定ならこのオブジェクトから取得）")]
    private Light2D _globalLight;

    [SerializeField, Tooltip("今の地層を調べるための地形生成")]
    private TerrainGenerator _terrainGenerator;

    [SerializeField, Tooltip("進んだ深さを読むためのスクロール")]
    private ScrollRig _scrollRig;

    [Header("明るさの変化")]
    [SerializeField, Range(0.05f, 2f), Tooltip("地層が変わったときに明るさを近づける速さ（1秒あたりの変化量）")]
    private float _changeSpeed = 0.2f;

    /// <summary>現在の Global Light 2D の強さ。</summary>
    public float CurrentIntensity => _globalLight != null ? _globalLight.intensity : 0f;

    private void Awake()
    {
        if (_globalLight == null)
        {
            _globalLight = GetComponent<Light2D>();
        }
    }

    private void Start()
    {
        // シーンの開始時だけは、最初の地層の明るさへすぐ合わせる。
        StrataData strata = GetCurrentStrata();
        if (_globalLight != null && strata != null)
        {
            _globalLight.intensity = strata.Brightness;
        }
    }

    private void Update()
    {
        if (Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        if (_globalLight == null)
        {
            return;
        }

        StrataData strata = GetCurrentStrata();
        if (strata == null)
        {
            return;
        }

        float targetBrightness = strata.Brightness;
        _globalLight.intensity = Mathf.MoveTowards(
            _globalLight.intensity,
            targetBrightness,
            _changeSpeed * Time.deltaTime);
    }

    private StrataData GetCurrentStrata()
    {
        if (_terrainGenerator == null || _scrollRig == null)
        {
            return null;
        }

        return _terrainGenerator.GetStrata(_scrollRig.ScrolledBlocks);
    }
}
