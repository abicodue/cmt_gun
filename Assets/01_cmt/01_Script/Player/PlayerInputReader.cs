using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(PlayerInput))]
public class PlayerInputReader : MonoBehaviour
{
    private PlayerInput playerInput;

    private InputAction moveAction;
    private InputAction lookAction;
    private InputAction zoomInAction;
    private InputAction zoomOutAction;
    private InputAction runAction;
    private InputAction jumpAction;
    private InputAction attackAction;
    private InputAction blockAction;
    private InputAction interactAction;
    private InputAction toggleInventoryAction;
    private InputAction hotbar1Action; // [add]
    private InputAction hotbar2Action; // [add]
    private InputAction hotbar3Action; // [add]
    private InputAction hotbar4Action; // [add]
    private InputAction hotbar5Action; // [add]
    private InputAction escapeMenuAction; // [add]
    private InputAction togglePlayerStatAction; // [add]

    // Update 처리순서에따라 입력이 씹히지 않게 getter 방식으로 변형
    // 값을 저장해 두는 방식 -> inputReader.AttackPressedThisFrame 식으로 읽는 순간 InputAction에 직접 물어보는 방식
    public Vector2 MoveVector
    {
        get
        {
            return moveAction != null
                ? moveAction.ReadValue<Vector2>()
                : Vector2.zero;
        }
    }

    public Vector2 LookVector
    {
        get
        {
            return lookAction != null
                ? lookAction.ReadValue<Vector2>()
                : Vector2.zero;
        }
    }

    public bool ZoomInPressedThisFrame
    {
        get
        {
            return IsPressedThisFrame(zoomInAction);
        }
    }

    public bool ZoomOutPressedThisFrame
    {
        get
        {
            return IsPressedThisFrame(zoomOutAction);
        }
    }

    public bool RunHeld
    {
        get
        {
            return runAction != null && runAction.IsPressed();
        }
    }

    public bool JumpPressedThisFrame
    {
        get
        {
            return IsPressedThisFrame(jumpAction);
        }
    }

    public bool AttackPressedThisFrame
    {
        get
        {
            return IsPressedThisFrame(attackAction);
        }
    }

    public bool AttackHeld
    {
        get
        {
            return attackAction != null && attackAction.IsPressed();
        }
    }

    public bool AttackReleasedThisFrame
    {
        get
        {
            return attackAction != null && attackAction.WasReleasedThisFrame();
        }
    }

    public bool BlockHeld
    {
        get
        {
            return blockAction != null && blockAction.IsPressed();
        }
    }

    public bool InteractPressedThisFrame
    {
        get
        {
            return IsPressedThisFrame(interactAction);
        }
    }

    public bool ToggleInventoryPressedThisFrame
    {
        get
        {
            return IsPressedThisFrame(toggleInventoryAction);
        }
    }

    public bool EscapeMenuPressedThisFrame // [add]
    {
        get
        {
            return IsPressedThisFrame(escapeMenuAction);
        }
    }

    public bool TogglePlayerStatPressedThisFrame // [add]
    {
        get
        {
            return IsPressedThisFrame(togglePlayerStatAction);
        }
    }

    public int PressedHotbarSlotIndexThisFrame
    {
        get
        {
            if (IsPressedThisFrame(hotbar1Action)) return 0;
            if (IsPressedThisFrame(hotbar2Action)) return 1;
            if (IsPressedThisFrame(hotbar3Action)) return 2;
            if (IsPressedThisFrame(hotbar4Action)) return 3;
            if (IsPressedThisFrame(hotbar5Action)) return 4;

            return -1;
        }
    }

    /*
    public Vector2 MoveVector { get; private set; }
    public Vector2 LookVector { get; private set; }
    public bool ZoomInPressedThisFrame { get; private set; }
    public bool ZoomOutPressedThisFrame { get; private set; }
    public bool RunHeld { get; private set; }
    public bool JumpPressedThisFrame { get; private set; }
    public bool AttackPressedThisFrame { get; private set; }
    public bool BlockHeld { get; private set; }
    public bool InteractPressedThisFrame { get; private set; }
    public bool ToggleInventoryPressedThisFrame { get; private set; }
    */

    [Header("Action Names")]
    [SerializeField]
    private string moveActionName = "Move";
    [SerializeField]
    private string lookActionName = "Look";
    [SerializeField]
    private string zoomInActionName = "ZoomIn";
    [SerializeField]
    private string zoomOutActionName = "ZoomOut";
    [SerializeField]
    private string runActionName = "Run";
    [SerializeField]
    private string jumpActionName = "Jump";
    [SerializeField]
    private string attackActionName = "Attack";
    [SerializeField]
    private string blockActionName = "Block";
    [SerializeField]
    private string interactActionName = "Interact";
    [SerializeField]
    private string toggleInventoryActionName = "ToggleInventory";
    [SerializeField]
    private string hotbar1ActionName = "Hotbar1"; // [add]
    [SerializeField]
    private string hotbar2ActionName = "Hotbar2"; // [add]
    [SerializeField]
    private string hotbar3ActionName = "Hotbar3"; // [add]
    [SerializeField]
    private string hotbar4ActionName = "Hotbar4"; // [add]
    [SerializeField]
    private string hotbar5ActionName = "Hotbar5"; // [add]
    [SerializeField]
    private string escapeMenuActionName = "EscapeMenu"; // [add]
    [SerializeField]
    private string togglePlayerStatActionName = "TogglePlayerStat"; // [add]

    public string InteractActionKey
    {
        get
        {
            return GetActionKey(interactAction, interactActionName);
        }
    }


    private void Awake()
    {
        if (playerInput == null)
        {
            playerInput = GetComponent<PlayerInput>();
        }

        ResolveActions();
        // ClearInputState();

    }

    /*
    private void OnEnable()
    {
        ClearInputState();
    }

    private void OnDisable()
    {
        ClearInputState();
    }
    */

    /*
    private void Update()
    {
        MoveVector = moveAction != null ? moveAction.ReadValue<Vector2>() : Vector2.zero;
        LookVector = lookAction != null ? lookAction.ReadValue<Vector2>() : Vector2.zero;
        ZoomInPressedThisFrame = zoomInAction != null && zoomInAction.WasPressedThisFrame();
        ZoomOutPressedThisFrame = zoomOutAction != null && zoomOutAction.WasPressedThisFrame();
        RunHeld = runAction != null && runAction.IsPressed();
        JumpPressedThisFrame = jumpAction != null && jumpAction.WasPressedThisFrame();
        AttackPressedThisFrame = attackAction != null && attackAction.WasPressedThisFrame();
        BlockHeld = blockAction != null && blockAction.IsPressed();
        InteractPressedThisFrame = interactAction != null && interactAction.WasPressedThisFrame();
        ToggleInventoryPressedThisFrame = toggleInventoryAction != null && toggleInventoryAction.WasPressedThisFrame();
    }
    */

    private void ResolveActions()
    {
        if (playerInput == null || playerInput.actions == null)
        {
            Debug.LogWarning("[PlayerInput Action Asset] 확인 필요");
            return;
        }

        moveAction = FindAction(moveActionName);
        lookAction = FindAction(lookActionName);
        zoomInAction = FindAction(zoomInActionName);
        zoomOutAction = FindAction(zoomOutActionName);
        runAction = FindAction(runActionName);
        jumpAction = FindAction(jumpActionName);
        attackAction = FindAction(attackActionName);
        blockAction = FindAction(blockActionName);
        interactAction = FindAction(interactActionName);
        toggleInventoryAction = FindAction(toggleInventoryActionName);
        hotbar1Action = FindAction(hotbar1ActionName); // [add]
        hotbar2Action = FindAction(hotbar2ActionName); // [add]
        hotbar3Action = FindAction(hotbar3ActionName); // [add]
        hotbar4Action = FindAction(hotbar4ActionName); // [add]
        hotbar5Action = FindAction(hotbar5ActionName); // [add]
        escapeMenuAction = FindAction(escapeMenuActionName); // [add]
        togglePlayerStatAction = FindAction(togglePlayerStatActionName); // [add]
    }

    private InputAction FindAction(string actionName)
    {
        if (string.IsNullOrWhiteSpace(actionName))
        {
            return null;
        }

        InputAction action = playerInput.actions.FindAction(actionName, false);

        if (action == null)
        {
            Debug.LogWarning($"[PlayerInputReader] Action not found: {actionName}");
        }

        return action;

    }

    private string GetActionKey(InputAction action, string fallbackName)
    {
        if (action == null)
        {
            return fallbackName;
        }

        string displayName = action.GetBindingDisplayString(InputBinding.DisplayStringOptions.DontIncludeInteractions);

        if (string.IsNullOrWhiteSpace(displayName))
        {
            return fallbackName;
        }

        return displayName;
    }

    /*
    private void ClearInputState()
    {
        MoveVector = Vector2.zero;
        LookVector = Vector2.zero;
        ZoomInPressedThisFrame = false;
        ZoomOutPressedThisFrame = false;
        RunHeld = false;
        JumpPressedThisFrame = false;
        AttackPressedThisFrame = false;
        BlockHeld = false;
        InteractPressedThisFrame = false;
        ToggleInventoryPressedThisFrame = false;
    }
    */

    private bool IsPressedThisFrame(InputAction action)
    {
        return action != null && action.WasPressedThisFrame();
    }

}
