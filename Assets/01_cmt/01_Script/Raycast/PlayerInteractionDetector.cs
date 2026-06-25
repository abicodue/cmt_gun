using UnityEngine;

public class PlayerInteractionDetector : MonoBehaviour
{
    [SerializeField]
    private PlayerInputReader inputReader;

    [SerializeField]
    private Camera m_cam;

    [SerializeField]
    private LayerMask m_detectionMask;

    [SerializeField]
    private float m_distance = 3.5f;

    [SerializeField]
    private GameObject actor;

    [SerializeField]
    private bool showDebug = false;

    [SerializeField]
    private Transform cameraPivot;

    [SerializeField]
    private Transform aimPivot; // [추가]

    private GameObject currentTarget;
    private GameObject previousTarget;

    private WorldItem currentWorldItem;

    private Shop currentShop;

    // 현재 Raycast 대상에서 찾은 IInteractable 캐싱
    private IInteractable currentInteractable;



    public GameObject CurrentTarget => currentTarget;
    public WorldItem CurrentWorldItem => currentWorldItem;
    public Shop CurrentShop => currentShop;
    public IInteractable CurrentInteractable => currentInteractable;
    public bool HasInteractableTarget => currentInteractable != null;
    public GameObject Actor => actor != null ? actor : gameObject;

    private void Awake()
    {
        if (inputReader == null)
        {
            inputReader = GetComponentInParent<PlayerInputReader>();
        }

        if (m_cam == null)
        {
            m_cam = Camera.main;
        }

        if (aimPivot == null && m_cam != null)
        {
            aimPivot = m_cam.transform.parent; // [추가]
        }

        if (cameraPivot == null && m_cam != null)
        {
            cameraPivot = m_cam.transform.parent;
        }
    }

    private void Update()
    {
        currentTarget = RaycastDetect();

        CacheCurrentComponents();

        DebugTarget();

        // [추가] E키 입력 시 범용 IInteractable 실행 (아이템/상점은 개별 라우터가 처리하므로 제외)
        if (inputReader != null && inputReader.InteractPressedThisFrame)
        {
            if (currentInteractable != null)
            {
                // WorldItem과 Shop은 기존 스크립트(ItemPickupCollector 등)에서 처리하므로 중복 방지
                if (!(currentInteractable is WorldItem) && !(currentInteractable is Shop))
                {
                    if (currentInteractable.CanInteract(Actor))
                    {
                        currentInteractable.Interact(Actor);
                    }
                }
            }
        }
    }

    private GameObject RaycastDetect()
    {
        if (m_cam == null)
        {
            return null;
        }

        Vector2 screenCenter = new Vector2(Screen.width * 0.5f, Screen.height * 0.5f);
        Ray ray = m_cam.ScreenPointToRay(screenCenter);

        float cameraOffset = 0f;

        Transform distancePivot = aimPivot != null ? aimPivot : cameraPivot; // [추가]

        if (distancePivot != null)
        {
            cameraOffset = Vector3.Distance(
                m_cam.transform.position,
                distancePivot.position); // [변경]
        }

        float rayDistance = cameraOffset + m_distance;



        if (showDebug)
        {
            Debug.Log(
                $"cameraOffset: {cameraOffset}, " +
                $"rayDistance: {rayDistance}, " +
                $"cameraLocalZ: {m_cam.transform.localPosition.z}");
        }

        /*
        Vector3 origin = actor != null ? actor.transform.position : transform.position;
        Vector3 direction = GetInteractionRayDirection();
        Ray ray = new Ray(origin, direction);
        */

        /*
        // Trigger Collider를 무시하던 방식
        if (Physics.Raycast(_ray, out RaycastHit hit, m_distance, m_interactableMask, QueryTriggerInteraction.Ignore))
        */

        // Trigger Collider도 RayCast로 감지
        if (Physics.Raycast(
                ray,
                out RaycastHit hit,
                rayDistance,
                m_detectionMask,
                QueryTriggerInteraction.Collide))
        {
            if (showDebug)
            {
                Debug.Log(
                $"Interaction Hit: {hit.collider.name}, " +
                $"Layer: {LayerMask.LayerToName(hit.collider.gameObject.layer)}");
            }

            Debug.DrawRay(ray.origin, ray.direction * hit.distance, Color.green);

            if (hit.collider.gameObject.layer == LayerMask.NameToLayer("Obstacle"))
            {
                return null;
            }

            GameObject currentActor = Actor;

            Vector3 actorPosition = currentActor.transform.position;
            Vector3 hitPosition = hit.collider.transform.position;

            actorPosition.y = 0f;
            hitPosition.y = 0f;

            float actorToHitDistance = Vector3.Distance(actorPosition, hitPosition);

            if (actorToHitDistance > m_distance)
            {
                return null;
            }

            return hit.collider.gameObject;
        }


        Debug.DrawRay(ray.origin, ray.direction * rayDistance, Color.magenta); // [변경] 실제 검출 Ray 전체 표시

        return null;
    }

    /*
    private Vector3 GetInteractionRayDirection()
    {
        if (m_cam != null)
        {
            return m_cam.transform.forward.normalized;
        }

        return transform.forward;
    }
    */

    private void CacheCurrentComponents()
    {
        currentWorldItem = null;
        currentShop = null;
        currentInteractable = null;

        if (currentTarget == null)
        {
            return;
        }

        currentWorldItem = currentTarget.GetComponentInParent<WorldItem>();
        currentShop = currentTarget.GetComponentInParent<Shop>();
        currentInteractable = currentTarget.GetComponentInParent<IInteractable>();
    }

    private void DebugTarget()
    {
        if (currentTarget == previousTarget)
        {
            return;
        }

        string interactKey = inputReader != null ? inputReader.InteractActionKey : "Interact";

        if (currentInteractable != null)
        {
            Debug.Log($"[{interactKey}] {currentInteractable.GetInteractPrompt()}");
        }
        else
        {
            Debug.Log("nothing to interact");
        }

        previousTarget = currentTarget;

        // IInteractable 적용 안했을때 버전
        /*
        if (currentWorldItem != null)
        {
            if (currentWorldItem.CanPickup)
            {
                Debug.Log($"[{interactKey}] 획득하기: {currentWorldItem.DisplayName} / {currentWorldItem.Description}");
            }
            else
            {
                Debug.Log($"획득 불가: {currentWorldItem.DisplayName}");
            }
        }
        else if (currentShop != null)
        {
            Debug.Log($"[{interactKey}] 상점 열기: {currentShop.name}");
        }
        else if (currentTarget != null)
        {
            Debug.Log($"[{interactKey}] {currentTarget.name}");
        }
        else
        {
            Debug.Log("nothing to interact");
        }

        previousTarget = currentTarget;
        */
    }
}
