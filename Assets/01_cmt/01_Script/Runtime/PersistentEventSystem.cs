using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem.UI;

public class PersistentEventSystem : MonoBehaviour
{
    private static GameObject currentEventSystemObject;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Bootstrap() // [add]
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
        EnsureEventSystem();
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode) // [add]
    {
        EnsureEventSystem();
    }

    private static void EnsureEventSystem() // [add]
    {
        EventSystem[] eventSystems =
            FindObjectsByType<EventSystem>(
                FindObjectsInactive.Include,
                FindObjectsSortMode.None);

        EventSystem selectedEventSystem = null;

        if (currentEventSystemObject != null)
        {
            selectedEventSystem =
                currentEventSystemObject.GetComponent<EventSystem>();
        }

        if (selectedEventSystem == null && EventSystem.current != null)
        {
            selectedEventSystem = EventSystem.current;
        }

        if (selectedEventSystem == null && eventSystems.Length > 0)
        {
            selectedEventSystem = eventSystems[0];
        }

        if (selectedEventSystem == null)
        {
            selectedEventSystem = CreateEventSystem();
        }

        currentEventSystemObject = selectedEventSystem.gameObject;

        if (currentEventSystemObject.transform.parent != null) // [add]
        {
            currentEventSystemObject.transform.SetParent(null); // [add]
        }

        DontDestroyOnLoad(currentEventSystemObject);

        EnsureInputModule(currentEventSystemObject);
        RemoveDuplicateEventSystems(eventSystems, selectedEventSystem);
    }

    private static EventSystem CreateEventSystem() // [add]
    {
        GameObject eventSystemObject = new GameObject("EventSystem");
        eventSystemObject.AddComponent<EventSystem>();
        eventSystemObject.AddComponent<InputSystemUIInputModule>();

        return eventSystemObject.GetComponent<EventSystem>();
    }

    private static void EnsureInputModule(GameObject eventSystemObject) // [add]
    {
        if (eventSystemObject == null)
        {
            return;
        }

        if (eventSystemObject.GetComponent<InputSystemUIInputModule>() == null)
        {
            eventSystemObject.AddComponent<InputSystemUIInputModule>();
        }
    }

    private static void RemoveDuplicateEventSystems( // [add]
        EventSystem[] eventSystems,
        EventSystem selectedEventSystem)
    {
        if (eventSystems == null || selectedEventSystem == null)
        {
            return;
        }

        for (int i = 0; i < eventSystems.Length; i++)
        {
            EventSystem eventSystem = eventSystems[i];

            if (eventSystem == null || eventSystem == selectedEventSystem)
            {
                continue;
            }

            Destroy(eventSystem.gameObject);
        }
    }
}
