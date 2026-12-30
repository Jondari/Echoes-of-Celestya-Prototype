using UnityEngine;

public class CardView : MonoBehaviour
{
    [SerializeField] private CardVisual cardVisual;

    public Card Card {  get; private set; }

    public void Setup(Card card)
    {
        this.Card = card;
        cardVisual.Render(card);
    }

    public void SetVisible(bool visible)
    {
        cardVisual.gameObject.SetActive(visible);
    }
}
