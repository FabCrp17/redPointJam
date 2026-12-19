using UnityEngine;

[RequireComponent(typeof(LineRenderer))]
public class WebThread : MonoBehaviour
{
    [SerializeField] private Transform startPoint;
    [SerializeField] private Transform endPoint;

    private LineRenderer lineRenderer;

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        lineRenderer.positionCount = 2;
    }

    public void SetEndPoint(Transform point)
    {
        endPoint = point;
    }

    private void LateUpdate()
    {
        if (startPoint == null || endPoint == null)
        {
            return;
        }

        lineRenderer.SetPosition(0, startPoint.position);
        lineRenderer.SetPosition(1, endPoint.position);
    }
}

