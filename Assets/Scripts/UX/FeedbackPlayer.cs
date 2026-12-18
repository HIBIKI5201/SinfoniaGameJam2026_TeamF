using System.Collections.Generic;
using SymphonyFramework.Exceptions;
using SymphonyFramework.FermataModule;
using SymphonyFramework.SonorityModule;
using UnityEngine;
using UnityEngine.Pool;

/// <summary>
///     破片・SE・ヒットストップ・画面の揺れ・光をまとめて再生する。
///     Game シーンに1つだけ置き、演出が起きた場所から直接 Play を呼ぶ。
/// </summary>
public class FeedbackPlayer : MonoBehaviour, IGameplayPausable
{
    private struct ActiveParticle
    {
        public ParticleSystem Instance;
        public ObjectPool<ParticleSystem> Pool;
    }

    [Header("参照")]
    [SerializeField, Tooltip("揺らすカメラのTransform（未設定なら Main Camera を使う）")]
    private Transform _cameraTransform;

    [SerializeField, Tooltip("爆発などの光を再生するプレハブ（空なら光らせない）")]
    private FlashLight _flashLightPrefab;

    [Header("破片の上限")]
    [SerializeField, Range(1, 200), Tooltip("同時に再生できる破片エフェクトの最大数")]
    private int _maxActiveParticles = 32;

    [Header("光の上限")]
    [SerializeField, Range(1, 50), Tooltip("同時に光らせられる演出光の最大数")]
    private int _maxActiveFlashLights = 16;

    private readonly Dictionary<ParticleSystem, ObjectPool<ParticleSystem>> _particlePools
        = new Dictionary<ParticleSystem, ObjectPool<ParticleSystem>>();

    private readonly List<ActiveParticle> _activeParticles = new List<ActiveParticle>();
    private ObjectPool<FlashLight> _flashLightPool;
    private readonly List<FlashLight> _activeFlashLights = new List<FlashLight>();
    private readonly Dictionary<AudioClip, float> _lastSePlayedTimes = new Dictionary<AudioClip, float>();

    private Vector3 _cameraBaseLocalPosition;
    private bool _hasCameraBasePosition;

    private bool _isRegisteredToFermata;
    private bool _isQuitting;
    private bool _isPaused;
    private float _unpausedRealTime;

    private bool _isHitStopActive;
    private float _hitStopRemaining;

    private float _shakeStrength;
    private float _shakeDuration;
    private float _shakeRemaining;

    /// <summary>いま再生中の破片エフェクトの数。</summary>
    public int ActiveParticleCount => _activeParticles.Count;

    /// <summary>いま再生中の演出光の数。</summary>
    public int ActiveFlashLightCount => _activeFlashLights.Count;

    /// <summary>いまヒットストップ中か。</summary>
    public bool IsHitStopActive => _isHitStopActive;

    /// <summary>いま画面が揺れているか。</summary>
    public bool IsShaking => _shakeRemaining > 0f;

    private void Awake()
    {
        ResolveCameraTransform();
    }

    private void OnApplicationQuit()
    {
        _isQuitting = true;
    }

    private void OnEnable()
    {
        _isQuitting = false;

        try
        {
            Fermata.Register(this);
            _isRegisteredToFermata = true;
            _isPaused = Fermata.IsPaused<IGameplayPausable>();
        }
        catch (NotInitializedException)
        {
            _isRegisteredToFermata = false;
        }
    }

    private void OnDisable()
    {
        if (_isRegisteredToFermata && !_isQuitting)
        {
            try
            {
                Fermata.Unregister(this);
            }
            catch (NotInitializedException)
            {
                // Play Mode 終了時など、Fermata が先に終了済みなら何もしない。
            }
        }

        _isRegisteredToFermata = false;
        ClearHitStop();
        ResetCameraPosition();
    }

    private void OnDestroy()
    {
        ClearHitStop();
        ResetCameraPosition();

        _activeParticles.Clear();
        foreach (ObjectPool<ParticleSystem> pool in _particlePools.Values)
        {
            pool.Dispose();
        }

        _particlePools.Clear();

        _activeFlashLights.Clear();
        _flashLightPool?.Dispose();
        _flashLightPool = null;
    }

    private void Update()
    {
        if (_isPaused || Fermata.IsPaused<IGameplayPausable>())
        {
            return;
        }

        float delta = Time.unscaledDeltaTime;
        _unpausedRealTime += delta;

        UpdateHitStop(delta);
        UpdateShake(delta);
        ReleaseFinishedParticles();
        ReleaseFinishedFlashLights();
    }

    /// <summary>
    ///     指定した演出を、指定した位置で再生する。
    ///     データ・プレハブ・SE が空でもエラーを出さずに飛ばす。
    /// </summary>
    public void Play(FeedbackData data, Vector3 position)
    {
        if (data == null)
        {
            return;
        }

        PlayParticle(data, position);
        PlayFlashLight(data, position);
        PlaySe(data);
        StartHitStop(data.HitStopDuration);
        StartShake(data.ShakeStrength, data.ShakeDuration);
    }

    /// <summary>
    ///     ヒットストップを即座に終わらせ、Time.timeScale を 1 に戻す。
    ///     プレイ終了時などに呼ぶ。
    /// </summary>
    public void ClearHitStop()
    {
        _hitStopRemaining = 0f;
        _isHitStopActive = false;
        Time.timeScale = 1f;
    }

    /// <summary>
    ///     ポーズ開始時に、再生中の破片をすべて一時停止する。
    /// </summary>
    public void Pause()
    {
        _isPaused = true;

        for (int i = 0; i < _activeParticles.Count; i++)
        {
            ParticleSystem instance = _activeParticles[i].Instance;
            if (instance != null)
            {
                instance.Pause(true);
            }
        }
    }

    /// <summary>
    ///     ポーズ解除時に、止めていた破片をすべて再開する。
    /// </summary>
    public void Resume()
    {
        _isPaused = false;

        for (int i = 0; i < _activeParticles.Count; i++)
        {
            ParticleSystem instance = _activeParticles[i].Instance;
            if (instance != null)
            {
                instance.Play(true);
            }
        }
    }

    private void PlayParticle(FeedbackData data, Vector3 position)
    {
        PlayParticlePrefab(data.ParticlePrefab, data, position, data.OverrideParticles);
        PlayParticlePrefab(data.SheetParticlePrefab, data, position, false);
    }

    private void PlayParticlePrefab(ParticleSystem prefab, FeedbackData data, Vector3 position, bool overrideParticles)
    {
        if (prefab == null)
        {
            return;
        }

        if (overrideParticles && data.ParticleCount <= 0)
        {
            return;
        }

        // 上限に達したら、いちばん古い破片を回収して新しい破片を優先する。
        while (_activeParticles.Count >= _maxActiveParticles && _activeParticles.Count > 0)
        {
            ActiveParticle oldest = _activeParticles[0];
            _activeParticles.RemoveAt(0);
            if (oldest.Instance != null)
            {
                oldest.Instance.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                oldest.Pool.Release(oldest.Instance);
            }
        }

        ObjectPool<ParticleSystem> pool = GetOrCreatePool(prefab);
        ParticleSystem instance = pool.Get();

        instance.transform.position = new Vector3(position.x, position.y, 0f);
        instance.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = instance.main;
        ParticleSystem.EmissionModule emission = instance.emission;

        if (overrideParticles)
        {
            main.startColor = data.GetParticleStartColor();
            emission.enabled = false;
            instance.Emit(data.ParticleCount);
            instance.Play(true);
        }
        else
        {
            main.startColor = prefab.main.startColor;
            emission.enabled = prefab.emission.enabled;
            instance.Play(true);
        }

        if (_isPaused || Fermata.IsPaused<IGameplayPausable>())
        {
            instance.Pause(true);
        }

        _activeParticles.Add(new ActiveParticle
        {
            Instance = instance,
            Pool = pool,
        });
    }

    private ObjectPool<ParticleSystem> GetOrCreatePool(ParticleSystem prefab)
    {
        if (_particlePools.TryGetValue(prefab, out ObjectPool<ParticleSystem> existingPool))
        {
            return existingPool;
        }

        ObjectPool<ParticleSystem> newPool = new ObjectPool<ParticleSystem>(
            createFunc: () => Instantiate(prefab, transform),
            actionOnGet: ps => ps.gameObject.SetActive(true),
            actionOnRelease: ps =>
            {
                if (ps != null)
                {
                    ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
                    ps.gameObject.SetActive(false);
                }
            },
            actionOnDestroy: ps =>
            {
                if (ps != null)
                {
                    Destroy(ps.gameObject);
                }
            },
            collectionCheck: false,
            defaultCapacity: 16,
            maxSize: Mathf.Max(1, _maxActiveParticles));

        _particlePools.Add(prefab, newPool);
        return newPool;
    }

    private void ReleaseFinishedParticles()
    {
        for (int i = _activeParticles.Count - 1; i >= 0; i--)
        {
            ActiveParticle entry = _activeParticles[i];
            if (entry.Instance == null)
            {
                _activeParticles.RemoveAt(i);
                continue;
            }

            if (!entry.Instance.IsAlive(true))
            {
                _activeParticles.RemoveAt(i);
                entry.Pool.Release(entry.Instance);
            }
        }
    }

    private void PlayFlashLight(FeedbackData data, Vector3 position)
    {
        if (_flashLightPrefab == null || data.FlashIntensity <= 0f || data.FlashDuration <= 0f)
        {
            return;
        }

        // 上限に達したら、いちばん古い光を回収して新しい光を優先する。
        while (_activeFlashLights.Count >= _maxActiveFlashLights && _activeFlashLights.Count > 0)
        {
            FlashLight oldest = _activeFlashLights[0];
            _activeFlashLights.RemoveAt(0);
            if (oldest != null && _flashLightPool != null)
            {
                oldest.Stop();
                _flashLightPool.Release(oldest);
            }
        }

        ObjectPool<FlashLight> pool = GetOrCreateFlashLightPool();
        FlashLight instance = pool.Get();
        instance.transform.position = new Vector3(position.x, position.y, 0f);
        instance.Play(data.FlashColor, data.FlashIntensity, data.FlashRadius, data.FlashDuration);
        _activeFlashLights.Add(instance);
    }

    private ObjectPool<FlashLight> GetOrCreateFlashLightPool()
    {
        if (_flashLightPool != null)
        {
            return _flashLightPool;
        }

        _flashLightPool = new ObjectPool<FlashLight>(
            createFunc: () => Instantiate(_flashLightPrefab, transform),
            actionOnGet: flash => flash.gameObject.SetActive(true),
            actionOnRelease: flash =>
            {
                if (flash != null)
                {
                    flash.Stop();
                    flash.gameObject.SetActive(false);
                }
            },
            actionOnDestroy: flash =>
            {
                if (flash != null)
                {
                    Destroy(flash.gameObject);
                }
            },
            collectionCheck: false,
            defaultCapacity: 4,
            maxSize: Mathf.Max(1, _maxActiveFlashLights));

        return _flashLightPool;
    }

    private void ReleaseFinishedFlashLights()
    {
        for (int i = _activeFlashLights.Count - 1; i >= 0; i--)
        {
            FlashLight flash = _activeFlashLights[i];
            if (flash == null)
            {
                _activeFlashLights.RemoveAt(i);
                continue;
            }

            if (!flash.IsPlaying)
            {
                _activeFlashLights.RemoveAt(i);
                _flashLightPool?.Release(flash);
            }
        }
    }

    private void PlaySe(FeedbackData data)
    {
        AudioClip clip = data.SeClip;
        if (clip == null || data.SeVolume <= 0f)
        {
            return;
        }

        float minInterval = data.SeMinInterval;
        if (minInterval > 0f && _lastSePlayedTimes.TryGetValue(clip, out float lastPlayedTime))
        {
            if (_unpausedRealTime - lastPlayedTime < minInterval)
            {
                return;
            }
        }

        AudioSource seSource;
        try
        {
            if (!Sonority.TryGetSource(AudioGroupTypeEnum.SE.ToString(), out seSource) || seSource == null)
            {
                return;
            }
        }
        catch (NotInitializedException)
        {
            return;
        }

        seSource.PlayOneShot(clip, data.SeVolume);
        _lastSePlayedTimes[clip] = _unpausedRealTime;
    }

    private void StartHitStop(float duration)
    {
        if (duration <= 0f)
        {
            return;
        }

        // 重なったときは足さず、残りが長いほうを採用する。
        if (duration > _hitStopRemaining)
        {
            _hitStopRemaining = duration;
        }

        if (!_isHitStopActive)
        {
            _isHitStopActive = true;
            Time.timeScale = 0f;
        }
    }

    private void UpdateHitStop(float delta)
    {
        if (!_isHitStopActive)
        {
            return;
        }

        _hitStopRemaining -= delta;
        if (_hitStopRemaining <= 0f)
        {
            ClearHitStop();
        }
    }

    private void StartShake(float strength, float duration)
    {
        if (strength <= 0f || duration <= 0f)
        {
            return;
        }

        ResolveCameraTransform();
        if (_cameraTransform == null)
        {
            return;
        }

        // 重なったときは、いま残っている揺れより強いほうを採用する。
        float currentStrength = _shakeRemaining > 0f && _shakeDuration > 0f
            ? _shakeStrength * (_shakeRemaining / _shakeDuration)
            : 0f;

        if (strength >= currentStrength)
        {
            _shakeStrength = strength;
            _shakeDuration = duration;
            _shakeRemaining = duration;
        }
    }

    private void UpdateShake(float delta)
    {
        if (_shakeRemaining <= 0f)
        {
            return;
        }

        _shakeRemaining -= delta;
        if (_shakeRemaining <= 0f)
        {
            ResetCameraPosition();
            return;
        }

        if (_cameraTransform == null)
        {
            return;
        }

        float ratio = _shakeDuration > 0f ? _shakeRemaining / _shakeDuration : 0f;
        float currentStrength = _shakeStrength * ratio;
        Vector2 offset = Random.insideUnitCircle * currentStrength;
        _cameraTransform.localPosition = _cameraBaseLocalPosition + new Vector3(offset.x, offset.y, 0f);
    }

    private void ResolveCameraTransform()
    {
        if (_cameraTransform == null && Camera.main != null)
        {
            _cameraTransform = Camera.main.transform;
        }

        if (_cameraTransform != null && !_hasCameraBasePosition)
        {
            _cameraBaseLocalPosition = _cameraTransform.localPosition;
            _hasCameraBasePosition = true;
        }
    }

    private void ResetCameraPosition()
    {
        _shakeStrength = 0f;
        _shakeDuration = 0f;
        _shakeRemaining = 0f;

        if (_cameraTransform != null && _hasCameraBasePosition)
        {
            _cameraTransform.localPosition = _cameraBaseLocalPosition;
        }
    }
}
