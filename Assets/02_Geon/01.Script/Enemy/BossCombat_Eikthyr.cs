using UnityEngine;

/// <summary>
/// 에이크쉬르 보스 전용 전투 컴포넌트.
/// 비헤이비어 트리에서 애니메이션이 발동될 때, 애니메이션 이벤트와 연동되어
/// 3가지 고유 스킬(광역 벼락, 전방 번개, 근접 들이받기)의 실제 데미지와 이펙트를 처리합니다.
/// </summary>
public class BossCombat_Eikthyr : MonoBehaviour
{
    private EnemyController controller;

    [Header("🔥 광역 벼락 폭발 (AoE Stomp)")]
    public float aoeDamage = 20f;
    public float aoeRange = 4.0f;

    [Header("🔵 광역기 돔(Dome) 연출")]
    [Tooltip("돔에 입힐 반투명 파란색 마테리얼 (보라색 에러가 뜰 경우 직접 만들어서 여기에 넣어주세요!)")]
    public Material customDomeMaterial;
    [Tooltip("돔이 완전히 팽창하는 데 걸리는 시간 (기본: 0.3초)")]
    public float domeExpandDuration = 0.3f;
    [Tooltip("돔이 서서히 사라지는 시간 (기본: 1.0초)")]
    public float domeFadeDuration = 1.0f;
    [Tooltip("돔 색상 (반투명 시안 계열)")]
    public Color domeColor = new Color(0.2f, 0.7f, 1f, 0.25f);
    [Tooltip("돔 발광(Emission) 색상")]
    public Color domeEmissionColor = new Color(0.1f, 0.5f, 1f);
    [Tooltip("돔 발광 강도 (기본: 2)")]
    public float domeEmissionIntensity = 2f;

    [Header("⚡ 광역기 내부 번개 흩뿌리기")]
    [Tooltip("원거리 공격에 쓰는 번개 이펙트를 재활용 (lightningBeamEffectPrefab과 같은 프리팹이면 됨)")]
    public GameObject aoeLightningPrefab;
    [Tooltip("폭발 시 사방으로 뿌릴 번개 줄기 개수 (기본: 8)")]
    public int aoeLightningCount = 8;
    [Tooltip("번개 줄기 크기 배율 (기본: 1)")]
    public float aoeLightningScale = 1f;
    [Tooltip("번개 이펙트가 화면에 남아있는 시간 (기본: 1.5초)")]
    public float aoeLightningDuration = 1.5f;
    [Tooltip("번개가 생성되는 높이 오프셋 (기본: 1)")]
    public float aoeLightningYOffset = 1f;

    [Tooltip("광역기 시전 전조 시간 (애니메이션 0초부터 찍기 전까지의 시간)")]
    public float aoeChargeDuration = 1.5f;
    [Tooltip("광역기 전조 시 보스 몸에서 퍼져나올 둥근 푸른 빛의 범위 (기본: 20)")]
    public float aoeChargeLightRange = 20f;
    [Tooltip("광역기 전조 시 푸른 빛의 최대 눈뽕 강도 (기본: 30)")]
    public float aoeChargeLightIntensity = 30f;

    [Header("⚡ 전방 번개 발사 (Frontal Lightning)")]
    public float lightningDamage = 15f;
    [Tooltip("번개가 닿을 수 있는 최대 사거리")]
    public float lightningMaxDistance = 20f;
    [Tooltip("번개가 발사될 시작 위치 (예: 사슴 뿔에 달린 빈 오브젝트)")]
    public Transform firePoint;
    [Tooltip("일직선으로 꽂힐 번개 빔 이펙트 프리팹 (LineRenderer가 있다면 자동 세팅됨)")]
    public GameObject lightningBeamEffectPrefab;
    [Tooltip("공격 전 기를 모을 때 몸에서 지지직거릴 차징 이펙트")]
    public GameObject chargeEffectPrefab;
    [Tooltip("차징 이펙트의 크기 뻥튀기 배율 (안 보이면 5~10으로 올리세요)")]
    public float chargeEffectScale = 5f;
    [Tooltip("차징 이펙트가 지속되는 시간 (애니메이션 0.7배속 기준 약 1.5초)")]
    public float chargeDuration = 1.5f;
    [Tooltip("기 모을 때 뿜어져 나오는 푸른 빛의 퍼지는 넓이 (기본: 15)")]
    public float chargeLightRange = 15f;
    [Tooltip("기 모을 때 뿜어져 나오는 푸른 빛의 최대 눈뽕(밝기) 강도 (기본: 20)")]
    public float chargeLightIntensity = 20f;

    [Header("🦌 근접 뿔 들이받기 (Melee Ram)")]
    public float meleeDamage = 25f;
    public float meleeRange = 3.5f;
    public float knockbackForce = 10f;
    [Tooltip("들이받기 성공 시 나타날 스파크/충돌 이펙트")]
    public GameObject meleeEffectPrefab;

    // 🔊 공격 사운드는 동적 로딩(Resources) 방식을 사용합니다.

    private void Start()
    {
        controller = GetComponent<EnemyController>();
    }

    // ───────────────────────────────────────────
    // 0.5 광역기(AoE) 전조(기 모으기) 로직
    // 애니메이션 이벤트 이름: OnAoEChargeStartEvent
    // ───────────────────────────────────────────
    public void OnAoEChargeStartEvent()
    {
        Debug.Log("[Boss Eikthyr] 광역기 전조(차징) 시작! - 보스 몸통 중심 파란 불빛 모임");
        // 보스 중심(약간 위쪽)에서 빛이 나도록 설정
        Vector3 lightPos = transform.position + Vector3.up * 1f;
        StartCoroutine(AoEChargeLightCoroutine(lightPos));
    }

    private System.Collections.IEnumerator AoEChargeLightCoroutine(Vector3 spawnPos)
    {
        if (SoundManager.Instance != null)
        {
            SoundManager.Instance.PlaySFXAtPoint("Geon/BossRangeSFX", spawnPos, 1f, 1f, 50f);
        }

        // 2. 하늘에서 꽂히는 번개 빔 생성
        GameObject lightningStrike = null;
        if (lightningBeamEffectPrefab != null)
        {
            // 번개가 꽂힐 하늘 위치 (머리 위 25m)
            Vector3 skyPosition = spawnPos + Vector3.up * 25f;
            
            lightningStrike = Instantiate(lightningBeamEffectPrefab, skyPosition, Quaternion.identity);
            var lightningScript = lightningStrike.GetComponentInChildren<DigitalRuby.LightningBolt.LightningBoltScript>();
            
            if (lightningScript != null)
            {
                lightningScript.StartObject = null;
                lightningScript.EndObject = null;
                lightningScript.StartPosition = skyPosition;
                lightningScript.EndPosition = spawnPos;
                // 굵기를 좀 더 굵게 만들 수 있다면 좋지만 스크립트 접근 제한이 있을 수 있으니 위치만 잡습니다.
            }

            // 번개 빔 자체는 0.3초 뒤에 삭제하여 번쩍! 하고 사라지게 함
            Destroy(lightningStrike, 0.3f);
        }

        // 3. 벼락이 꽂히는 순간의 눈뽕(플래시) 조명 생성
        GameObject flashObj = new GameObject("AoE_Telegraph_Flash");
        flashObj.transform.position = spawnPos;
        Light pointLight = flashObj.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.color = new Color(0.2f, 0.8f, 1f);
        pointLight.range = aoeChargeLightRange * 1.5f; // 평소보다 훨씬 넓게
        pointLight.intensity = aoeChargeLightIntensity * 1.5f; // 평소보다 훨씬 밝게

        // 0.3초 동안 번쩍이고 꺼지는 조명 연출
        float flashDuration = 0.3f;
        float elapsed = 0f;
        while (elapsed < flashDuration)
        {
            elapsed += Time.deltaTime;
            pointLight.intensity = Mathf.Lerp(aoeChargeLightIntensity * 1.5f, 0f, elapsed / flashDuration);
            yield return null;
        }

        Destroy(flashObj);

        // 남은 시간 대기 (애니메이션이 찍을 때까지)
        // aoeChargeDuration이 대략 1.5초라면, 플래시 연출(0.3초)을 빼고 남은 시간을 대기합니다.
        // 하지만 코루틴은 독자적으로 흐르고 상위 이벤트는 이미 돌고 있으므로 이 코루틴은 여기서 끝내도 상관없습니다.
    }

    // ───────────────────────────────────────────
    // 1. 광역기 (AoE) 폭발 로직
    // 애니메이션 이벤트 이름: OnAoEStompEvent
    // ───────────────────────────────────────────
    public void OnAoEStompEvent()
    {
        Debug.Log($"[Boss Eikthyr] 번개 돔 광역 폭발! (데미지: {aoeDamage})");

        // 사운드 재생 (보스는 넓은 구역에서 들리도록 50f 적용)
        if (SoundManager.Instance != null)
            SoundManager.Instance.PlaySFXAtPoint("Geon/BossAoESFX", transform.position, 1f, 1f, 50f);

        // 1. 반투명 발광 돔(Dome) 생성
        StartCoroutine(SpawnDomeCoroutine());

        // 2. 번개를 돔 안팎으로 파치칙 튀도록 비대칭/시차 스폰 (불가사리 형태 파괴)
        if (aoeLightningPrefab != null)
        {
            Vector3 epicenter = transform.position + transform.forward * 1f + Vector3.up * aoeLightningYOffset;
            StartCoroutine(SpawnOrganicLightningCoroutine(epicenter));
        }

        // 3. 폭발 순간 강렬한 섬광(Flash) 빛 추가
        StartCoroutine(AoEFlashCoroutine());

        // 4. 사거리 내에 있는 모든 대상에게 데미지 적용
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, aoeRange);
        foreach (Collider hitCollider in hitColliders)
        {
            if (hitCollider.gameObject == gameObject) continue; // 자기 자신 제외

            IDamageable target = hitCollider.GetComponent<IDamageable>();
            if (target != null && !target.IsDead)
            {
                DamageInfo info = new DamageInfo
                {
                    RawDamage = aoeDamage,
                    Type = DamageType.Magic,
                    Attacker = gameObject,
                    HitPoint = hitCollider.transform.position,
                    HitNormal = (hitCollider.transform.position - transform.position).normalized,
                    KnockbackForce = knockbackForce * 0.5f // 광역기도 살짝 밀려나게
                };
                target.TakeDamage(info);
            }
        }
    }

    /// <summary>
    /// 번개가 '불가사리'처럼 규칙적으로 보이지 않도록, 크기를 극단적으로 비틀고 약간의 시차를 두어 스폰합니다.
    /// </summary>
    private System.Collections.IEnumerator SpawnOrganicLightningCoroutine(Vector3 epicenter)
    {
        for (int i = 0; i < aoeLightningCount; i++)
        {
            Quaternion scatterRotation = Random.rotation;
            GameObject bolt = Instantiate(aoeLightningPrefab, epicenter, scatterRotation);

            // 핵심: 모든 번개의 길이를 균일하게 하지 않고, 어떤 건 짧게, 어떤 건 돔을 뚫고 나가도록 매우 길게 랜덤 설정!
            float randomScale = aoeLightningScale * Random.Range(0.6f, 3.5f);
            bolt.transform.localScale = Vector3.one * randomScale;

            Destroy(bolt, aoeLightningDuration);

            // 한 프레임에 팍! 하고 동시에 나오면 인위적이므로, 0.01~0.03초의 아주 짧은 간격으로 연속적으로 터지게 만듭니다.
            yield return new WaitForSeconds(Random.Range(0.01f, 0.03f));
        }
    }

    /// <summary>
    /// 절차적으로 반투명 발광 구체(돔)를 생성하고 팽창 → 페이드아웃시키는 코루틴.
    /// </summary>
    private System.Collections.IEnumerator SpawnDomeCoroutine()
    {
        // 1. 유니티 기본 구체(Sphere) 동적 생성
        GameObject dome = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        dome.name = "AoE_Dome";
        dome.transform.position = transform.position;
        dome.transform.localScale = Vector3.zero; // 시작 크기: 0

        // 충돌 방지: Collider 즉시 제거
        Collider domeCollider = dome.GetComponent<Collider>();
        if (domeCollider != null) Destroy(domeCollider);

        Renderer domeRenderer = dome.GetComponent<Renderer>();
        Material domeMat = null;

        // 2. 마테리얼 할당 (유저가 직접 넣은 마테리얼 우선 사용, 없으면 URP 호환 기본 쉐이더 시도)
        if (customDomeMaterial != null)
        {
            // 인스턴스를 생성해야 투명도 페이드아웃 효과를 개별 적용 가능
            domeMat = new Material(customDomeMaterial);
        }
        else
        {
            // URP 등에서 Standard가 보라색 에러를 뿜는 것을 방지하기 위해 기본 Unlit 시도
            Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Standard");

            domeMat = new Material(shader);

            // Transparent 세팅
            domeMat.SetFloat("_Mode", 3);
            domeMat.SetInt("_Surface", 1); // URP Transparent
            domeMat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            domeMat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            domeMat.SetInt("_ZWrite", 0);
            domeMat.DisableKeyword("_ALPHATEST_ON");
            domeMat.EnableKeyword("_ALPHABLEND_ON");
            domeMat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            domeMat.renderQueue = 3000;
        }

        // 색상 및 발광 적용
        domeMat.color = domeColor;
        if (domeMat.HasProperty("_EmissionColor"))
        {
            domeMat.EnableKeyword("_EMISSION");
            domeMat.SetColor("_EmissionColor", domeEmissionColor * domeEmissionIntensity);
        }
        else if (domeMat.HasProperty("_BaseColor")) // URP 호환
        {
            domeMat.SetColor("_BaseColor", domeColor);
        }

        domeRenderer.material = domeMat;

        // 3. 팽창 애니메이션 (0 → aoeRange * 2 지름)
        float targetDiameter = aoeRange * 2f;
        float elapsed = 0f;

        while (elapsed < domeExpandDuration)
        {
            elapsed += Time.deltaTime;
            float progress = elapsed / domeExpandDuration;
            // EaseOutQuad: 처음에 빠르게 팽창하고 끝에서 서서히 멈추는 곡선
            float eased = 1f - (1f - progress) * (1f - progress);
            float currentScale = Mathf.Lerp(0f, targetDiameter, eased);
            dome.transform.localScale = new Vector3(currentScale, currentScale, currentScale);
            yield return null;
        }
        dome.transform.localScale = Vector3.one * targetDiameter;

        // 4. 페이드아웃 (서서히 사라지기)
        elapsed = 0f;
        Color startColor = domeColor;
        Color startEmission = domeEmissionColor * domeEmissionIntensity;

        while (elapsed < domeFadeDuration)
        {
            elapsed += Time.deltaTime;
            float fadeProgress = elapsed / domeFadeDuration;

            // 알파(투명도)를 서서히 0으로 줄여감
            Color fadedColor = startColor;
            fadedColor.a = Mathf.Lerp(startColor.a, 0f, fadeProgress);
            domeMat.color = fadedColor;

            // 발광도 함께 꺼지도록
            Color fadedEmission = Color.Lerp(startEmission, Color.black, fadeProgress);
            domeMat.SetColor("_EmissionColor", fadedEmission);

            yield return null;
        }

        // 5. 완전히 사라지면 오브젝트 파괴
        Destroy(dome);
    }

    /// <summary>
    /// 폭발 순간 강렬한 번쩍 효과를 내는 섬광(Flash) 빛.
    /// </summary>
    private System.Collections.IEnumerator AoEFlashCoroutine()
    {
        GameObject flashObj = new GameObject("AoE_Flash");
        flashObj.transform.position = transform.position + Vector3.up * 1f;

        Light flash = flashObj.AddComponent<Light>();
        flash.type = LightType.Point;
        flash.color = new Color(0.3f, 0.8f, 1f);
        flash.range = aoeRange * 3f;
        flash.intensity = 50f; // 강렬한 섬광

        // 0.3초에 걸쳐 급속히 감소
        float elapsed = 0f;
        float flashDuration = 0.3f;
        while (elapsed < flashDuration)
        {
            elapsed += Time.deltaTime;
            flash.intensity = Mathf.Lerp(50f, 0f, elapsed / flashDuration);
            yield return null;
        }

        Destroy(flashObj);
    }

    // ───────────────────────────────────────────
    // 1.5 전방 번개 차징(기 모으기) 로직
    // 애니메이션 이벤트 이름: OnChargeStartEvent
    // ───────────────────────────────────────────
    public void OnChargeStartEvent()
    {
        Debug.Log("[Boss Eikthyr] 번개 공격 전조(차징) 시작! - 빛과 스파크 연출");
        
        Transform spawnTrans = firePoint != null ? firePoint : transform;

        // 1. 기존 파티클 이펙트 (원한다면 유지, 안 쓸 거면 에디터에서 비워두면 됨)
        if (chargeEffectPrefab != null)
        {
            GameObject chargeVfx = Instantiate(chargeEffectPrefab, spawnTrans.position, Quaternion.identity, spawnTrans);
            chargeVfx.transform.localScale = Vector3.one * chargeEffectScale;
            Destroy(chargeVfx, chargeDuration);
        }
        
        StartCoroutine(ChargeLightCoroutine(spawnTrans));

        // [추가됨] 부채꼴 경고 장판(LineRenderer) 그리기
        StartCoroutine(DrawWarningConeCoroutine(transform.position, transform.forward, lightningMaxDistance, 60f, chargeDuration));
    }

    private System.Collections.IEnumerator ChargeLightCoroutine(Transform parentTrans)
    {
        // 빛(Point Light) 생성
        GameObject lightObj = new GameObject("BossChargeLight");
        lightObj.transform.SetParent(parentTrans);
        lightObj.transform.localPosition = Vector3.zero;

        Light pointLight = lightObj.AddComponent<Light>();
        pointLight.type = LightType.Point;
        pointLight.color = new Color(0.2f, 0.8f, 1f); // 찌릿찌릿한 푸른 번개 색상
        pointLight.range = chargeLightRange; // 빛이 퍼지는 범위 (인스펙터 값)
        pointLight.intensity = 0f;

        float elapsed = 0f;
        while (elapsed < chargeDuration)
        {
            elapsed += Time.deltaTime;
            
            // 시간이 지날수록 빛이 설정한 최대 밝기까지 맹렬하게 강해짐
            float baseIntensity = Mathf.Lerp(0f, chargeLightIntensity, elapsed / chargeDuration);
            
            // 파치칙! 하고 불규칙하게 반짝거리는(Flicker) 플래시 효과
            float flicker = Random.Range(0.2f, 1.5f);
            
            pointLight.intensity = baseIntensity * flicker;
            
            yield return null;
        }

        // 공격 발사 직후 빛 삭제
        Destroy(lightObj);
    }

    // ───────────────────────────────────────────
    // 2. 전방 번개 발사 로직 (일직선 빔 방식)
    // 애니메이션 이벤트 이름: OnFrontLightningEvent
    // ───────────────────────────────────────────
    public void OnFrontLightningEvent()
    {
        Debug.Log($"[Boss Eikthyr] 전방 다중 번개 방사! (데미지: {lightningDamage})");

        if (SoundManager.Instance != null)
            SoundManager.Instance.PlaySFXAtPoint("Geon/BossRangeSFX", transform.position, 1f, 1f, 50f);

        Vector3 spawnPosition = firePoint != null ? firePoint.position : transform.position + Vector3.up * 1.5f;
        Vector3 forwardDir = transform.forward;
        
        Collider[] hitColliders = Physics.OverlapSphere(transform.position, lightningMaxDistance);
        foreach (Collider hitCollider in hitColliders)
        {
            if (hitCollider.gameObject == gameObject) continue;

            Vector3 dirToTarget = (hitCollider.transform.position - transform.position).normalized;
            float angleToTarget = Vector3.Angle(forwardDir, dirToTarget);

            if (angleToTarget <= 30f)
            {
                IDamageable target = hitCollider.GetComponentInParent<IDamageable>();
                if (target != null && !target.IsDead)
                {
                    DamageInfo info = new DamageInfo
                    {
                        RawDamage = lightningDamage,
                        Type = DamageType.Ranged,
                        Attacker = gameObject,
                        HitPoint = hitCollider.transform.position,
                        HitNormal = (hitCollider.transform.position - transform.position).normalized,
                        KnockbackForce = knockbackForce * 0.5f
                    };
                    target.TakeDamage(info);
                }
            }
        }

        if (lightningBeamEffectPrefab != null)
        {
            StartCoroutine(RangedFlashCoroutine(spawnPosition));

            int beamCount = 15;
            for (int i = 0; i < beamCount; i++)
            {
                float randomYaw = Random.Range(-45f, 45f);
                float randomPitch = Random.Range(-15f, 25f);
                
                Quaternion spreadRotation = Quaternion.Euler(randomPitch, randomYaw, 0f);
                Vector3 spreadDirection = transform.rotation * spreadRotation * Vector3.forward;

                float randomDistance = lightningMaxDistance * Random.Range(0.6f, 1.1f);
                Vector3 hitPosition = spawnPosition + spreadDirection * randomDistance;

                RaycastHit[] hits = Physics.RaycastAll(spawnPosition, spreadDirection, randomDistance);
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));

                foreach (RaycastHit hit in hits)
                {
                    if (hit.collider.transform.root == transform.root) continue;
                    hitPosition = hit.point;
                    break; 
                }

                GameObject beam = Instantiate(lightningBeamEffectPrefab, spawnPosition, Quaternion.LookRotation(spreadDirection));
                
                var lightningScript = beam.GetComponentInChildren<DigitalRuby.LightningBolt.LightningBoltScript>();
                if (lightningScript != null)
                {
                    lightningScript.StartObject = null;
                    lightningScript.EndObject = null;
                    lightningScript.StartPosition = spawnPosition;
                    lightningScript.EndPosition = hitPosition;
                    
                    float distanceToCenter = Mathf.Abs(randomYaw);
                    float thicknessMultiplier = Mathf.Lerp(1.5f, 0.5f, distanceToCenter / 45f);
                    beam.transform.localScale = Vector3.one * thicknessMultiplier;
                }
                else
                {
                    LineRenderer lr = beam.GetComponentInChildren<LineRenderer>();
                    if (lr != null)
                    {
                        lr.SetPosition(0, spawnPosition);
                        lr.SetPosition(1, hitPosition);
                    }
                }
                
                Destroy(beam, Random.Range(0.4f, 0.7f));
            }
        }
    }

    private System.Collections.IEnumerator RangedFlashCoroutine(Vector3 spawnPos)
    {
        GameObject flashObj = new GameObject("Ranged_Flash");
        flashObj.transform.position = spawnPos;

        Light flash = flashObj.AddComponent<Light>();
        flash.type = LightType.Point;
        flash.color = new Color(0.3f, 0.8f, 1f);
        flash.range = lightningMaxDistance * 0.8f;
        flash.intensity = 80f;

        float elapsed = 0f;
        float flashDuration = 0.2f;
        while (elapsed < flashDuration)
        {
            elapsed += Time.deltaTime;
            flash.intensity = Mathf.Lerp(80f, 0f, elapsed / flashDuration);
            yield return null;
        }

        Destroy(flashObj);
    }

    // ───────────────────────────────────────────
    // 3. 근접 뿔 들이받기 로직
    // 애니메이션 이벤트 이름: OnMeleeRamEvent
    // ───────────────────────────────────────────
    public void OnMeleeRamEvent()
    {
        if (controller.PlayerTransform == null) return;

        // 1. 타격 순간에 플레이어가 사거리 안에 있는지 검사 (거리 판정)
        float distanceToPlayer = Vector3.Distance(transform.position, controller.PlayerTransform.position);
        
        // 2. 플레이어가 보스의 정면(앞쪽)에 있는지 검사 (각도 판정)
        // transform.forward(보스가 바라보는 방향)와 플레이어를 향하는 방향 사이의 각도 계산
        Vector3 directionToPlayer = (controller.PlayerTransform.position - transform.position).normalized;
        float angleToPlayer = Vector3.Angle(transform.forward, directionToPlayer);

        // 거리가 닿고 & 각도가 정면 기준 60도(좌우 합쳐 120도 부채꼴 영역) 이내일 때만 피격!
        if (distanceToPlayer <= meleeRange + 0.5f && angleToPlayer <= 60f)
        {
            Debug.Log($"[Boss Eikthyr] 뿔 들이받기 적중! (데미지: {meleeDamage})");

            // 사운드 재생 (근접 공격 효과음은 일단 비워둠)
            // if (SoundManager.Instance != null)
            //    SoundManager.Instance.PlaySFXAtPoint("SFX/BossMeleeSFX", transform.position);

            // 타격 이펙트 생성
            if (meleeEffectPrefab != null)
                Instantiate(meleeEffectPrefab, controller.PlayerTransform.position + Vector3.up * 1f, Quaternion.identity);

            IDamageable target = controller.PlayerTransform.GetComponent<IDamageable>();
            if (target != null && !target.IsDead)
            {
                DamageInfo info = new DamageInfo
                {
                    RawDamage = meleeDamage,
                    Type = DamageType.Melee,
                    Attacker = gameObject,
                    HitPoint = controller.PlayerTransform.position,
                    HitNormal = (controller.PlayerTransform.position - transform.position).normalized,
                    KnockbackForce = knockbackForce // 들이받기 특유의 강한 넉백
                };
                target.TakeDamage(info);
            }
        }
        else
        {
            Debug.Log($"[Boss Eikthyr] 뿔 들이받기 헛스윙! (거리: {distanceToPlayer})");
        }
    }

    /// <summary>
    /// LineRenderer를 사용하여 바닥에 부채꼴 모양의 붉은색 경고 영역(장판)을 그리는 코루틴
    /// </summary>
    private System.Collections.IEnumerator DrawWarningConeCoroutine(Vector3 center, Vector3 forwardDir, float radius, float angle, float duration)
    {
        // LineRenderer를 담을 빈 오브젝트 생성
        GameObject lineObj = new GameObject("WarningCone_Telegraph");
        lineObj.transform.position = center + Vector3.up * 0.15f; // 바닥에 파묻히지 않게 살짝 띄움
        
        LineRenderer lr = lineObj.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.startWidth = 0.3f;
        lr.endWidth = 0.3f;

        // 투명도와 색상 설정을 위해 기본 Unlit(또는 Sprite) 매테리얼 생성
        Shader shader = Shader.Find("Universal Render Pipeline/Unlit");
        if (shader == null) shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Unlit/Color");

        Material lineMat = new Material(shader);
        
        // 반투명 빨간색 설정 (만약 URP Unlit을 쓰면 BaseColor를 써야 할 수도 있으나, Sprites/Default 호환을 위해 color 프로퍼티 직접 세팅)
        if (lineMat.HasProperty("_BaseColor"))
            lineMat.SetColor("_BaseColor", new Color(1f, 0.1f, 0.1f, 0.8f));
        else
            lineMat.color = new Color(1f, 0.1f, 0.1f, 0.8f);
            
        lr.material = lineMat;

        int segments = 25; // 부채꼴의 둥근 부분 퀄리티
        lr.positionCount = segments + 3; // 시작점 + 둥근 부분 + 끝점(시작점 복귀)

        float elapsed = 0f;
        while (elapsed < duration)
        {
            elapsed += Time.deltaTime;
            
            // 시인성을 위해 깜빡거리는 효과 (선택사항)
            float alpha = Mathf.PingPong(Time.time * 5f, 0.5f) + 0.3f; 
            
            Color currentColor = new Color(1f, 0.1f, 0.1f, alpha);
            lr.startColor = currentColor;
            lr.endColor = currentColor;

            // 보스가 회전할 수도 있으므로 매 프레임 위치와 방향을 갱신
            Vector3 currentCenter = transform.position + Vector3.up * 0.15f;
            Vector3 currentForward = transform.forward;
            
            lr.SetPosition(0, currentCenter);
            
            float startAngle = -angle / 2f;
            for (int i = 0; i <= segments; i++)
            {
                float currentAngle = startAngle + (angle * ((float)i / segments));
                // 보스 정면을 기준으로 회전된 방향 벡터 계산
                Vector3 pointDir = Quaternion.Euler(0, currentAngle, 0) * currentForward;
                lr.SetPosition(i + 1, currentCenter + pointDir * radius);
            }
            // 마지막으로 다시 중앙으로 돌아와서 선을 닫아 부채꼴 테두리를 완성
            lr.SetPosition(segments + 2, currentCenter);

            yield return null;
        }

        // 전조 시간이 끝나면 (번개가 발사되는 순간) 경고 선 삭제
        Destroy(lineObj);
    }
}
