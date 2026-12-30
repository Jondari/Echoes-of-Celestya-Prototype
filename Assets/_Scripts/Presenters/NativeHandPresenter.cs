using DG.Tweening;
using System;
using System.Collections;
using UnityEngine;

public class NativeHandPresenter : MonoBehaviour, IHandPresenter
{
    [SerializeField] private HandView handView;
    [SerializeField] private Transform drawPilePoint;
    [SerializeField] private Transform discardPilePoint;

    public IEnumerator Draw(Card card)
    {
        CardView cardView = CardViewCreator.Instance.CreateCardView(
            card,
            drawPilePoint.position,
            drawPilePoint.rotation
        );

        yield return handView.AddCard(cardView);
    }

    public IEnumerator Discard(Card card, Action<Card> onRemoved)
    {
        CardView cardView = handView.RemoveCard(card);

        onRemoved(cardView.Card);

        cardView.transform.DOScale(Vector3.zero, 0.15f);
        Tween tween = cardView.transform.DOMove(discardPilePoint.position, 0.15f);
        yield return tween.WaitForCompletion();
        Destroy(cardView.gameObject);
    }
}
