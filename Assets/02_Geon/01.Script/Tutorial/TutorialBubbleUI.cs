using UnityEngine;
using TMPro;
using System.Collections;

public class TutorialBubbleUI : MonoBehaviour
{
    [Header("UI References")]
    [Tooltip("말풍선 배경 이미지와 텍스트를 모두 포함하는 최상위 부모 오브젝트")]
    [SerializeField] private GameObject bubbleRoot;
    
    [Tooltip("실제 대사가 출력될 TextMeshPro (NanumBarunGothic SDF 사용 권장)")]
    [SerializeField] private TMP_Text dialogueText;

    [Header("Settings")]
    [Tooltip("글자가 하나씩 나오는 속도 (초 단위, 작을수록 빠름)")]
    [SerializeField] private float typingSpeed = 0.05f;

    private string[] currentLines;
    private int currentLineIndex;
    private bool isTyping;
    private Coroutine typingCoroutine;
    private System.Action onCompleteCallback;
    private System.Action<int> onLineChangedCallback;
    private Coroutine autoHideCoroutine;

    private void Awake()
    {
        // 게임 시작 시 말풍선은 숨겨둡니다.
        if (bubbleRoot != null)
        {
            bubbleRoot.SetActive(false);
        }
    }

    /// <summary>
    /// 대화 시작을 요청받으면 호출됩니다.
    /// </summary>
    public void StartDialogue(string[] lines, System.Action onComplete, System.Action<int> onLineChanged = null, float autoHideTime = 0f)
    {
        if (lines == null || lines.Length == 0)
        {
            onComplete?.Invoke();
            return;
        }

        currentLines = lines;
        currentLineIndex = 0;
        onCompleteCallback = onComplete;
        onLineChangedCallback = onLineChanged;
        
        if (bubbleRoot != null) bubbleRoot.SetActive(true);
        ShowLine();

        if (autoHideCoroutine != null) StopCoroutine(autoHideCoroutine);
        if (autoHideTime > 0f)
        {
            autoHideCoroutine = StartCoroutine(AutoHideRoutine(autoHideTime));
        }
    }

    public void HideDialogue()
    {
        if (bubbleRoot != null) bubbleRoot.SetActive(false);
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        if (autoHideCoroutine != null) StopCoroutine(autoHideCoroutine);
    }

    private IEnumerator AutoHideRoutine(float delay)
    {
        yield return new WaitForSeconds(delay);
        HideDialogue();
    }

    /// <summary>
    /// 다음 대사로 넘어가거나, 타이핑 중이면 즉시 전체 대사를 보여줍니다.
    /// </summary>
    public void NextOrSkip()
    {
        // 1. 아직 글자가 타다닥 나오는 중이라면 스킵(전체 문장 즉시 출력)
        if (isTyping)
        {
            if (typingCoroutine != null) StopCoroutine(typingCoroutine);
            dialogueText.text = currentLines[currentLineIndex];
            isTyping = false;
        }
        // 2. 이미 타이핑이 끝난 상태라면 다음 줄로 넘어가기
        else
        {
            currentLineIndex++;
            if (currentLineIndex < currentLines.Length)
            {
                ShowLine();
            }
            else
            {
                // 모든 대사가 끝남
                if (bubbleRoot != null) bubbleRoot.SetActive(false);
                onCompleteCallback?.Invoke();
            }
        }
    }

    private void ShowLine()
    {
        onLineChangedCallback?.Invoke(currentLineIndex); // 대사가 바뀔 때마다 번호 알림
        if (typingCoroutine != null) StopCoroutine(typingCoroutine);
        typingCoroutine = StartCoroutine(TypeRoutine(currentLines[currentLineIndex]));
    }

    private IEnumerator TypeRoutine(string line)
    {
        isTyping = true;
        dialogueText.text = "";
        
        // 한 글자씩 빠르게 추가
        foreach(char c in line.ToCharArray())
        {
            dialogueText.text += c;
            yield return new WaitForSeconds(typingSpeed);
        }
        
        isTyping = false;
    }
}
