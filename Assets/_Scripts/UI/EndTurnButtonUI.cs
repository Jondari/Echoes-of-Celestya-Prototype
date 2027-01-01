using UnityEngine;
using UnityEngine.EventSystems;

public class EndTurnButtonUI : MonoBehaviour
{
    public void OnClick()
    {
        // Release the button's focus so navigation can return to the hand.
        EventSystem eventSystem = EventSystem.current;

        if (eventSystem != null &&
            eventSystem.currentSelectedGameObject == gameObject)
        {
            eventSystem.SetSelectedGameObject(null);
        }

        if (!Interactions.Instance.PlayerCanInteract())
            return;

        EnemyTurnGA enemyTurnGA = new();
        ActionSystem.Instance.Perform(enemyTurnGA);
    }
}
