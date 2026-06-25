using UnityEngine;
using UnityEngine.Serialization;
#if UNITY_EDITOR
using UnityEditor;
#endif

public class PlayerController3D : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private PlayerInputReader inputReader;
    [SerializeField] private Rigidbody rb;
    [SerializeField] private Transform cameraPivot;
    [SerializeField] private Transform aimPivot;
    [SerializeField] private Transform mainCamera;
    [SerializeField] private Animator animator;
    [SerializeField] private Transform visualTransform;
    [SerializeField] private PlayerStatus playerStatus;
    [SerializeField] private MeleeSweepAttack meleeSweepAttack;
    [SerializeField] private UnarmedComboAttack unarmedComboAttack; // [add]
    [SerializeField] private BowAttack bowAttack;
    [SerializeField] private PlayerWeaponController playerWeaponController; // [add]
    [SerializeField] private CapsuleCollider bodyCollider;

    private Vector2 lookInput;
    private Vector2 moveInput;
    private bool runInput;
    private bool jumpInput;
    private bool zoomInInput;
    private bool zoomOutInput;

    /*
    [Header("InputAction")]
    // Camera Input
    [SerializeField]
    private InputAction lookInputAction;
    private Vector2 lookInput;
    
    [SerializeField]
    private InputAction zoomInInputAction;
    private bool zoomInInput;

    [SerializeField]
    private InputAction zoomOutInputAction;

    // Jump Input
    [SerializeField]
    private InputAction jumpInputAction;
    private bool jumpInput;

    // Run Input
    [SerializeField]
    private InputAction runInputAction;
    private bool runInput;

    // Move Input
    [SerializeField]
    private InputAction moveInputAction;
    private Vector2 moveInput;   
    */

    [Header("Ground Check")]
    //[SerializeField] private Transform groundCheckPoint;
    [SerializeField] private float castRadiusRatio = 0.7f;
    [SerializeField] private float point2Ratio = 0.2f;
    [SerializeField] private float groundCastSkin = 0.2f;
    [SerializeField] private float maxGroundAngle = 60f;
    [SerializeField] private float minSteepSurfaceAngle = 60f;
    [SerializeField] private float maxSteepSurfaceAngle = 80f;
    [SerializeField] private int terrainGrassDetailSampleRadius = 0; // [add]
    [SerializeField] private int terrainGrassDetailMinCount = 1; // [add]

    [Header("Jump")]
    // [SerializeField] private float groundCheckRadius = 0.25f;
    // [SerializeField] private float groundCheckDistance = 0.25f;
    [SerializeField] private float jumpForce = 350f;
    [SerializeField] private float jumpStaminaDrain = 2f;
    [SerializeField] private LayerMask groundedMask;
    [SerializeField] private string jumpTriggerName = "Jump";
    [SerializeField] private float jumpLockMinTime = 0.2f;
    [SerializeField] private float jumpGroundIgnoreTime = 0.1f;
    [SerializeField] private float maxAirHorizontalSpeed = 8f;
    [SerializeField] private float maxAirVerticalSpeed = 7f;
    private int jumpTriggerHash;
    private bool jumpLocked;
    private float jumpLockTimer;
    private float jumpGroundIgnoreTimer;

    private bool isTouchingSteepSurface;
    private Vector3 steepSurfaceNormal;
    private FootstepSurfaceType currentFootstepSurfaceType = FootstepSurfaceType.Grass; // [add]

    [Header("Camera")]
    [SerializeField] private float mouseSensitivity = 0.35f;
    //[SerializeField] private float playerRotationSpeed = 500f;
    [SerializeField] private float visualRotationSpeedFromIdle = 250f;
    [SerializeField] private float visualRotationSpeedWhileMoving = 500f;
    [SerializeField] private float visualRotationSpeedWhileBlocking = 500f;

    [SerializeField]
    [FormerlySerializedAs("zoomInAimPivotLocalPosition")] // [추가]
    private Vector3 fixedAimPivotLocalPosition = // [변경]
    new Vector3(0.25f, 0f, 0f); // [추가]
    [SerializeField] private float cameraAimMinDistance = 0.1f; // [추가]

    private bool wasMoving;
    private float pitch = 0f;
    private float cameraPivotYaw = 0f;
    // private bool zoomOutInput;
    private float zoomStep = 2f;
    private float minZoomDistance = 0f;
    private float maxZoomDistance = 8f;
    private float currentZoomDistance = 4f;
    private bool isCameraRotationLocked = false;

    [Header("Camera Collision")]
    [SerializeField] private LayerMask cameraCollisionMask = ~0;
    [SerializeField] private float cameraCollisionRadius = 0.25f;
    [SerializeField] private float cameraCollisionBuffer = 0.1f;    

    [Header("Run")]
    [SerializeField] private float runStaminaDrain = 5f;
    [SerializeField] private float staminaRecoveryDelay = 0.3f;
    private bool runBlocked;
    private float staminaRecoveryTimer;

    [Header("Movement")]
    [SerializeField] private float walkSpeed = 4f;
    [SerializeField] private float runSpeed = 8f;
    [SerializeField] private float blockMoveSpeed = 2f;
    [SerializeField] private float footstepMoveThreshold = 0.1f; // [add]
    [SerializeField] private Vector3 moveDirection;
    private Vector3 airMoveDirection;
    private float airMoveSpeed;
    private bool airMoveInputReleased;

    [Header("Roll")]
    [SerializeField] private float rollDistance = 4f;
    [SerializeField] private float rollDuration = 1.533f / 1.5f;
    [SerializeField] private float rollStaminaDrain = 10f;
    [SerializeField] private LayerMask rollCollisionMask;
    [SerializeField] private float rollCastSkin = 0.05f;

    [Header("Block")] // [add]
    [SerializeField] private string blockStyleParameterName = "BlockStyle"; // [add]

    [Header("Hit React")] // [add]
    [SerializeField] private string hitReactTriggerName = "HitReact"; // [add]
    [FormerlySerializedAs("hitReactDuration")] // [change]
    [SerializeField] private float hitReactFailSafeDuration = 0.4f; // [change]

    private bool blockInput;
    private bool isBlocking;
    private bool isRolling;
    private bool wasBlockHeldLastFrame;
    private int blockInputSuppressFrameCount; // [add]
    private int blockStyleHash; // [add]
    private int hitReactTriggerHash; // [add]

    private bool isGrounded;
    private bool isRunning;
    private bool isVisualRotationLocked;
    private Vector3 visualFacingDirection;
    private bool isAttacking;
    private bool isHitReacting; // [add]
    private float hitReactTimer; // [add]

    private Vector3 rollDirection;
    private float rollTimer;
    private float rollSpeed;

    public const string MouseSensitivityPrefsKey = "cmt_mouse_sensitivity"; // [add]
    public const float DefaultMouseSensitivity = 0.35f; // [add]
    public const float MinMouseSensitivity = 0.1f; // [add]
    public const float MaxMouseSensitivity = 0.7f; // [add]
    public const float MouseSensitivityStep = 0.05f; // [add]

    public bool IsRolling => isRolling;
    public bool IsHitReacting => isHitReacting; // [add]
    public float MouseSensitivity => mouseSensitivity; // [add]
    public FootstepSurfaceType CurrentFootstepSurfaceType =>
        currentFootstepSurfaceType; // [add]
    public bool CanPlayFootstepSound // [add]
    {
        get
        {
            if (!isGrounded ||
                isRolling ||
                isAttacking ||
                isHitReacting ||
                rb == null)
            {
                return false;
            }

            float threshold =
                Mathf.Max(0f, footstepMoveThreshold);

            if (moveInput.sqrMagnitude < threshold * threshold)
            {
                return false;
            }

            Vector3 velocity = rb.linearVelocity;
            velocity.y = 0f;

            return velocity.sqrMagnitude >= threshold * threshold;
        }
    }

    public void SetMouseSensitivity(float value) // [add]
    {
        mouseSensitivity = ClampMouseSensitivity(value);
    }

    public void SuppressBlockInputForOneFrame() // [add]
    {
        blockInputSuppressFrameCount =
            Mathf.Max(blockInputSuppressFrameCount, 1); // [add]
        blockInput = false; // [add]
        isBlocking = false; // [add]
        wasBlockHeldLastFrame = false; // [add]

        if (animator != null) // [add]
        {
            animator.SetBool("IsBlocking", false); // [add]
        }
    }

    public static float ClampMouseSensitivity(float value) // [add]
    {
        float steppedValue =
            Mathf.Round(value / MouseSensitivityStep) * MouseSensitivityStep;

        return Mathf.Clamp(
            steppedValue,
            MinMouseSensitivity,
            MaxMouseSensitivity);
    }

    public Vector3 GetBlockDefenseForward() // [add]
    {
        Vector3 forward = visualTransform != null
            ? visualTransform.forward
            : transform.forward;

        forward.y = 0f;

        if (forward.sqrMagnitude < 0.0001f)
        {
            forward = transform.forward; // [change]
            forward.y = 0f; // [add]
        }

        return forward.sqrMagnitude > 0.0001f
            ? forward.normalized
            : Vector3.forward; // [change]
    }

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        animator = GetComponentInChildren<Animator>();
        LoadMouseSensitivitySetting(); // [add]

        if (cameraPivot == null) Debug.LogWarning("cameraPivot is missing");
        if (aimPivot == null) Debug.LogWarning("aimPivot is missing");
        if (mainCamera == null) Debug.LogWarning("mainCamera is missing");
        //if (groundCheckPoint == null) Debug.LogWarning("groundCheckPoint is missing");
        if (visualTransform == null) Debug.LogWarning("visualTransform is missing");

        if (bodyCollider == null)
        {
            bodyCollider = GetComponent<CapsuleCollider>();
        }

        if (bodyCollider == null) Debug.LogWarning("bodyCollider is missing");

        if (playerStatus == null)
        {
            playerStatus = GetComponent<PlayerStatus>();
        }

        if (playerStatus == null)
        {
            playerStatus = gameObject.AddComponent<PlayerStatus>();
        }

        if (meleeSweepAttack == null)
        {
            meleeSweepAttack = GetComponent<MeleeSweepAttack>();
        }

        if (bowAttack == null)
        {
            bowAttack = GetComponent<BowAttack>();
        }

        if (unarmedComboAttack == null) // [add]
        {
            unarmedComboAttack = GetComponent<UnarmedComboAttack>(); // [add]
        }

        if (playerWeaponController == null) // [add]
        {
            playerWeaponController = GetComponent<PlayerWeaponController>(); // [add]
        }

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;        

        if (mainCamera != null)
        {
            currentZoomDistance = -mainCamera.localPosition.z;
        }

        if (inputReader == null)
        {
            inputReader = GetComponent<PlayerInputReader>();
        }

        jumpTriggerHash = Animator.StringToHash(jumpTriggerName);
        blockStyleHash = Animator.StringToHash(blockStyleParameterName); // [add]
        hitReactTriggerHash = Animator.StringToHash(hitReactTriggerName); // [add]

    }

    private void LoadMouseSensitivitySetting() // [add]
    {
        float savedSensitivity = PlayerPrefs.GetFloat(
            MouseSensitivityPrefsKey,
            mouseSensitivity);

        SetMouseSensitivity(savedSensitivity);
    }

    private void OnEnable()
    {
        /*
        lookInputAction.Enable();
        zoomInInputAction.Enable();
        zoomOutInputAction.Enable();
        moveInputAction.Enable();
        runInputAction.Enable();
        jumpInputAction.Enable();
        */

        if (meleeSweepAttack != null)
        {
            meleeSweepAttack.OnAttackStarted += HandleAttackStarted;
            meleeSweepAttack.OnAttackEnded += HandleAttackEnded;
        }

        if (bowAttack != null)
        {
            bowAttack.OnAttackStarted += HandleAttackStarted;
            bowAttack.OnAttackEnded += HandleAttackEnded;
        }

        if (unarmedComboAttack != null) // [add]
        {
            unarmedComboAttack.OnAttackStarted += HandleAttackStarted; // [add]
            unarmedComboAttack.OnAttackEnded += HandleAttackEnded; // [add]
        }
    }

    private void OnDisable()
    {
        /*
        lookInputAction.Disable();
        zoomInInputAction.Disable();
        zoomOutInputAction.Disable();
        moveInputAction.Disable();
        runInputAction.Disable();
        jumpInputAction.Disable();
        */

        if (meleeSweepAttack != null)
        {
            meleeSweepAttack.OnAttackStarted -= HandleAttackStarted;
            meleeSweepAttack.OnAttackEnded -= HandleAttackEnded;
        }

        if (bowAttack != null)
        {
            bowAttack.OnAttackStarted -= HandleAttackStarted;
            bowAttack.OnAttackEnded -= HandleAttackEnded;
        }

        if (unarmedComboAttack != null) // [add]
        {
            unarmedComboAttack.OnAttackStarted -= HandleAttackStarted; // [add]
            unarmedComboAttack.OnAttackEnded -= HandleAttackEnded; // [add]
        }

    }

    private void Update()
    {
        HandleInput();

        if (jumpLockTimer > 0f)
        {
            jumpLockTimer -= Time.deltaTime;
        }

        UpdateHitReact(); // [add]

        HandleRotation();
        HandleZoom();
        HandleMoveDirection();
        HandleVisualRotation();
        CheckGround();
        UpdateStaminaRecoveryTimer();

        HandleRoll();
        HandleJump();
        HandleRun();
        UpdateAnimator();

        wasBlockHeldLastFrame = blockInput;
    }

    private void FixedUpdate()
    {        
        HandleMovement();
    }

    private void HandleInput()
    {
        if (inputReader == null)
        {
            lookInput = Vector2.zero;
            zoomInInput = false;
            zoomOutInput = false;
            moveInput = Vector2.zero;
            runInput = false;
            jumpInput = false;
            blockInput = false;
            return;
        }

        if (EscapeMenuController.IsEscapeMenuOpen)
        {
            lookInput = Vector2.zero; // [add]
            zoomInInput = false; // [add]
            zoomOutInput = false; // [add]
            moveInput = Vector2.zero; // [add]
            runInput = false; // [add]
            jumpInput = false; // [add]
            blockInput = false; // [add]
            return;
        }

        bool mouseActionBlocked = IsMouseActionBlocked(); // [add]

        if (mouseActionBlocked) // [add]
        {
            lookInput = Vector2.zero; // [add]
            zoomInInput = false; // [add]
            zoomOutInput = false; // [add]
        }
        else
        {
            lookInput = inputReader.LookVector;
            zoomInInput = inputReader.ZoomInPressedThisFrame;
            zoomOutInput = inputReader.ZoomOutPressedThisFrame;
        }

        if (isAttacking || isHitReacting) // [change]
        {
            moveInput = Vector2.zero;
            runInput = false;
            jumpInput = false;
            blockInput = false; // 필수는 아니지만 그냥 넣어둠
            return;
        }
        moveInput = inputReader.MoveVector;
        runInput = inputReader.RunHeld;
        jumpInput = inputReader.JumpPressedThisFrame;

        if (blockInputSuppressFrameCount > 0) // [add]
        {
            blockInputSuppressFrameCount--; // [add]
            blockInput = false; // [add]
        }
        else
        {
            blockInput = !mouseActionBlocked && inputReader.BlockHeld; // [change]
        }

        /*
        runInput = runInputAction.ReadValue<float>() > 0f;
        jumpInput = jumpInputAction.triggered;
        */
    }

    private void HandleRotation()
    {
        if (cameraPivot == null)
        {
            return;
        }

        if (isCameraRotationLocked)
        {
            return;
        }

        // Pitch
        pitch -= lookInput.y * mouseSensitivity;
        pitch = Mathf.Clamp(pitch, -89f, 89f);

        // Yaw
        float deltaYaw = lookInput.x * mouseSensitivity;
        cameraPivotYaw += deltaYaw;

        /*
        if (moveInput.sqrMagnitude >= 0.0001f)
        {
            Vector3 playerForward = transform.forward;
            playerForward.y = 0f;
            playerForward.Normalize();

            Vector3 cameraForward = cameraPivot.forward;
            cameraForward.y = 0f;
            cameraForward.Normalize();

            float angleDiff = Vector3.SignedAngle(playerForward, cameraForward, Vector3.up);
            float maxTurn = playerRotationSpeed * Time.deltaTime;
            float turnAmount = Mathf.Clamp(angleDiff, -maxTurn, maxTurn);

            transform.Rotate(0f, turnAmount, 0f);

            cameraPivotYaw -= turnAmount;
            while (cameraPivotYaw > 180f) cameraPivotYaw -= 360f;
            while (cameraPivotYaw < -180f) cameraPivotYaw += 360f;
        }
        */
               
        cameraPivot.localRotation = Quaternion.Euler(pitch, cameraPivotYaw, 0f);
              
    }

    private void HandleZoom()
    {
        if (mainCamera == null || cameraPivot == null)
        {
            return;
        }

        if (zoomInInput)
        {
            currentZoomDistance -= zoomStep;
        }

        if (zoomOutInput)
        {
            currentZoomDistance += zoomStep;
        }

        currentZoomDistance = Mathf.Clamp(
            currentZoomDistance,
            minZoomDistance,
            maxZoomDistance);

        // 벽에 막혔을때 로직

        Transform aimTransform = aimPivot != null ? aimPivot : cameraPivot; // [추가]

        if (aimPivot != null)
        {
            aimPivot.localPosition = fixedAimPivotLocalPosition; // [변경] 줌해도 조준점은 고정
        }

        Vector3 aimPosition = aimTransform.position; // [추가]
        Vector3 aimForward = cameraPivot != null
            ? cameraPivot.forward
            : mainCamera.forward; // [추가]

        if (aimForward.sqrMagnitude < 0.0001f)
        {
            return;
        }

        aimForward.Normalize();

        float desiredDistance = Mathf.Max(
            currentZoomDistance,
            cameraAimMinDistance); // [변경]

        Vector3 direction = -aimForward; // [변경] AimPivot과 고정 끝점을 잇는 직선 위에서 카메라 이동
        float finalDistance = desiredDistance;

        if (Physics.SphereCast(
            aimPosition,
            cameraCollisionRadius,
            direction,
            out RaycastHit hit,
            desiredDistance,
            cameraCollisionMask,
            QueryTriggerInteraction.Ignore))
        {
            finalDistance = Mathf.Max(
                cameraAimMinDistance,
                hit.distance - cameraCollisionBuffer); // [변경]
        }

        Vector3 finalWorldPosition = aimPosition + direction * finalDistance;
        mainCamera.position = finalWorldPosition; // [변경]

        mainCamera.rotation = Quaternion.LookRotation(
            aimForward,
            cameraPivot != null ? cameraPivot.up : Vector3.up); // [변경]
    }

    private void AimMainCameraAt(Vector3 targetPosition) // [추가]
    {
        if (mainCamera == null)
        {
            return;
        }

        Vector3 direction = targetPosition - mainCamera.position;

        if (direction.sqrMagnitude < 0.0001f)
        {
            return;
        }

        mainCamera.rotation = Quaternion.LookRotation(
            direction.normalized,
            cameraPivot != null ? cameraPivot.up : Vector3.up);
    }

    private void HandleMoveDirection()
    {
        // CameraPivot 기준 forward 방향 벡터 이용
        Vector3 cameraPivotForward = cameraPivot.forward;
        cameraPivotForward.y = 0f;
        cameraPivotForward.Normalize();

        // CameraPivot 기준 right 벡터 이용
        Vector3 cameraPivotRight = cameraPivot.right;
        cameraPivotRight.y = 0f;
        cameraPivotRight.Normalize();

        // 입력값(moveInput) 같이 이용하여, 움직이는 direction 구하기
        moveDirection = cameraPivotForward * moveInput.y + cameraPivotRight * moveInput.x;

        bool hasMoveInput = moveDirection.sqrMagnitude > 0.0001f;

        //지상
        if (hasMoveInput)
        {
            moveDirection.Normalize();
        }

        if (isGrounded)
        {
            if (hasMoveInput)
            {
                airMoveDirection = moveDirection;
                airMoveSpeed = runInput ? runSpeed : walkSpeed;
                airMoveInputReleased = false;
            }
            else
            {
                airMoveDirection = Vector3.zero;
                airMoveSpeed = 0f;
                airMoveInputReleased = false;
            }

            return;
        }

        //공중
        if (hasMoveInput)
        {
            bool wasAirMoveInputReleased = airMoveInputReleased; // [add]
            
            airMoveDirection = moveDirection;
            
            if (wasAirMoveInputReleased || airMoveSpeed <= 0f) // [change]
            {
                airMoveSpeed = walkSpeed; // [change] 공중에서 입력을 뗀 뒤 새 입력은 Shift와 상관없이 걷기 속도
            }

            airMoveInputReleased = false;
        }
        else
        {
            airMoveInputReleased = true;
            // [change] 공중에서는 입력을 떼도 마지막 방향과 속도를 유지한다.
            // [change] X/Z 이동만 유지하고 Y축은 Rigidbody와 중력에 맡긴다.
        }
    }

    private void HandleVisualRotation()
    {
        // 1순위: 공격 중
        // 2순위: 막기 중
        // 3순위: 일반이동 중
        
        if (visualTransform == null)
        {
            return;
        }

        if (isVisualRotationLocked)
        {
            if (bowAttack != null && bowAttack.IsCharging)
            {
                UpdateVisualFacingDirectionFromCamera();
            }

            if (visualFacingDirection.sqrMagnitude < 0.0001f)
            {
                return;
            }

            Quaternion attackRotation = Quaternion.LookRotation(visualFacingDirection, Vector3.up);
            visualTransform.rotation = attackRotation;
            return;
        }

        if (isRolling)
        {
            return;
        }

        isBlocking = blockInput;

        if (isBlocking && cameraPivot != null)
        {
            Vector3 blockForward = cameraPivot.forward;
            blockForward.y = 0f;

            if (blockForward.sqrMagnitude < 0.0001f)
            {
                return;
            }

            blockForward.Normalize();

            Quaternion blockRotation = Quaternion.LookRotation(blockForward, Vector3.up);
            visualTransform.rotation = Quaternion.RotateTowards(
                visualTransform.rotation,
                blockRotation,
                visualRotationSpeedWhileBlocking * Time.deltaTime);

            wasMoving = false;
            return;
        }

        if (moveDirection.sqrMagnitude < 0.0001f)
        {
            wasMoving = false;
            return;
        }

        Quaternion targetRotation = Quaternion.LookRotation(moveDirection, Vector3.up);

        float visualRotationSpeed = wasMoving ? visualRotationSpeedWhileMoving : visualRotationSpeedFromIdle;

        visualTransform.rotation = Quaternion.RotateTowards(visualTransform.rotation, targetRotation, visualRotationSpeed * Time.deltaTime);

        wasMoving = true;
    }

    private void UpdateVisualFacingDirectionFromCamera()
    {
        if (cameraPivot == null)
        {
            return;
        }

        Vector3 forward = cameraPivot.forward;
        forward.y = 0f;

        if (forward.sqrMagnitude < 0.0001f)
        {
            return;
        }

        visualFacingDirection = forward.normalized;
    }

    private void CheckGround()
    {
        isTouchingSteepSurface = false;
        steepSurfaceNormal = Vector3.up;
        
        if (jumpGroundIgnoreTimer > 0f)
        {
            jumpGroundIgnoreTimer -= Time.deltaTime;
            isGrounded = false;
            currentFootstepSurfaceType = FootstepSurfaceType.Grass; // [add]
            return;
        }

        /*
        if (groundCheckPoint == null)
        {
            isGrounded = false;
            return;
        }
        */

        if (bodyCollider == null)
        {
            isGrounded = false;
            currentFootstepSurfaceType = FootstepSurfaceType.Grass; // [add]
            return;
        }

        /*
        // 1. CheckSphere 방식
        isGrounded = Physics.CheckSphere(groundCheckPoint.position, groundCheckRadius, groundedMask);
        // Debug.Log($"grounded:{isGrounded}, point:{groundCheckPoint.position}, radius:{groundCheckRadius}, mask:{groundedMask.value}");
        */

        /*
        // 2. Raycast 방식
        Ray ray = new Ray(groundCheckPoint.position, Vector3.down);

        if (Physics.Raycast(
            ray,
            out RaycastHit hit,
            groundCheckDistance,
            groundedMask,
            QueryTriggerInteraction.Ignore))
        {
            Debug.DrawRay(ray.origin, ray.direction * hit.distance, Color.green);

            isGrounded = true;

            return;
        }

        Debug.DrawRay(ray.origin, ray.direction * groundCheckDistance, Color.red);

        isGrounded = false;
        */

        // 3. CapsuleCast 방식
        Vector3 scale = transform.lossyScale;

        float heightScale = Mathf.Abs(scale.y);
        float radiusScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));

        float height = bodyCollider.height * heightScale;
        float bodyRadius = bodyCollider.radius * radiusScale;

        float castRadius = bodyRadius * castRadiusRatio;

        Vector3 center = transform.TransformPoint(bodyCollider.center);

        float lowerHemisphereCenterOffset = Mathf.Max(height * 0.5f - bodyRadius, 0f);

        Vector3 point1 = center - transform.up * lowerHemisphereCenterOffset;
        Vector3 point2 = point1 - transform.up * (bodyRadius * point2Ratio);

        float distanceToColliderBottom = Mathf.Max(bodyRadius - ((bodyRadius * point2Ratio) + castRadius), 0f);
        float castDistance = distanceToColliderBottom + groundCastSkin;

        if (Physics.CapsuleCast(
            point1,
            point2,
            castRadius,
            Vector3.down,
            out RaycastHit hit,
            castDistance,
            groundedMask,
            QueryTriggerInteraction.Ignore))
        {
            float groundAngle = Vector3.Angle(hit.normal, Vector3.up);

            isGrounded = groundAngle <= maxGroundAngle;

            if (isGrounded) // [add]
            {
                SetCurrentFootstepSurface(hit.collider, hit.point); // [add]
            }
            else // [add]
            {
                currentFootstepSurfaceType = FootstepSurfaceType.Grass; // [add]
            }

            bool isSteepSurface =
                groundAngle > maxGroundAngle &&
                groundAngle >= minSteepSurfaceAngle &&
                groundAngle <= maxSteepSurfaceAngle;

            if (isSteepSurface)
            {
                isTouchingSteepSurface = true;
                steepSurfaceNormal = hit.normal;
            }

            // rb.linearVelocity.y <= jumpLockVelocity 조건 제거
            if (isGrounded && jumpLocked && jumpLockTimer <= 0f)
            {
                jumpLocked = false;
            }

            Debug.DrawRay(
                hit.point,
                hit.normal * 0.5f,
                isGrounded ? Color.green : Color.red);

            return;
        }

        Debug.DrawRay(point1, Vector3.down * castDistance, Color.magenta);
        Debug.DrawRay(point2, Vector3.down * castDistance, Color.magenta);

        isGrounded = false;
        currentFootstepSurfaceType = FootstepSurfaceType.Grass; // [add]
    }

    private void SetCurrentFootstepSurface(
        Collider groundCollider,
        Vector3 groundPoint) // [add]
    {
        if (groundCollider == null)
        {
            currentFootstepSurfaceType = FootstepSurfaceType.Grass;
            return;
        }

        if (TrySetTerrainDetailFootstepSurface(
            groundCollider,
            groundPoint)) // [add]
        {
            return; // [add]
        }

        FootstepSurface surface =
            groundCollider.GetComponentInParent<FootstepSurface>();

        currentFootstepSurfaceType = surface != null
            ? surface.SurfaceType
            : FootstepSurfaceType.Earth; // [change]
    }

    private bool TrySetTerrainDetailFootstepSurface(
        Collider groundCollider,
        Vector3 groundPoint) // [add]
    {
        TerrainCollider terrainCollider =
            groundCollider as TerrainCollider;

        if (terrainCollider == null)
        {
            terrainCollider =
                groundCollider.GetComponent<TerrainCollider>();
        }

        if (terrainCollider == null)
        {
            return false;
        }

        TerrainData terrainData = terrainCollider.terrainData;

        if (terrainData == null ||
            terrainData.detailPrototypes == null ||
            terrainData.detailPrototypes.Length == 0 ||
            terrainData.detailWidth <= 0 ||
            terrainData.detailHeight <= 0)
        {
            currentFootstepSurfaceType = FootstepSurfaceType.Earth;
            return true;
        }

        Vector3 localPoint =
            terrainCollider.transform.InverseTransformPoint(groundPoint);

        Vector3 terrainSize = terrainData.size;

        if (terrainSize.x <= 0f || terrainSize.z <= 0f)
        {
            currentFootstepSurfaceType = FootstepSurfaceType.Earth;
            return true;
        }

        float normalizedX = Mathf.Clamp01(localPoint.x / terrainSize.x);
        float normalizedZ = Mathf.Clamp01(localPoint.z / terrainSize.z);

        int detailX = Mathf.Clamp(
            Mathf.RoundToInt(normalizedX * (terrainData.detailWidth - 1)),
            0,
            terrainData.detailWidth - 1);

        int detailZ = Mathf.Clamp(
            Mathf.RoundToInt(normalizedZ * (terrainData.detailHeight - 1)),
            0,
            terrainData.detailHeight - 1);

        int sampleRadius =
            Mathf.Max(0, terrainGrassDetailSampleRadius); // [change]

        int startX = Mathf.Max(0, detailX - sampleRadius);
        int startZ = Mathf.Max(0, detailZ - sampleRadius);
        int endX = Mathf.Min(
            terrainData.detailWidth - 1,
            detailX + sampleRadius);
        int endZ = Mathf.Min(
            terrainData.detailHeight - 1,
            detailZ + sampleRadius);

        int sampleWidth = endX - startX + 1;
        int sampleHeight = endZ - startZ + 1;
        int minDetailCount =
            Mathf.Max(1, terrainGrassDetailMinCount);
        int totalDetailCount = 0;

        for (int layer = 0;
            layer < terrainData.detailPrototypes.Length;
            layer++)
        {
            int[,] detailLayer = terrainData.GetDetailLayer(
                startX,
                startZ,
                sampleWidth,
                sampleHeight,
                layer);

            for (int y = 0; y < sampleHeight; y++)
            {
                for (int x = 0; x < sampleWidth; x++)
                {
                    totalDetailCount += detailLayer[y, x];

                    if (totalDetailCount >= minDetailCount)
                    {
                        currentFootstepSurfaceType =
                            FootstepSurfaceType.Grass;
                        return true;
                    }
                }
            }
        }

        currentFootstepSurfaceType = FootstepSurfaceType.Earth;
        return true;
    }

    private void UpdateStaminaRecoveryTimer()
    {
        if (jumpLocked)
        {
            BlockStaminaRecovery();
            return;
        }

        if (bowAttack != null && bowAttack.IsBusy) // [change]
        {
            BlockStaminaRecovery(); // [add]
            return; // [add]
        }

        if (staminaRecoveryTimer > 0f)
        {
            staminaRecoveryTimer -= Time.deltaTime;
        }

    }

    private void HandleJump()
    {
        if (!jumpInput)
        {
            return;
        }

        if (isAttacking || isRolling || isHitReacting) // [change]
        {
            return;
        }

        bool canSteepJump = isTouchingSteepSurface;

        bool canJump = isGrounded || canSteepJump;

        if (!canJump)
        {
            return;
        }

        if (jumpLocked)
        {
            return;
        }

        if (playerStatus == null || !playerStatus.UseStamina(jumpStaminaDrain))
        {
            return;
        }

        isGrounded = false;
        jumpLocked = true;
        jumpLockTimer = jumpLockMinTime;
        jumpGroundIgnoreTimer = jumpGroundIgnoreTime;
        BlockStaminaRecovery();

        animator.SetBool("IsGrounded", false);
        animator.SetFloat("VerticalVelocity", jumpForce);

        animator.SetTrigger(jumpTriggerHash);
        // animator.Play("Jump", 0, 0f);
        PlayJumpSound();

        Vector3 currentVelocity = rb.linearVelocity;
        
        currentVelocity.y = 0f;
        rb.linearVelocity = currentVelocity;

        rb.AddForce(Vector3.up * jumpForce, ForceMode.Impulse);
        
        /*
        currentVelocity.y = jumpForce;
        rb.linearVelocity = currentVelocity;
        */
        
    }

    private void PlayJumpSound()
    {
        if (SoundManager.Instance == null)
        {
            return;
        }

        SoundManager.Instance.PlaySFXAtPoint(
            ResourcePaths.Sounds.Jump,
            transform.position,
            1f,
            Random.Range(0.95f, 1.05f));
    }

    private void PlayRollSound()
    {
        if (SoundManager.Instance == null)
        {
            return;
        }

        SoundManager.Instance.PlaySFXAtPoint(
            ResourcePaths.Sounds.Roll,
            transform.position,
            1f,
            Random.Range(0.95f, 1.05f));
    }

    private void HandleRun()
    {
        if (isAttacking || isRolling || isHitReacting) // [change]
        {
            isRunning = false;
            return;
        }

        if (!runInput)
        {
            runBlocked = false;
        }
        
        if (runInput && !runBlocked && moveInput.sqrMagnitude > 0f)
        {
            if (playerStatus != null &&
                playerStatus.UseStamina(runStaminaDrain * Time.deltaTime))
            {
                isRunning = true;
                BlockStaminaRecovery();
            }
            else
            {
                isRunning = false;
                runBlocked = true;
            }           
        }
        else
        {
            isRunning = false;
        }
    }

    private void HandleRoll()
    {
        if (isRolling)
        {
            rollTimer += Time.deltaTime;

            if (rollTimer >= rollDuration)
            {
                EndRoll();
            }

            return;
        }

        bool canStartRollInput = wasBlockHeldLastFrame && blockInput && jumpInput;

        if (!canStartRollInput)
        {
            return;
        }

        if (isAttacking || isHitReacting || !isGrounded) // [change]
        {
            return;
        }

        if (playerStatus == null || !playerStatus.UseStamina(rollStaminaDrain))
        {
            return;
        }

        rollDirection = GetRollDirection();

        if (rollDirection.sqrMagnitude < 0.0001f)
        {
            return;
        }

        rollDirection.Normalize();

        if (visualTransform != null)
        {
            visualTransform.rotation = Quaternion.LookRotation(rollDirection, Vector3.up);
        }

        isRolling = true;
        isRunning = false;
        isBlocking = false;
        blockInput = false;
        wasMoving = false;
        PlayRollSound();

        rollTimer = 0f;
        rollSpeed = rollDistance / rollDuration;
    }

    private void EndRoll()
    {
        if (!isRolling)
        {
            return;
        }

        isRolling = false;
        rollTimer = 0f;
        BlockStaminaRecovery();

        Vector3 velocity = rb.linearVelocity;
        velocity.x = 0f;
        velocity.z = 0f;
        rb.linearVelocity = velocity;
    }

    private Vector3 GetRollDirection()
    {
        if (moveDirection.sqrMagnitude > 0.0001f)
        {
            return moveDirection;
        }

        if (cameraPivot != null)
        {
            Vector3 forward = cameraPivot.forward;
            forward.y = 0f;

            if (forward.sqrMagnitude > 0.0001f)
            {
                return forward.normalized;
            }
        }

        return Vector3.zero;

    }

    private void UpdateAnimator()
    {
        Vector3 velocity = rb.linearVelocity;
        velocity.y = 0f;
        Vector3 horizontalVelocity = velocity;

        float speed = horizontalVelocity.magnitude;
        
        animator.SetFloat("Speed", speed);
        animator.SetBool("IsRunning", isRunning);
        animator.SetBool("IsGrounded", isGrounded);
        animator.SetFloat("VerticalVelocity", rb.linearVelocity.y);
        animator.SetBool("IsBlocking", isBlocking);
        animator.SetFloat("BlockMoveX", moveInput.x);
        animator.SetFloat("BlockMoveY", moveInput.y);
        animator.SetInteger(blockStyleHash, GetCurrentBlockStyle()); // [add]

        animator.SetBool("IsRolling", isRolling);
    }

    private int GetCurrentBlockStyle() // [add]
    {
        return playerWeaponController != null
            ? playerWeaponController.CurrentBlockStyle
            : 0;
    }

    private void HandleMovement()
    {
        if (isRolling)
        {
            HandleRollMovement();
            return;
        }

        if (isHitReacting) // [add]
        {
            Vector3 hitReactVelocity = rb.linearVelocity; // [add]
            hitReactVelocity.x = 0f; // [add]
            hitReactVelocity.z = 0f; // [add]
            rb.linearVelocity = hitReactVelocity; // [add]
            return; // [add]
        }

        float speed = isBlocking ? blockMoveSpeed : (isRunning ? runSpeed : walkSpeed); // 막기 중에는 걷기보다 느리게 이동

        // velocity.y 값은 rb.linearVelocity.y 값을 이용하고, x,z축 방향 값만 바꿔서 넣어준다.
        Vector3 velocity = rb.linearVelocity;

        // 지상에선 공격중에 이동정지
        if (isGrounded && isAttacking)
        {
            velocity.x = 0f;
            velocity.z = 0f;
            rb.linearVelocity = velocity;
            return;
        }

        // 점프 후에 이동입력 없어도 이동 유지
        if (isGrounded)
        {
            velocity.x = moveDirection.x * speed;
            velocity.z = moveDirection.z * speed;
        }
        else
        {
            // 공중에서는 기존 속도 유지 = 즉, 아무것도 안 건드림
            // 코드를 적지 않는다! 구현을 하지 않는다! 논리적인 구조만으로 해결! = 최고의 성능/ 최고의 개발법

            //이고 싶었지만, 콜라이더 충돌인지 비빔인지 때문인지 과한 비거리가 나와서 무언갈 추가하게 됨

            /*
            //벽점프 추가 전
            Vector3 horizontalVelocity = new Vector3(velocity.x, 0f, velocity.z);

            if (horizontalVelocity.magnitude > maxAirHorizontalSpeed)
            {
                horizontalVelocity = horizontalVelocity.normalized * maxAirHorizontalSpeed;
                velocity.x = horizontalVelocity.x;
                velocity.z = horizontalVelocity.z;
            }
            */

            //벽점프 추가 후
            Vector3 horizontalVelocity = airMoveDirection * airMoveSpeed;

            float airSpeedLimit = isRunning
                ? runSpeed
                : Mathf.Max(maxAirHorizontalSpeed, airMoveSpeed); // [change]

            if (horizontalVelocity.magnitude > airSpeedLimit)
            {
                horizontalVelocity = horizontalVelocity.normalized * airSpeedLimit;
            }
            
            velocity.x = horizontalVelocity.x;
            velocity.z = horizontalVelocity.z;            
        }

        if (!isGrounded && velocity.y > maxAirVerticalSpeed)
        {
            velocity.y = maxAirVerticalSpeed;
        }

        rb.linearVelocity = velocity;
    }

    private void HandleRollMovement()
    {
        Vector3 velocity = rb.linearVelocity;        

        float moveDistance = rollSpeed * Time.fixedDeltaTime;

        if (CanRollMove(rollDirection, moveDistance))
        {
            velocity.x = rollDirection.x * rollSpeed;
            velocity.z = rollDirection.z * rollSpeed;            
        }
        else
        {
            velocity.x = 0f;
            velocity.z = 0f;
        }

        rb.linearVelocity = velocity;
    }

    private bool CanRollMove(Vector3 direction, float distance)
    {
        if (direction.sqrMagnitude < 0.0001f)
        {
            return false;
        }

        if (bodyCollider == null)
        {
            return false;
        }

        Vector3 center = transform.TransformPoint(bodyCollider.center);
        Vector3 scale = transform.lossyScale;

        float heightScale = Mathf.Abs(scale.y);
        float radiusScale = Mathf.Max(
            Mathf.Abs(scale.x),
            Mathf.Abs(scale.z));

        float height = bodyCollider.height * heightScale;
        float radius = bodyCollider.radius * radiusScale;
        // Vector3 center = rb.position + Vector3.up * (rollCastHeight * 0.5f);

        float halfHeight = Mathf.Max(height * 0.5f - radius, 0f);

        Vector3 point1 = center + Vector3.up * halfHeight;
        Vector3 point2 = center - Vector3.up * halfHeight;

        bool blocked = Physics.CapsuleCast(
            point1,
            point2,
            radius,
            direction,
            distance + rollCastSkin,
            rollCollisionMask,
            QueryTriggerInteraction.Collide);

        return !blocked;

    }

    private void HandleAttackStarted()
    {
        if (cameraPivot == null)
        {
            return;
        }

        Vector3 forward = cameraPivot.forward;
        forward.y = 0f;

        if (forward.sqrMagnitude < 0.0001f)
        {
            return;
        }
        forward.Normalize();

        visualFacingDirection = forward;
        isVisualRotationLocked = true;
        isAttacking = true;

        blockInput = false;
        isBlocking = false;
        wasMoving = false;

        if (isGrounded)
        {
            Vector3 velocity = rb.linearVelocity;
            velocity.x = 0f;
            velocity.z = 0f;
            rb.linearVelocity = velocity;
        }
    }

    private void HandleAttackEnded()
    {
        isVisualRotationLocked = false;
        isAttacking = false;
        BlockStaminaRecovery();
    }

    public void PlayHitReact() // [add]
    {
        if (playerStatus != null && playerStatus.IsDead)
        {
            return;
        }

        if (isRolling)
        {
            return;
        }

        if (animator != null)
        {
            animator.SetTrigger(hitReactTriggerHash); // [add]
        }

        isHitReacting = true; // [add]
        hitReactTimer = hitReactFailSafeDuration; // [change]
        isRunning = false; // [add]
        blockInput = false; // [add]
        isBlocking = false; // [add]
        wasMoving = false; // [add]

        if (isGrounded && rb != null) // [add]
        {
            Vector3 velocity = rb.linearVelocity; // [add]
            velocity.x = 0f; // [add]
            velocity.z = 0f; // [add]
            rb.linearVelocity = velocity; // [add]
        }
    }

    public void EndHitReact() // [add]
    {
        if (!isHitReacting)
        {
            return;
        }

        isHitReacting = false; // [add]
        hitReactTimer = 0f; // [add]
        BlockStaminaRecovery(); // [add]
    }

    private void UpdateHitReact() // [add]
    {
        if (!isHitReacting)
        {
            return;
        }

        hitReactTimer -= Time.deltaTime; // [add]

        if (hitReactTimer > 0f)
        {
            return;
        }

        EndHitReact(); // [change]
    }

    private void BlockStaminaRecovery()
    {
        staminaRecoveryTimer = staminaRecoveryDelay;

        if (playerStatus != null)
        {
            playerStatus.BlockStaminaRecovery(staminaRecoveryDelay);
        }
    }

    /*
    private void OnDrawGizmos()
    {
        if (groundCheckPoint == null) return;

        Gizmos.color = isGrounded ? Color.green : Color.yellow;
        Gizmos.DrawWireSphere(groundCheckPoint.position, groundCheckRadius);
    }
    */

    public void LockCameraRotation()
    {
        isCameraRotationLocked = true;
    }

    public void UnlockCameraRotation()
    {
        isCameraRotationLocked = false;
    }

    public void SnapViewToWorldForward(Vector3 worldForward) // [add]
    {
        worldForward.y = 0f; // [add]

        if (worldForward.sqrMagnitude < 0.0001f) // [add]
        {
            worldForward = Vector3.forward; // [add]
        }

        worldForward.Normalize(); // [add]

        Quaternion targetRotation =
            Quaternion.LookRotation(worldForward, Vector3.up); // [add]

        transform.rotation = targetRotation; // [add]

        pitch = 0f; // [add]
        cameraPivotYaw = 0f; // [add]
        lookInput = Vector2.zero; // [add]

        if (cameraPivot != null) // [add]
        {
            cameraPivot.localRotation = Quaternion.identity; // [add]
        }

        if (visualTransform != null) // [add]
        {
            visualTransform.rotation = targetRotation; // [add]
        }

        visualFacingDirection = worldForward; // [add]

        HandleZoom(); // [add]
    }

    private bool IsMouseActionBlocked() // [add]
    {
        return Cursor.lockState != CursorLockMode.Locked; // [add]
    }

    private void OnDrawGizmos()
    {
        //Roll        
        Vector3 direction = GetCameraForwardDebugDirection();

        bool blocked = Physics.Raycast(
            transform.position,
            direction,
            rollDistance,
            rollCollisionMask,
            QueryTriggerInteraction.Collide);

        Gizmos.color = blocked ? Color.yellow : Color.green;
        Gizmos.DrawRay(transform.position, direction * rollDistance);

        //GroundCheck
        if (bodyCollider == null)
        {
            return;
        }

        Vector3 scale = transform.lossyScale;

        float heightScale = Mathf.Abs(scale.y);
        float radiusScale = Mathf.Max(Mathf.Abs(scale.x), Mathf.Abs(scale.z));

        float height = bodyCollider.height * heightScale;
        float bodyRadius = bodyCollider.radius * radiusScale;

        float castRadius = bodyRadius * castRadiusRatio;

        Vector3 center = transform.TransformPoint(bodyCollider.center);

        float lowerHemisphereCenterOffset = Mathf.Max(height * 0.5f - bodyRadius, 0f);

        Vector3 point1 = center - transform.up * lowerHemisphereCenterOffset;
        Vector3 point2 = point1 - transform.up * (bodyRadius * point2Ratio);

        #if UNITY_EDITOR
        Handles.color = Color.red;
        Handles.DrawWireDisc(point1, transform.up, castRadius);
        Handles.DrawWireDisc(point2, transform.up, castRadius);
        #endif

    }

    private Vector3 GetCameraForwardDebugDirection()
    {
        if (cameraPivot != null) // [변경]
        {
            Vector3 forward = cameraPivot.forward;
            forward.y = 0f;

            if (forward.sqrMagnitude > 0.0001f)
            {
                return forward.normalized;
            }
        }

        if (mainCamera != null) // [추가]
        {
            Vector3 forward = mainCamera.forward;
            forward.y = 0f;

            if (forward.sqrMagnitude > 0.0001f)
            {
                return forward.normalized;
            }
        }

        Vector3 fallbackForward = transform.forward;
        fallbackForward.y = 0f;

        if (fallbackForward.sqrMagnitude > 0.0001f)
        {
            return fallbackForward.normalized;
        }

        return Vector3.forward;
    }
}



