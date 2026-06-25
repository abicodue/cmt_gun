using UnityEngine;

public class TutorialNpcInteract : MonoBehaviour, IInteractable
{
    [Header("NPC Data")]
    [Tooltip("NPC의 머리 위(또는 근처)에 붙여둔 말풍선 UI 스크립트 연결")]
    [SerializeField] private TutorialBubbleUI bubbleUI;
    
    [Tooltip("순서대로 출력될 대사들을 입력하세요 (Enter 키로 여러 줄 작성 가능)")]
    [TextArea(2, 5)]
    [SerializeField] private string[] dialogueLines;

    [Header("Tutorial Events")]
    [Tooltip("3번 대사가 나올 때 옆에 소환(활성화)될 검 오브젝트 (미리 씬에 배치 후 꺼두세요)")]
    [SerializeField] private GameObject tutorialSword;

    private bool isTalking = false;
    private bool hasGivenSword = false;

    private void Start()
    {
        // 만약 오브젝트에 InteractionRange(범위 이탈 감지)가 있다면 자동으로 연결
        InteractionRange interactionRange = GetComponent<InteractionRange>();
        if (interactionRange != null)
        {
            interactionRange.OnPlayerLeave.AddListener(StopDialogue);
        }
    }

    /// <summary>
    /// 상호작용 가능 여부를 반환합니다. (PlayerInteractionDetector에서 호출)
    /// </summary>
    public bool CanInteract(GameObject actor)
    {
        // 언제든 대화 가능 (대화 중이어도 '다음으로 넘기기'를 위해 상호작용 가능)
        return true;
    }

    /// <summary>
    /// 화면 중앙 크로스헤어에 뜰 텍스트 프롬프트를 반환합니다.
    /// </summary>
    public string GetInteractPrompt()
    {
        if (isTalking)
        {
            return "다음 대화 / 스킵하기";
        }
        return "말 걸기";
    }

    /// <summary>
    /// E키(상호작용)를 누르면 실행됩니다.
    /// </summary>
    public void Interact(GameObject actor)
    {
        if (bubbleUI == null)
        {
            Debug.LogError("[TutorialNpc] Bubble UI가 인스펙터에 연결되지 않았습니다!");
            return;
        }

        // 1. 아직 대화 중이 아니라면 대화 시작
        if (!isTalking)
        {
            isTalking = true;
            // 대사가 시작/바뀔 때마다 OnLineChanged가 호출됩니다.
            bubbleUI.StartDialogue(dialogueLines, OnDialogueFinished, OnLineChanged);
        }
        // 2. 이미 대화 중이라면 다음 줄로 넘기거나 타이핑 스킵
        else
        {
            bubbleUI.NextOrSkip();
        }
    }

    /// <summary>
    /// 대사가 모두 끝나면 BubbleUI에서 호출되는 콜백 함수
    /// </summary>
    private void OnDialogueFinished()
    {
        isTalking = false;
        // 필요하다면 여기서 추가 이벤트(예: 퀘스트 시작, 문 열림 등)를 발생시킬 수 있습니다.
    }

    /// <summary>
    /// 플레이어가 범위를 벗어났을 때 대화를 강제로 끄는 함수
    /// </summary>
    public void StopDialogue()
    {
        if (isTalking)
        {
            isTalking = false;
            if (bubbleUI != null)
            {
                bubbleUI.HideDialogue();
            }
            Debug.Log("[TutorialNpc] 플레이어가 멀어져서 대화가 종료되었습니다.");
        }
    }

    /// <summary>
    /// 대사가 하나씩 넘어갈 때마다 호출됩니다. (lineIndex는 0부터 시작)
    /// </summary>
    private void OnLineChanged(int lineIndex)
    {
        // "그리 좋은 무기는 아니지만..." 대사가 배열의 3번째(인덱스 3)일 때
        if (lineIndex == 3 && !hasGivenSword)
        {
            hasGivenSword = true;
            if (tutorialSword != null)
            {
                StartCoroutine(EnableSwordCoroutine());
            }
        }
    }

    private System.Collections.IEnumerator EnableSwordCoroutine()
    {
        yield return new WaitForSeconds(1.0f); // 1초 대기
        
        if (tutorialSword != null)
        {
            tutorialSword.SetActive(true); // 미리 배치해 둔 검 오브젝트 활성화
            // 필요 시 사운드나 뿅! 하는 작은 파티클 등을 추가로 넣을 수 있습니다.
        }
    }
}
