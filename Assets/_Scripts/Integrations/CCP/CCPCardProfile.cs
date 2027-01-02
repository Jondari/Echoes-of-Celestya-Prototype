using UnityEngine;
using CCPCard = CCP.Card;
using CCPCardData = CCP.CardData;

[CreateAssetMenu(menuName = "Data/CCP Card Profile")]
public class CCPCardProfile : CCPCardData
{
    private static CCPCardBinding GetBinding(CCPCard card)
    {
        return card != null
            ? card.GetComponent<CCPCardBinding>()
            : null;
    }

    public override bool CanPickUp(CCPCard card)
    {
        CCPCardBinding binding = GetBinding(card);

        return binding != null
            && CardInteractionService.CanInteractWith(binding.Model);
    }

    private static EnemyView GetEnemy(CCP.ICardTarget target)
    {
        return target is CCP.CardTarget cardTarget && cardTarget != null
            ? cardTarget.GetComponentInParent<EnemyView>()
            : null;
    }

    public override bool CanDropOn(CCPCard card, CCP.CardDropZone zone)
    {
        CCPCardBinding binding = GetBinding(card);

        return binding != null
            && binding.Owner != null
            && zone != null
            && zone == binding.Owner.PlayZone
            && CardInteractionService.CanInteractWith(binding.Model)
            && !CardInteractionService.RequiresManualTarget(binding.Model);
    }

    public override bool CanTargetAny(CCPCard card, CCP.ICardTarget target)
    {
        CCPCardBinding binding = GetBinding(card);

        return binding != null
            && binding.Owner != null
            && CardInteractionService.CanInteractWith(binding.Model)
            && CardInteractionService.RequiresManualTarget(binding.Model)
            && GetEnemy(target) != null;
    }

    public override void OnUsed(CCPCard card, CCP.CardGroup group)
    {
        CCPCardBinding binding = GetBinding(card);
        if (binding == null || binding.Owner == null)
            return;

        if (group == null || group != binding.Owner.PlayGroup
            || !CardInteractionService.TryPlay(binding.Model))
        {
            binding.Owner.RecoverAfterUse(card, binding.Model);
        }
    }

    public override void OnTargetedUseAny(CCPCard card, CCP.ICardTarget target)
    {
        CCPCardBinding binding = GetBinding(card);
        if (binding == null || binding.Owner == null)
            return;

        EnemyView enemy = GetEnemy(target);
        if (enemy == null || !CardInteractionService.TryPlay(binding.Model, enemy))
        {
            binding.Owner.RecoverAfterUse(card, binding.Model);
        }
    }

    public override void OnTargetingStart(CCPCard card)
    {
        CCP.CardGroup group = card.parentCardGroup;

        if (group == null)
            return;

        // Preserve the arrow's position while moving the card.
        CCPArrowView arrowView = card.GetComponentInChildren<CCPArrowView>();

        Vector3 arrowPosition = arrowView != null
            ? arrowView.transform.position
            : Vector3.zero;

        // Restore the card's original scale and orientation.
        group.HoverAnimationSafe.Unhover(card);

        // Recalculate the card's resting position in the hand.
        group.OnCardUnhovered(card);

        card.transform.SetPositionAndRotation(
            card.destinationPosition,
            card.destinationRotation);

        // Keep the arrow pointing at the cursor.
        if (arrowView != null && card.dynamicArrow != null)
        {
            card.dynamicArrow.PointAtWorld(
                card.transform.position,
                arrowPosition);
        }
    }
}