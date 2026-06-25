using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class UIButtonClickSoundBinder : MonoBehaviour
{
    [SerializeField] private Transform buttonRoot;
    [SerializeField] private bool includeInactiveButtons = true;
    [SerializeField] private float volumeMultiplier = 1f;
    [SerializeField] private float minPitch = 0.95f;
    [SerializeField] private float maxPitch = 1.05f;

    private readonly List<Button> boundButtons = new List<Button>();

    private void Awake()
    {
        BindButtons();
    }

    private void OnDestroy()
    {
        UnbindButtons();
    }

    public void BindButtons()
    {
        UnbindButtons();

        Transform root = buttonRoot != null
            ? buttonRoot
            : transform;

        Button[] buttons = root.GetComponentsInChildren<Button>(
            includeInactiveButtons);

        for (int i = 0; i < buttons.Length; i++)
        {
            Button button = buttons[i];

            if (button == null)
            {
                continue;
            }

            button.onClick.AddListener(PlayClickSound);
            boundButtons.Add(button);
        }
    }

    private void UnbindButtons()
    {
        for (int i = 0; i < boundButtons.Count; i++)
        {
            Button button = boundButtons[i];

            if (button == null)
            {
                continue;
            }

            button.onClick.RemoveListener(PlayClickSound);
        }

        boundButtons.Clear();
    }

    private void PlayClickSound()
    {
        if (SoundManager.Instance == null)
        {
            return;
        }

        SoundManager.Instance.PlaySFX(
            ResourcePaths.Sounds.MouseClick,
            volumeMultiplier,
            Random.Range(minPitch, maxPitch));
    }
}
