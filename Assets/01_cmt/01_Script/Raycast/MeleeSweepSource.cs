using UnityEngine;

public class MeleeSweepSource : MonoBehaviour
{
    [SerializeField] private Transform sweepStart;
    [SerializeField] private Transform sweepEnd;
    [SerializeField] private float sweepRadius = 0.5f;
    [SerializeField] private int sampleCount = 4;

    public Transform SweepStart => sweepStart;
    public Transform SweepEnd => sweepEnd;
    public float SweepRadius => sweepRadius;
    public int SampleCount => Mathf.Max(2, sampleCount);

    public bool IsValid
    {
        get
        {
            return sweepStart != null && sweepEnd != null;
        }
    }

    private void OnDrawGizmos()
    {
        if (sweepStart == null || sweepEnd == null)
        {
            return;
        }

        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(sweepStart.position, sweepRadius);
        Gizmos.DrawWireSphere(sweepEnd.position, sweepRadius);
        Gizmos.DrawLine(sweepStart.position, sweepEnd.position);

    }

}
