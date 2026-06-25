using UnityEngine;
using UnityEngine.Rendering;

/// <summary>
/// 보스 스폰 및 사망 시 포스트 프로세싱 볼륨(어둠, 안개 등)을 자연스럽게 페이드 인/아웃 해주는 스크립트.
/// </summary>
public class BossAtmosphereVolume : MonoBehaviour
{
    [Header("Fade Settings")]
    [Tooltip("어두워지거나 다시 밝아지는데 걸리는 시간(초)")]
    public float fadeDuration = 3f;

    [Tooltip("보스 스폰 시 재생할 날씨(비구름) 파티클. 없으면 비워둬도 됩니다.")]
    public ParticleSystem weatherParticle;

    [Header("Weather Sound")]
    [Tooltip("비/번개가 치는 폭풍우 앰비언트 사운드 (루프 권장)")]
    public AudioClip weatherAmbientSound;
    
    private Volume volume;
    private EnemyHealth bossHealth;
    private bool isWeatherPlaying = false;
    private AudioSource ambientAudioSource;

    private void Start()
    {
        volume = GetComponent<Volume>();
        // 부모 오브젝트(보스 본체)에 있는 체력 스크립트를 찾아옵니다.
        bossHealth = GetComponentInParent<EnemyHealth>();

        if (volume != null)
        {
            // 시작할 때는 완전히 투명(영향력 0)하게 시작합니다.
            volume.weight = 0f;
        }

        // 시작 시 날씨 파티클이 있다면 일단 멈춰둡니다.
        if (weatherParticle != null)
        {
            weatherParticle.Stop();
            isWeatherPlaying = false;
        }

        // 앰비언트 사운드 소스 자동 생성 및 세팅
        if (weatherAmbientSound != null)
        {
            ambientAudioSource = gameObject.AddComponent<AudioSource>();
            ambientAudioSource.clip = weatherAmbientSound;
            ambientAudioSource.loop = true;
            ambientAudioSource.playOnAwake = false;
            ambientAudioSource.volume = 0f; // 시작할 땐 소리 0
            ambientAudioSource.spatialBlend = 0f; // 맵 전체에 들리게 2D 사운드
            ambientAudioSource.Play();
        }
    }

    private void Update()
    {
        // 보스가 죽었다면 서서히 효과를 없앱니다 (페이드 아웃)
        if (bossHealth != null && bossHealth.IsDead)
        {
            if (volume != null && volume.weight > 0f)
            {
                volume.weight -= Time.deltaTime / fadeDuration;
                
                // 오디오 볼륨도 안개 농도와 똑같이 줄어들게 맞춤
                if (ambientAudioSource != null)
                    ambientAudioSource.volume = volume.weight;
            }
            else if (ambientAudioSource != null && ambientAudioSource.isPlaying)
            {
                ambientAudioSource.Stop(); // 완전히 0이 되면 멈춤
            }

            // 비구름 멈추기 (잔여 파티클은 자연스럽게 떨어지다 사라짐)
            if (weatherParticle != null && isWeatherPlaying)
            {
                weatherParticle.Stop(); // Stop을 쓰면 이미 내린 비는 바닥에 떨어지고 새 비만 안 내림
                isWeatherPlaying = false;
            }
        }
        // 보스가 살아있다면 서서히 효과를 최대로 올립니다 (페이드 인)
        else
        {
            if (volume != null && volume.weight < 1f)
            {
                volume.weight += Time.deltaTime / fadeDuration;
                
                // 오디오 볼륨도 안개 농도와 똑같이 커지게 맞춤
                if (ambientAudioSource != null)
                    ambientAudioSource.volume = volume.weight * (SoundManager.Instance != null ? SoundManager.Instance.bgmVolume * SoundManager.Instance.masterVolume : 1f);
            }

            // 비구름 재생 시작
            if (weatherParticle != null && !isWeatherPlaying)
            {
                weatherParticle.Play();
                isWeatherPlaying = true;
            }
        }
    }
}
