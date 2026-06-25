using UnityEngine;
using UnityEngine.UI;
using TMPro;
using DG.Tweening;

public class BossHpUI : MonoBehaviour
{
    public static BossHpUI Instance { get; private set; }

    [Header("UI References")]
    [Tooltip("전체 보스 체력바 캔버스 그룹 (페이드 인/아웃용)")]
    public CanvasGroup canvasGroup;
    [Tooltip("보스 체력을 표시할 이미지 (Image Type: Filled)")]
    public Image hpFillImage; // Slider에서 Image로 변경
    [Tooltip("보스 이름을 표시할 텍스트")]
    public TextMeshProUGUI bossNameText;

    [Header("Animation Settings")]
    public float fadeInDuration = 1.0f;
    public float fadeOutDuration = 2.0f;
    public float hpDecreaseDuration = 0.3f; // 피격 시 체력바가 줄어드는 시간

    private float currentMaxHp;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            // 씬 전환 시 파괴되지 않게 하려면 DontDestroyOnLoad(transform.root.gameObject);
        }
        else
        {
            Destroy(gameObject);
        }

        // 시작할 때는 투명하게 숨겨둠
        if (canvasGroup != null)
        {
            canvasGroup.alpha = 0f;
            canvasGroup.gameObject.SetActive(false);
        }
    }

    /// <summary>
    /// 보스와 조우했을 때 호출하여 체력바를 화면에 띄웁니다.
    /// </summary>
    public void ShowBoss(string bossName, float maxHp)
    {
        currentMaxHp = maxHp;
        
        if (bossNameText != null)
            bossNameText.text = bossName;

        if (hpFillImage != null)
        {
            // 체력을 100% (1.0)으로 꽉 채움
            hpFillImage.fillAmount = 1f;
        }

        if (canvasGroup != null)
        {
            canvasGroup.gameObject.SetActive(true);
            canvasGroup.DOFade(1f, fadeInDuration).SetEase(Ease.OutQuad);
        }
    }

    /// <summary>
    /// 보스가 데미지를 입었을 때 호출합니다. (DOTween으로 부드럽게 깎임)
    /// </summary>
    public void UpdateHp(float currentHp)
    {
        if (hpFillImage != null)
        {
            // 목표 퍼센티지 계산 (0.0 ~ 1.0)
            float targetFill = Mathf.Clamp01(currentHp / currentMaxHp);
            
            // 목표 퍼센트까지 부드럽게 애니메이션
            hpFillImage.DOFillAmount(targetFill, hpDecreaseDuration).SetEase(Ease.OutCubic);
        }
    }

    /// <summary>
    /// 보스를 처치했거나 전투 반경에서 벗어났을 때 체력바를 숨깁니다.
    /// </summary>
    public void HideBoss()
    {
        if (canvasGroup != null)
        {
            canvasGroup.DOFade(0f, fadeOutDuration).SetEase(Ease.InQuad).OnComplete(() =>
            {
                canvasGroup.gameObject.SetActive(false);
            });
        }
    }
}
