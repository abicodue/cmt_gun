using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Serialization;
using DG.Tweening;

public class SoundManager : MonoBehaviour
{
    public static SoundManager Instance { get; private set; }

    // ==========================================
    // 리소스 로드 캐싱 (팀원 로직 기반)
    // ==========================================
    private readonly Dictionary<string, AudioClip> audioClipCache = new Dictionary<string, AudioClip>();

    [Header("Audio Sources")]
    [Tooltip("배경음악(BGM)을 재생할 전용 오디오 소스 1")]
    [FormerlySerializedAs("bgmSource")]
    [SerializeField] private AudioSource bgmSourceA;
    
    // 크로스페이드를 위해 런타임에 동적으로 생성할 BGM 소스 2 (인스펙터 노출 안 함)
    private AudioSource bgmSourceB;

    [Tooltip("효과음(SFX)을 겹쳐서 재생하기 위한 오디오 소스 풀")]
    [SerializeField] private List<AudioSource> sfxSources = new List<AudioSource>();
    
    [Header("Volume Settings")]
    [Range(0f, 1f)] public float masterVolume = 1f;
    [Range(0f, 1f)] public float bgmVolume = 1f;
    [Range(0f, 1f)] public float sfxVolume = 1f;

    [Header("Pool Settings")]
    [Tooltip("기본적으로 생성해둘 SFX 채널 갯수")]
    public int initialSfxPoolSize = 10;

    // 현재 활성화된 BGM 소스 추적 (true면 A, false면 B)
    private bool isSourceAActive = true;
    private string currentBgmPath = "";

    // 크로스페이드 중복 방지용 시퀀스
    private Sequence bgmCrossfadeSeq;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
            Initialize();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Initialize()
    {
        if (bgmSourceA == null)
        {
            GameObject bgmObjA = new GameObject("BGM_Source_A");
            bgmObjA.transform.SetParent(transform);
            bgmSourceA = bgmObjA.AddComponent<AudioSource>();
            bgmSourceA.loop = true;
            bgmSourceA.playOnAwake = false;
        }

        // B채널은 인스펙터 충돌 방지를 위해 무조건 동적으로 생성
        GameObject bgmObjB = new GameObject("BGM_Source_B");
        bgmObjB.transform.SetParent(transform);
        bgmSourceB = bgmObjB.AddComponent<AudioSource>();
        bgmSourceB.loop = true;
        bgmSourceB.playOnAwake = false;
        bgmSourceB.volume = 0f;

        for (int i = 0; i < initialSfxPoolSize; i++)
        {
            CreateNewSfxSource();
        }
    }

    private AudioSource CreateNewSfxSource()
    {
        GameObject sfxObj = new GameObject($"SFX_Source_{sfxSources.Count}");
        sfxObj.transform.SetParent(transform);
        AudioSource source = sfxObj.AddComponent<AudioSource>();
        source.playOnAwake = false;
        sfxSources.Add(source);
        return source;
    }

    // ==========================================
    // 볼륨 업데이트
    // ==========================================
    public void SetMasterVolume(float volume)
    {
        masterVolume = Mathf.Clamp01(volume);
        UpdateAllVolumes();
    }

    public void SetBgmVolume(float volume)
    {
        bgmVolume = Mathf.Clamp01(volume);
        UpdateAllVolumes();
    }

    public void SetSfxVolume(float volume)
    {
        sfxVolume = Mathf.Clamp01(volume);
        UpdateAllVolumes();
    }

    private void UpdateAllVolumes()
    {
        AudioSource activeSource = isSourceAActive ? bgmSourceA : bgmSourceB;
        if (activeSource != null)
        {
            if (!DOTween.IsTweening(activeSource))
            {
                activeSource.volume = bgmVolume * masterVolume;
            }
        }
    }

    // ==========================================
    // BGM 로직 (동적 로딩 & 크로스페이드)
    // ==========================================
    public void PlayBGM(string resourcePath, float fadeDuration = 2.0f, float delay = 2.0f)
    {
        if (string.IsNullOrEmpty(resourcePath))
        {
            StopBGM(fadeDuration);
            return;
        }

        if (currentBgmPath == resourcePath) return; // 이미 재생 중인 곡 무시

        AudioClip clip = LoadResourceClip(resourcePath);
        if (clip != null)
        {
            currentBgmPath = resourcePath;
            CrossfadeBGM(clip, fadeDuration, delay);
        }
    }

    private void CrossfadeBGM(AudioClip nextClip, float fadeDuration, float delay)
    {
        AudioSource oldSource = isSourceAActive ? bgmSourceA : bgmSourceB;
        AudioSource newSource = isSourceAActive ? bgmSourceB : bgmSourceA;

        if (oldSource.clip == nextClip && oldSource.isPlaying) return;

        // 기존 페이드 시퀀스가 있다면 강제 종료 (오버랩 버그 방지)
        bgmCrossfadeSeq?.Kill();
        bgmCrossfadeSeq = DOTween.Sequence();

        bgmCrossfadeSeq.Append(oldSource.DOFade(0f, fadeDuration));
        
        bgmCrossfadeSeq.AppendCallback(() => 
        {
            oldSource.Stop();
            oldSource.clip = null;
        });

        // 곡 사이의 딜레이
        bgmCrossfadeSeq.AppendInterval(delay);

        bgmCrossfadeSeq.AppendCallback(() => 
        {
            newSource.clip = nextClip;
            newSource.volume = 0f;
            newSource.Play();
            
            // 재생이 완전히 시작되는 안전한 시점에 Active 소스를 전환
            isSourceAActive = !isSourceAActive;
        });

        float targetBgmVol = bgmVolume * masterVolume;
        bgmCrossfadeSeq.Append(newSource.DOFade(targetBgmVol, fadeDuration));
    }

    public void StopBGM(float fadeDuration = 2.0f)
    {
        currentBgmPath = "";
        bgmCrossfadeSeq?.Kill();
        
        bgmSourceA.DOFade(0f, fadeDuration).OnComplete(() => bgmSourceA.Stop());
        bgmSourceB.DOFade(0f, fadeDuration).OnComplete(() => bgmSourceB.Stop());
    }

    // ==========================================
    // 오디오 더킹 (Audio Ducking) - 보스 사망 연출용
    // ==========================================
    public void DuckBGM(float targetVolumeRatio = 0.2f, float duckDuration = 3f, float restoreDuration = 2f)
    {
        StartCoroutine(DuckBGMCoroutine(targetVolumeRatio, duckDuration, restoreDuration));
    }

    private IEnumerator DuckBGMCoroutine(float targetVolumeRatio, float duckDuration, float restoreDuration)
    {
        AudioSource activeSource = isSourceAActive ? bgmSourceA : bgmSourceB;
        float originalVol = bgmVolume * masterVolume;
        float duckedVol = originalVol * targetVolumeRatio;

        // 타겟 소스에 적용 중인 볼륨 트윈만 멈추게 하여 충돌을 방지 (시퀀스 전체를 죽이진 않음)
        activeSource.DOKill();
        
        activeSource.DOFade(duckedVol, 0.3f);
        yield return new WaitForSeconds(duckDuration);
        
        if (activeSource.isPlaying)
        {
            activeSource.DOFade(originalVol, restoreDuration);
        }
    }

    // ==========================================
    // 리소스 캐싱 & 로딩
    // ==========================================
    private AudioClip LoadResourceClip(string resourcePath)
    {
        if (string.IsNullOrWhiteSpace(resourcePath)) return null;

        if (audioClipCache.TryGetValue(resourcePath, out AudioClip cachedClip))
        {
            return cachedClip;
        }

        AudioClip clip = Resources.Load<AudioClip>(resourcePath);
        if (clip != null)
        {
            audioClipCache[resourcePath] = clip;
            return clip;
        }

        AudioSource source = Resources.Load<AudioSource>(resourcePath);
        if (source != null && source.clip != null)
        {
            audioClipCache[resourcePath] = source.clip;
            return source.clip;
        }

        Debug.LogWarning($"[SoundManager] 사운드를 찾을 수 없습니다: {resourcePath}");
        return null;
    }

    // ==========================================
    // SFX 재생 로직 (일반 2D)
    // ==========================================
    public void PlaySFX(string resourcePath, float volumeMultiplier = 1f, float pitch = 1f)
    {
        AudioClip clip = LoadResourceClip(resourcePath);
        if (clip != null) PlaySFX(clip, volumeMultiplier, pitch);
    }

    public void PlaySFX(AudioClip clip, float volumeMultiplier = 1f, float pitch = 1f)
    {
        if (clip == null) return;

        AudioSource source = GetAvailableSfxSource();
        source.volume = sfxVolume * masterVolume * volumeMultiplier;
        source.pitch = pitch;
        source.spatialBlend = 0f;
        source.PlayOneShot(clip);
    }

    // ==========================================
    // SFX 재생 로직 (길이 제한 가능)
    // ==========================================
    public void PlaySFXLimited(AudioClip clip, float maxDuration, float volumeMultiplier = 1f, float pitch = 1f)
    {
        if (clip == null) return;

        AudioSource source = GetAvailableSfxSource();
        source.volume = sfxVolume * masterVolume * volumeMultiplier;
        source.pitch = pitch;
        source.spatialBlend = 0f;
        
        // PlayOneShot은 중간에 끊을 수 없으므로 clip을 직접 할당해서 Play() 합니다.
        source.clip = clip;
        source.Play();

        // 지정된 시간 후에 강제로 멈추는 코루틴 시작
        if (maxDuration > 0f)
        {
            StartCoroutine(StopSourceAfterDelay(source, maxDuration));
        }
    }

    public void PlaySFXAtPointLimited(AudioClip clip, Vector3 position, float maxDuration, float volumeMultiplier = 1f, float pitch = 1f, float maxDistance = 15f)
    {
        if (clip == null) return;

        AudioSource source = GetAvailableSfxSource();
        source.transform.position = position;
        source.volume = sfxVolume * masterVolume * volumeMultiplier;
        source.pitch = pitch;
        
        source.spatialBlend = 1f; 
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 1f;
        source.maxDistance = maxDistance;
        
        source.clip = clip;
        source.Play();

        if (maxDuration > 0f)
        {
            StartCoroutine(StopSourceAfterDelay(source, maxDuration));
        }
    }

    private IEnumerator StopSourceAfterDelay(AudioSource source, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (source != null && source.isPlaying)
        {
            source.Stop();
            source.clip = null;
        }
    }

    // ==========================================
    // 보이스(NPC) 재생 로직 (단일 채널 - 말 끊기 방식)
    // ==========================================
    private AudioSource voiceSource;

    public void PlayVoice(AudioClip clip, float volumeMultiplier = 1f, float pitch = 1f)
    {
        if (clip == null) return;

        // 전용 보이스 소스가 없으면 동적으로 생성
        if (voiceSource == null)
        {
            GameObject go = new GameObject("VoiceSource_Global");
            go.transform.SetParent(transform);
            voiceSource = go.AddComponent<AudioSource>();
        }

        voiceSource.volume = sfxVolume * masterVolume * volumeMultiplier;
        voiceSource.pitch = pitch;
        voiceSource.spatialBlend = 0f; // UI에서 들리므로 2D로 고정

        // PlayOneShot이 아니라 clip을 통째로 갈아끼우고 Play()를 호출하여 이전 말을 즉시 끊어버립니다.
        voiceSource.clip = clip;
        voiceSource.Play();
    }

    // ==========================================
    // SFX 재생 로직 (특정 위치 3D)
    // ==========================================
    public void PlaySFXAtPoint(string resourcePath, Vector3 position, float volumeMultiplier = 1f, float pitch = 1f, float maxDistance = 15f)
    {
        AudioClip clip = LoadResourceClip(resourcePath);
        if (clip != null) PlaySFXAtPoint(clip, position, volumeMultiplier, pitch, maxDistance);
    }

    public void PlaySFXAtPoint(AudioClip clip, Vector3 position, float volumeMultiplier = 1f, float pitch = 1f, float maxDistance = 15f)
    {
        if (clip == null) return;

        AudioSource source = GetAvailableSfxSource();
        source.transform.position = position;
        source.volume = sfxVolume * masterVolume * volumeMultiplier;
        source.pitch = pitch;
        
        source.spatialBlend = 1f; 
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 1f;
        source.maxDistance = maxDistance;
        
        source.PlayOneShot(clip);
    }

    // ==========================================
    // 빈 SFX 채널 찾기
    // ==========================================
    private AudioSource GetAvailableSfxSource()
    {
        // 유저가 인스펙터에서 실수로 빈칸을 추가했거나 씬 이동 중 파괴된 빈 껍데기를 즉시 청소합니다.
        if (sfxSources == null) sfxSources = new List<AudioSource>();
        sfxSources.RemoveAll(source => source == null);

        foreach (var source in sfxSources)
        {
            if (!source.isPlaying)
            {
                return source;
            }
        }
        return CreateNewSfxSource();
    }
}
