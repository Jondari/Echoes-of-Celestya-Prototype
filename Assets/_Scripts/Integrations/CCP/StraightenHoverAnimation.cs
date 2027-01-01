using System;
using CCP;
using DG.Tweening;
using UnityEngine;
using CCPCard = CCP.Card;

[Serializable]
[AddTypeMenu("Straighten And Scale Up", 110)]
public class StraightenHoverAnimation : IHoverAnimation
{
    [SerializeField] private ScaleUpHoverAnimation scaleUp = new();
    [SerializeField] private float rotationDuration = 0.15f;

    public void Hover(CCPCard card)
    {
        Transform hoverer = card.cardHoverer.transform;

        DOTween.Kill(hoverer, this);

        scaleUp.Hover(card);

        // Compensate for the card's rotation in the hand fan.
        Rotate(hoverer, Quaternion.Inverse(card.destinationRotation));

        TrackHandChanges(card);
    }

    public void Unhover(CCPCard card)
    {
        Transform hoverer = card.cardHoverer.transform;

        DOTween.Kill(hoverer, this);

        scaleUp.Unhover(card);

        // Restore the original orientation within the hand fan.
        Rotate(hoverer, Quaternion.identity);
    }

    private void Rotate(Transform hoverer, Quaternion rotation)
    {
        hoverer.DOLocalRotateQuaternion(rotation, rotationDuration)
            .SetEase(Ease.OutQuad)
            .SetId(this)
            .SetUpdate(CardControllerSettings.Instance.useUnscaledTime);
    }

    private void TrackHandChanges(CCPCard card)
    {
        CCP.CardGroup group = card.parentCardGroup;

        if (group == null)
            return;

        group.onCardAdded += RefreshRotation;
        group.onCardRemoved += RefreshRotation;
        card.onHoverEnd += StopTracking;

        void RefreshRotation(CCPCard changedCard)
        {
            Transform hoverer = card.cardHoverer.transform;

            DOTween.Kill(hoverer, this);

            Rotate(hoverer, Quaternion.Inverse(card.destinationRotation));
        }

        void StopTracking()
        {
            group.onCardAdded -= RefreshRotation;
            group.onCardRemoved -= RefreshRotation;
            card.onHoverEnd -= StopTracking;
        }
    }
}