using UnityEngine;
using CCPCard = CCP.Card;

[RequireComponent(typeof(LineRenderer))]
public class CCPArrowView : MonoBehaviour
{
    [SerializeField, Min(0f)] private float headOffset = 0.5f;

    private LineRenderer lineRenderer;
    private CCPCard card;

    private void Awake()
    {
        lineRenderer = GetComponent<LineRenderer>();
        card = GetComponentInParent<CCPCard>();

        lineRenderer.useWorldSpace = true;
        lineRenderer.positionCount = 2;
    }

    private void LateUpdate()
    {
        if (card == null)
            return;

        Vector3 startPosition = card.transform.position;
        Vector3 endPosition = transform.position;

        // Stop the line before the arrowhead.
        Vector3 lineEndPosition = Vector3.MoveTowards(
            endPosition,
            startPosition,
            headOffset);

        lineRenderer.SetPosition(0, startPosition);
        lineRenderer.SetPosition(1, lineEndPosition);
    }
}