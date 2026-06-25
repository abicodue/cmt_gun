using UnityEngine;

public class SavePoint : MonoBehaviour, IInteractable
{
    [Header("Save")]
    [SerializeField] private string interactPrompt = "저장하기";

    [Header("Feedback")]
    [SerializeField] private SaveFeedbackUI feedbackUI;
    [SerializeField] private string saveSuccessMessage = "저장되었습니다.";
    [SerializeField] private string saveFailMessage = "저장할 수 없습니다.";

    private void Awake()
    {
        if (feedbackUI == null)
        {
            feedbackUI = FindFirstObjectByType<SaveFeedbackUI>();
        }
    }

    public bool CanInteract(GameObject actor)
    {
        return actor != null;
    }

    public void Interact(GameObject actor)
    {
        GameSaveManager saveManager = GetSaveManager();

        bool saved = saveManager != null && saveManager.SaveCurrentGame();

        ShowFeedback(saved ? saveSuccessMessage : saveFailMessage);
    }

    public string GetInteractPrompt()
    {
        return interactPrompt;
    }

    private static GameSaveManager GetSaveManager()
    {
        if (GameSaveManager.Instance != null)
        {
            return GameSaveManager.Instance;
        }

        GameSaveManager saveManager = FindFirstObjectByType<GameSaveManager>();

        if (saveManager != null)
        {
            return saveManager;
        }

        return GameSaveManager.GetOrCreateInstance();
    }

    private void ShowFeedback(string message)
    {
        if (feedbackUI == null)
        {
            feedbackUI = FindFirstObjectByType<SaveFeedbackUI>();
        }

        if (feedbackUI != null)
        {
            feedbackUI.Show(message);
            return;
        }

        Debug.Log(message);
    }
}
