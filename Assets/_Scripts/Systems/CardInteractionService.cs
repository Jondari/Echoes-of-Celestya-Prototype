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
}