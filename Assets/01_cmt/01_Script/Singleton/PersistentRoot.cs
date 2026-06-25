using UnityEngine;

public class PersistentRoot : MonoBehaviour
{
    private static PersistentRoot instance;

    public static PersistentRoot Instance => instance; // [add]

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticState() // [add]
    {
        instance = null; // [add]
    }

    public static void DestroyCurrentRoot() // [add]
    {
        if (instance == null)
        {
            return;
        }

        PersistentRoot root = instance;
        instance = null;
        Destroy(root.gameObject);
    }

    private void Awake()
    {
        if (instance != null && instance != this)
        {
            Destroy(gameObject);
            return;
        }

        instance = this;
        DontDestroyOnLoad(gameObject);
    }

    private void OnDestroy() // [add]
    {
        if (instance == this)
        {
            instance = null;
        }
    }
}
