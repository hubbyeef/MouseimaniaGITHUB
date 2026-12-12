using NUnit.Framework;
using NUnit.Framework.Interfaces;
using System;
using UnityEngine;
using static Unity.Collections.Unicode;

public enum EncounterState
{
    Dialogue,
    Intro,
    ActiveFight,
    Victory,
    Defeat,
    PowerUp,
    LevelComplete
}

public sealed class RunState : MonoBehaviour
{
    public int LevelIndex { get; set; } = 1;
    public int MaxLives { get; set; } = 3;
    public int CurrentLives { get; set; } = 3;
    public int Ressurections { get; set; } = 0;

    public bool IsPhaseOutUnlocked { get; set; } = false;

    public float MinSensitivity { get; set; } = 0.1f;
    public float MaxSensitivity { get; set; } = 0.4f;
    public float CurrentSensitivity { get; set; } = 0.2f;

    /// public List<object> ActivePowerUps { get; set; } = new(); Later replace object with PowerUp class
}

public sealed class EncounterStateMachine
{
    public EncounterState CurrentState { get; private set; } = EncounterState.Intro;
    public RunState Run { get; } = new RunState();

    // Events and Actions are used to notify other parts of the game when the state changes or when certain actions are requested.
    // They're kinda like methods to call other methods whenever those things happen. For example, when the state changes, OnStateChanged
    // is triggered, and any method subscribed to it will be called with the previous and current states as parameters.
    public event Action<EncounterState, EncounterState>? OnStateChanged;
    public event Action? OnRequestPowerUpDraft;
    public event Action? OnLoadNextLevel;

    private float _stateTimer;

    public EncounterStateMachine(RunState runState)
    {
        // Ensure that the runState is not null when creating an instance of EncounterStateMachine. And if it is, then it passes a clear error message on compile time.
        Run = runState ?? throw new ArgumentNullException(nameof(runState));
    }

    public void StartEncounter()
    {
        // Reset the player's lives to the maximum at the start of each encounter.
        Run.CurrentLives = Run.MaxLives;
        TransitionTo(EncounterState.Intro, duration: 1.5f);
    }

    // The Tick method is called every frame to update the state machine based on the current state and the elapsed time (deltaTime).
    public void Tick(float deltaTime)
    {
        switch (CurrentState)
        {

            // In the Intro state, we wait for a short duration before transitioning to the ActiveFight state.
            case EncounterState.Intro:
                _stateTimer -= deltaTime;
                if (_stateTimer <= 0f)
                {
                    TransitionTo(EncounterState.ActiveFight);
                }
                break;

            case EncounterState.ActiveFight:
                // Boss pattern controller & combat scripts run while active.
                // They call NotifyBossDefeated() or NotifyPlayerHit() as events happen.
                break;

            // In the Victory state, we wait for a short duration before transitioning to the PowerUp state and requesting a power-up draft.
            case EncounterState.Victory:
                _stateTimer -= deltaTime;
                if (_stateTimer <= 0f)
                {
                    TransitionTo(EncounterState.PowerUp);

                    // Invokes all methods subscribed to the OnRequestPowerUpDraft event, which will handle the logic for presenting the player with power-up choices.
                    OnRequestPowerUpDraft?.Invoke();
                }
                break;

            case EncounterState.Defeat:
            case EncounterState.PowerUp:
            case EncounterState.LevelComplete:
                break;
        }
    }

    // This method is called when the player takes damage. It reduces the player's current lives and checks if the player has run out of lives.
    public void NotifyPlayerHit(int damage = 1)
    {
        // If the current state is not ActiveFight, we ignore the hit notification.
        if (CurrentState != EncounterState.ActiveFight) return;

        // Reduce the player's current lives by the damage amount, ensuring it doesn't go below zero.
        Run.CurrentLives = Math.Max(0, Run.CurrentLives - damage);

        // Checks if the player has run out of lives AFTER taking damage. If so, it transitions to the Defeat state and handles the player's out-of-lives scenario.
        if (Run.CurrentLives <= 0)
        {
            TransitionTo(EncounterState.Defeat);
            HandlePlayerOutOfLives();
        }
    }

    // THis method handles the scenario when the player runs out of lives. If the player has any ressurections left, it will use one and restore the player's lives to half of
    // the maximum (or full max lives if following a Legendary rule). If no ressurections are left, it will transition to the Defeat state.
    private void HandlePlayerOutOfLives()
    {
        if (Run.Ressurections > 0)
        {
            Run.Ressurections -= 1;
            Run.CurrentLives = Math.Max(1, Run.MaxLives / 2); // Or full MaxLives per Legendary rule
            TransitionTo(EncounterState.ActiveFight);
        }
        else
        {
            TransitionTo(EncounterState.Defeat);
        }
    }

    // This method is called when the boss is defeated. It transitions to the Victory state and unlocks the Phase Out (P) feature if the player has completed the first fight.
    public void NotifyBossDefeated()
    {
        if (CurrentState != EncounterState.ActiveFight) return;

        // Unlock Phase Out (P) after completing the first fight
        if (Run.LevelIndex == 1)
        {
            Run.IsPhaseOutUnlocked = true;
        }

        TransitionTo(EncounterState.Victory, duration: 1.25f);
    }

    public void SelectPowerUp(object chosenPowerUp) // CHANGE THIS LATER TO POWERUP CLASS
    {
        if (CurrentState != EncounterState.PowerUp) return;

        // Run.ActivePowerUps.Add(chosenPowerUp); // RIGHT NOW, you cant use this line because you dont have a power up script for this.
        // ApplyChosenPowerUpModifiers(chosenPowerUp, Run);

        TransitionTo(EncounterState.LevelComplete);
        Run.LevelIndex += 1;
        OnLoadNextLevel?.Invoke();
        StartEncounter();
    }


    // This method handles the transition between states. It updates the CurrentState, sets the state timer, and invokes the OnStateChanged event to notify other parts of the game about the state change.
    private void TransitionTo(EncounterState nextState, float duration = 0f)
    {
        if (CurrentState == nextState) return;

        var previous = CurrentState;
        CurrentState = nextState;
        _stateTimer = duration;
        OnStateChanged?.Invoke(previous, CurrentState);
    }

}
