using UnityEngine;

public class CorridorDarknessEnvelope : MonoBehaviour
{
    [SerializeField] private DreamPhaseController dreamController;
    [SerializeField] private Transform darknessStartPoint;
    [SerializeField] private Transform darknessEndPoint;

    private bool trackingDarkness;

    public void BeginTracking()
    {
        if (dreamController == null || !dreamController.IsDreamPhaseActive)
            return;

        trackingDarkness = true;
    }

    public void StopTracking()
    {
        trackingDarkness = false;
    }

    private void Update()
    {
        if (!trackingDarkness || dreamController == null || !dreamController.IsDreamPhaseActive)
            return;

        if (darknessStartPoint == null || darknessEndPoint == null || dreamController.Player == null)
            return;

        Vector3 start = darknessStartPoint.position;
        Vector3 end = darknessEndPoint.position;
        Vector3 segment = end - start;

        float length = segment.magnitude;
        if (length <= 0.001f)
            return;

        Vector3 direction = segment / length;
        float distanceAlong = Vector3.Dot(dreamController.Player.position - start, direction);

        float t = Mathf.Clamp01(distanceAlong / length);
        float curvedT = Mathf.SmoothStep(0f, 1f, t);

        dreamController.SetCorridorDarknessNormalized(curvedT);
    }
}