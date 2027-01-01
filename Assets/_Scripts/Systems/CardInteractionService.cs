public static class CardInteractionService
{
    public static bool RequiresManualTarget(Card card)
    {
        return card.ManualTargetEffect != null;
    }

    public static bool HasEnoughMana(Card card)
    {
        return ManaSystem.Instance.HasEnoughMana(card.Mana);
    }

    public static void Play(Card card)
    {
        PlayCardGA playCardGA = new(card);
        ActionSystem.Instance.Perform(playCardGA);
    }

    public static void Play(Card card, EnemyView target)
    {
        PlayCardGA playCardGA = new(card, target);
        ActionSystem.Instance.Perform(playCardGA);
    }

    public static bool CanInteractWith(Card card)
    {
        return card != null
            && CardSystem.Instance != null
            && Interactions.Instance != null
            && BattleFlowSystem.Instance != null
            && ActionSystem.Instance != null
            && Interactions.Instance.PlayerCanInteract()
            && CardSystem.Instance.ContainsInHand(card);
    }

    public static bool TryPlay(Card card, EnemyView target = null)
    {
        if (!CanInteractWith(card) || ManaSystem.Instance == null)
            return false;

        if (!HasEnoughMana(card))
            return false;

        if (RequiresManualTarget(card))
        {
            if (target == null)
                return false;

            Play(card, target);
        }
        else
        {
            if (target != null)
                return false;

            Play(card);
        }

        return true;
    }
}