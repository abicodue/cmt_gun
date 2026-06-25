using UnityEngine;
using TMPro;

public class BossAltarInteract : MonoBehaviour, IInteractable
{
    [Header("Boss Summon Settings")]
    [Tooltip("소환할 보스 프리팹을 여기에 넣으세요.")]
    [SerializeField] private GameObject bossPrefab;
    
    [Tooltip("보스가 태어날 위치를 여기에 넣으세요.")]
    [SerializeField] private Transform spawnPoint;

    [Tooltip("소환에 필요한 아이템 ID (기본값: 사슴 트로피)")]
    [SerializeField] private string requiredTrophyId = "material_trophy_deer";

    [Tooltip("소환에 필요한 아이템 개수")]
    [SerializeField] private int requiredTrophyCount = 3;

    [Header("Summon Effects")]
    [Tooltip("소환이 진행되는 5초 동안 바닥에서 피어오를 주황색 불꽃 파티클 프리팹")]
    [SerializeField] private GameObject summonParticlePrefab;

    [Header("UI Settings")]
    [Tooltip("제단 상호작용 시 메시지를 띄울 텍스트 UI (캔버스에 새로 만들어서 드래그 앤 드롭 해주세요)")]
    [SerializeField] private TMP_Text altarMessageText;

    private Coroutine messageCoroutine;
    
    private bool isBossSummoned = false; // 이미 소환되었는지 체크하는 플래그

    public bool CanInteract(GameObject actor)
    {
        if (isBossSummoned) return false;

        // 아이템이 부족해도 상호작용(E) 키를 누를 수 있게 허용합니다. (실패 메시지를 띄우기 위함)
        return true;
    }

    public string GetInteractPrompt()
    {
        if (isBossSummoned)
        {
            return "이미 보스가 소환되었습니다.";
        }

        return $"사슴의 트로피 바치기 ({requiredTrophyCount}개 필요)";
    }

    public void Interact(GameObject actor)
    {
        if (isBossSummoned) return;

        Inventory inventory = actor.GetComponent<Inventory>();
        if (inventory == null) return;

        // 아이템 3개 차감 시도
        if (inventory.TryRemoveItems(requiredTrophyId, requiredTrophyCount))
        {
            ShowAltarMessage("불길한 느낌이 듭니다.");
            isBossSummoned = true;
            SummonBoss();
        }
        else
        {
            ShowAltarMessage("아무 반응이 없습니다.");
            Debug.LogWarning("[BossAltar] 인벤토리에 요구되는 제물이 부족합니다.");
        }
    }

    private void ShowAltarMessage(string message)
    {
        if (altarMessageText == null) return;

        if (messageCoroutine != null)
        {
            StopCoroutine(messageCoroutine);
        }
        messageCoroutine = StartCoroutine(MessageFadeRoutine(message));
    }

    private System.Collections.IEnumerator MessageFadeRoutine(string message)
    {
        altarMessageText.text = message;
        altarMessageText.gameObject.SetActive(true);
        
        Color c = altarMessageText.color;
        c.a = 1f;
        altarMessageText.color = c;

        yield return new WaitForSeconds(1.5f);

        float fadeDuration = 1f;
        float timer = 0f;

        while (timer < fadeDuration)
        {
            timer += Time.deltaTime;
            c.a = Mathf.Lerp(1f, 0f, timer / fadeDuration);
            altarMessageText.color = c;
            yield return null;
        }

        altarMessageText.gameObject.SetActive(false);
    }

    private void SummonBoss()
    {
        if (bossPrefab == null || spawnPoint == null)
        {
            Debug.LogError("[BossAltar] 보스 프리팹이나 스폰 위치(Spawn Point)가 설정되지 않았습니다!");
            return;
        }

        StartCoroutine(SummonBossCoroutine());
    }

    private System.Collections.IEnumerator SummonBossCoroutine()
    {
        Debug.Log("[BossAltar] 제물 바치기 성공! 5초 뒤 보스가 스폰됩니다...");
        
        // 1. 소환 연출 시작 (사운드 및 파티클 재생)
        
        // 보스 BGM을 지금 바로 틀어버림 (초반 5초 빌드업 브금을 활용하기 위함!)
        if (SoundManager.Instance != null)
        {
            // BGM 재생 (크로스페이드 2초)
            SoundManager.Instance.PlayBGM("BGM/BossBGM", fadeDuration: 2f, delay: 0f);
            
            // 만약 브금 외에 웅웅거리는 보조 효과음도 있다면 같이 틀어줌
            SoundManager.Instance.PlaySFXAtPoint("SFX/ThunderStorm", spawnPoint.position);
        }

        GameObject sparkParticle = null;
        if (summonParticlePrefab != null)
        {
            // 불빛이 모여드는 파티클 스폰
            sparkParticle = Instantiate(summonParticlePrefab, spawnPoint.position, spawnPoint.rotation);
        }

        // 5초 대기 (음악이 빌드업되고 파티클이 빨려들어가는 시간)
        yield return new WaitForSeconds(5f);

        // 연출용 파티클 삭제 (알아서 사라지는 파티클이면 안 지워도 되지만 혹시 모르니 제거)
        if (sparkParticle != null)
        {
            Destroy(sparkParticle);
        }

        Debug.Log("[BossAltar] 에이크티르 스폰!");
        
        // 2. 보스 쾅! 등장 (이 타이밍에 브금 하이라이트가 터지면 완벽함)
        Instantiate(bossPrefab, spawnPoint.position, spawnPoint.rotation);
    }
}
