using UnityEngine;
using System.Collections.Generic;

public class MatchSetupSystem : Singleton<MatchSetupSystem>
{
    [SerializeField] private HeroData heroData;
    [SerializeField] private PerkData perkData;
    [SerializeField] private List<EnemyData> enemyDatas;
    [SerializeField] private GameObject standaloneEventSystem;
    [SerializeField] private AudioListener standaloneAudioListener;
    [SerializeField] private bool standaloneCounterAttackEnabled = true;
    [SerializeField] private SpriteRenderer backgroundRenderer;


    public void SetupBattle(Sprite backgroundOverride = null)
    {
        HeroData selectedHero = null;
        
        if (GameSession.Instance != null && GameSession.Instance.CurrentRun != null)
        {
            selectedHero = GameSession.Instance.CurrentRun.SelectedHero;
        }

        if (selectedHero == null)
        {
            selectedHero = heroData;
        }

        if (selectedHero == null)
        {
            Debug.LogError("No HeroData available to initialize the battle.", this);
            return;
        }

        List<CardData> deck = selectedHero.Deck;

        if (GameSession.Instance != null && GameSession.Instance.CurrentRun != null)
        {
            deck = GameSession.Instance.CurrentRun.CurrentDeck;
        }

        EnergySettings energySettings = new();

        if (GameSession.Instance != null
            && GameSession.Instance.CurrentRun != null)
        {
            energySettings = GameSession.Instance.CurrentRun.EnergySettings;
        }

        List<EnemyData> selectedEnemies = enemyDatas;

        if (GameSession.Instance != null && GameSession.Instance.CurrentRun != null)
        {
            selectedEnemies = GameSession.Instance.CurrentRun.CurrentEnemies;
        }

        if (selectedEnemies == null
            || selectedEnemies.Count == 0
            || selectedEnemies.Count > 3)
        {
            Debug.LogError("Battle requires between one and three enemies.", this);
            return;
        }

        foreach (EnemyData enemy in selectedEnemies)
        {
            if (enemy == null)
            {
                Debug.LogError("Battle composition contains a missing enemy.", this);
                return;
            }
        }

        if (backgroundOverride != null)
        {
            if (backgroundRenderer != null)
            {
                backgroundRenderer.sprite = backgroundOverride;
            }
            else
            {
                Debug.LogWarning(
                    "No background renderer assigned for the battle background override.",
                    this);
            }
        }

        ManaSystem.Instance.Setup(energySettings);
        HeroSystem.Instance.Setup(selectedHero);
        CardSystem.Instance.Setup(deck);
        EnemySystem.Instance.Setup(selectedEnemies);

        bool counterAttackEnabled = standaloneCounterAttackEnabled;

        if (GameSession.Instance != null)
        {
            counterAttackEnabled =
                GameSession.Instance.CurrentRun != null
                && GameSession.Instance.CurrentRun.CounterAttackEnabled;
        }

        if (counterAttackEnabled)
        {
            if (perkData != null)
            {
                PerkSystem.Instance.AddPerk(new Perk(perkData));
            }
            else
            {
                Debug.LogWarning(
                    "Counterattack is enabled, but no perk data is assigned.",
                    this);
            }
        }

        DrawCardsGA drawCardsGA = new(5);
        ActionSystem.Instance.Perform(drawCardsGA);
    }

    // Initialize Battle directly for standalone testing in the Editor.
    private void Start()
    {
    #if UNITY_EDITOR
        if (GameSession.Instance == null)
        {
            if (standaloneEventSystem != null)
            {
                standaloneEventSystem.SetActive(true);
            }
            else
            {
                Debug.LogWarning(
                    "No standalone EventSystem assigned for Battle testing.",
                    this
                );
            }

            SetupBattle();
        }
    #endif        
    }

    protected override void Awake()
    {
        base.Awake();

        if (Instance != this)
        {
            return;
        }

        if (standaloneAudioListener == null)
        {
            Debug.LogWarning(
                "No standalone AudioListener assigned for Battle.",
                this
            );
            return;
        }

        standaloneAudioListener.enabled = MusicSystem.Instance == null;
    }
}
