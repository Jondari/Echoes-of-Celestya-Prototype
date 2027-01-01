using UnityEngine;
using CCPCard = CCP.Card;

[RequireComponent(typeof(CCPCard))]
public class CCPCardBinding : MonoBehaviour
{
    [SerializeField] private CardVisual cardVisual;

    public Card Model { get; private set; }

    public CCPHandPresenter Owner { get; private set; }

    public void Bind(Card card, CCPHandPresenter owner)
    {
        Model = card;
        Owner = owner;
    }

    public void Render()
    {
        cardVisual.Render(Model);
    }
}