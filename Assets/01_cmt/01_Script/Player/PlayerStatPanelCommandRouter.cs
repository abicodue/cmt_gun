using UnityEngine;

public class PlayerStatPanelCommandRouter : MonoBehaviour
{
    [SerializeField]
    private PlayerInputReader inputReader;

    [SerializeField]
    private GameObject playerStatPanel;

    [SerializeField]
    private bool startHidden = true; // [add]

    private void Awake()
    {
        if (inputReader == null)
        {
            inputReader = FindFirstObjectByType<PlayerInputReader>();
        }
    }

    private void Start()
    {
        if (startHidden)
        {
            SetPlayerStatPanelVisible(false); // [add]
        }
    }

    private void Update()
    {
        if (inputReader == null)
        {
            return;
        }

        if (EscapeMenuController.IsEscapeMenuOpen)
        {
            return;
        }

        if (inputReader.TogglePlayerStatPressedThisFrame)
        {
            TogglePlayerStatPanel(); // [add]
        }
    }

    private void TogglePlayerStatPanel() // [add]
    {
        if (playerStatPanel == null)
        {
            return;
        }

        SetPlayerStatPanelVisible(!playerStatPanel.activeSelf);
    }

    private void SetPlayerStatPanelVisible(bool visible) // [add]
    {
        if (playerStatPanel != null)
        {
            playerStatPanel.SetActive(visible);
        }
    }
}
