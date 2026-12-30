using UnityEngine;

[RequireComponent(typeof(CardView))]
public class NativeCardPointer : MonoBehaviour
{
    [SerializeField] private LayerMask dropLayer;

    private CardView cardView;
    private Vector3 dragStartPosition;
    private Quaternion dragStartRotation;

    private void Awake()
    {
        cardView = GetComponent<CardView>();
    }

    private void OnMouseEnter()
    {
        if (!Interactions.Instance.PlayerCanHover())
            return;
        cardView.SetVisible(false);
        Vector3 pos = new(transform.position.x, -2, 0);
        CardViewHoverSystem.Instance.Show(cardView.Card, pos);
    }

    private void OnMouseExit()
    {
        if (!Interactions.Instance.PlayerCanHover())
            return;
        CardViewHoverSystem.Instance.Hide();
        cardView.SetVisible(true);
    }

    private void OnMouseDown()
    {
        if (!Interactions.Instance.PlayerCanInteract())
            return;
        if (cardView.Card.ManualTargetEffect != null)
        {
            ManualTargetSystem.Instance.StartTargeting(transform.position);
        }
        else
        {
            Interactions.Instance.PlayerIsDragging = true;
            cardView.SetVisible(true);
            CardViewHoverSystem.Instance.Hide();
            dragStartPosition = transform.position;
            dragStartRotation = transform.rotation;
            transform.rotation = Quaternion.Euler(0, 0, 0);
            transform.position = MouseUtil.GetMousePositionInWorldSpace(-1);
        }
    }

    private void OnMouseDrag()
    {
        if (!Interactions.Instance.PlayerCanInteract())
            return;
        if (cardView.Card.ManualTargetEffect != null)
            return;
        transform.position = MouseUtil.GetMousePositionInWorldSpace(-1);
    }

    private void OnMouseUp()
    {
        if (!Interactions.Instance.PlayerCanInteract())
            return;
        if (cardView.Card.ManualTargetEffect != null)
        {
            EnemyView target = ManualTargetSystem.Instance.EndTargeting(MouseUtil.GetMousePositionInWorldSpace(-1));
            if (target != null && ManaSystem.Instance.HasEnoughMana(cardView.Card.Mana))
            {
                PlayCardGA playCardGA = new(cardView.Card, target);
                ActionSystem.Instance.Perform(playCardGA);
            }
        }
        else
        {
            if (ManaSystem.Instance.HasEnoughMana(cardView.Card.Mana)
            && Physics.Raycast(transform.position, Vector3.forward, out RaycastHit hit, 10f, dropLayer))
            {
                // Play card
                PlayCardGA playCardGA = new(cardView.Card);
                ActionSystem.Instance.Perform(playCardGA);
            }
            else
            {
                // Return to the initial position and rotation
                transform.position = dragStartPosition;
                transform.rotation = dragStartRotation;
            }
            Interactions.Instance.PlayerIsDragging = false;
        }
    }
}
