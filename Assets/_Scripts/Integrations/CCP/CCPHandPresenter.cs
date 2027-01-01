using DG.Tweening;
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using CCPCard = CCP.Card;

public class CCPHandPresenter : MonoBehaviour, IHandPresenter, IMoveHandler
{
    [Header("Card")]
    [SerializeField] private CCPCard cardPrefab;
    [SerializeField] private CCPCardProfile autoProfile;
    [SerializeField] private CCPCardProfile targetProfile;

    [Header("Groups")]
    [SerializeField] private CCP.CardGroup handGroup;
    [SerializeField] private CCP.CardDropZone playZone;

    [Header("Piles")]
    [SerializeField] private Transform drawPilePoint;
    [SerializeField] private Transform discardPilePoint;

    private readonly Dictionary<Card, CCPCard> views = new();
    private const float AnimationDuration = 0.15f;

    public CCP.CardDropZone PlayZone => playZone;
    public CCP.CardGroup PlayGroup => playZone.cardGroup;

    public void RecoverAfterUse(CCPCard view, Card model)
    {
        StartCoroutine(RestoreNextFrame(view, model));
    }

    private IEnumerator RestoreNextFrame(CCPCard view, Card model)
    {
        // Let CCP finish processing the drop or targeted use.
        yield return null;

        if (view == null || model == null || CardSystem.Instance == null)
            yield break;

        if (!views.TryGetValue(model, out CCPCard currentView) || currentView != view)
            yield break;

        int index = CardSystem.Instance.HandIndex(model);
        if (index < 0 || view.parentCardGroup == handGroup)
            yield break;

        view.ResetVisuals();
        view.MoveToGroupAtPosition(handGroup, index);
    }

    public IEnumerator Draw(Card card)
    {
        CCPCard view = Instantiate(
            cardPrefab,
            drawPilePoint.position,
            drawPilePoint.rotation
        );

        CCPCardBinding binding = view.GetComponent<CCPCardBinding>();
        binding.Bind(card, this);

        CCPCardProfile profile =
            CardInteractionService.RequiresManualTarget(card)
                ? targetProfile
                : autoProfile;

        view.Initialize(profile);
        binding.Render();

        views.Add(card, view);

        handGroup.AddBack(view);

        Transform visuals = view.cardVisuals.transform;
        Vector3 originalScale = visuals.localScale;
        visuals.localScale = Vector3.zero;

        Tween tween = visuals.DOScale(originalScale, AnimationDuration)
            .SetLink(view.gameObject);

        yield return tween.WaitForCompletion();
    }

    public IEnumerator Discard(Card card, Action<Card> onRemoved)
    {
        if (!views.TryGetValue(card, out CCPCard view))
        {
            Debug.LogWarning("No CCP view found for the discarded card.", this);
            onRemoved(card);
            yield break;
        }

        views.Remove(card);

        if (view == null)
        {
            onRemoved(card);
            yield break;
        }

        view.MoveToGroup(null);
        view.ResetVisuals();

        onRemoved(card);

        view.transform.DOScale(Vector3.zero, AnimationDuration)
            .SetLink(view.gameObject);

        Tween tween = view.transform
            .DOMove(discardPilePoint.position, AnimationDuration)
            .SetLink(view.gameObject);

        yield return tween.WaitForCompletion();

        if (view != null)
            Destroy(view.gameObject);
    }

    private void LateUpdate()
    {
        EventSystem eventSystem = EventSystem.current;

        if (eventSystem == null
            || eventSystem.currentSelectedGameObject != null
            || !handGroup.allowNavigation
            || handGroup.Back() == null)
            return;

        eventSystem.SetSelectedGameObject(gameObject);
    }

    public void OnMove(AxisEventData eventData)
    {
        if (!Interactions.Instance.PlayerCanInteract())
            return;

        if (CCPCard.movingCard != null || CCPCard.targetingCard != null)
            return;

        CCPCard card = handGroup.Back();

        if (card == null || !card.Focus())
            return;

        // Reveal the keyboard focus if it was hidden by the pointer.
        if (CCPCard.focusHidden)
        {
            ExecuteEvents.Execute(
                card.gameObject,
                eventData,
                ExecuteEvents.moveHandler);
        }

        eventData.Use();
    }
}