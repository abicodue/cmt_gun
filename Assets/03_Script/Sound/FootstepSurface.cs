using UnityEngine;

public enum FootstepSurfaceType
{
    Grass,
    Earth
}

public class FootstepSurface : MonoBehaviour
{
    [SerializeField] private FootstepSurfaceType surfaceType = FootstepSurfaceType.Grass;

    public FootstepSurfaceType SurfaceType => surfaceType;
}
