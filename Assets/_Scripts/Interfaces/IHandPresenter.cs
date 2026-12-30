using System.Collections;
using System;

public interface IHandPresenter
{
    IEnumerator Draw(Card card);
    IEnumerator Discard(Card card, Action<Card> onRemoved);
}
