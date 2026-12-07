
using UnityEngine;
using UnityEngine.InputSystem;

public class ControlRemapping : MonoBehaviour
{
    private InputActionRebindingExtensions.RebindingOperation
        rebindOperation;

    private void Update()
    {
        if (Keyboard.current == null || GameInput.Controls == null)
            return;

        if (rebindOperation != null)
            return;

        if (Keyboard.current.f6Key.wasPressedThisFrame)
            StartRebind();

        if (Keyboard.current.f7Key.wasPressedThisFrame)
            ResetBindings();
    }

    private void StartRebind()
    {
        InputAction action = GameInput.Controls.Gameplay.Interact;

        GameInput.Controls.Gameplay.Disable();

        Debug.Log("Press a new interaction key. Escape to cancel.");

        rebindOperation = action.PerformInteractiveRebinding(0)
            .WithControlsHavingToMatchPath("<Keyboard>")
            .WithControlsExcluding("<Keyboard>/f6")
            .WithControlsExcluding("<Keyboard>/f7")
            .WithCancelingThrough("<Keyboard>/escape")
            .OnComplete(operation =>
            {
                GameInput.SaveBindings();

                Debug.Log("Interaction key changed to: " +
                    action.GetBindingDisplayString(0));

                FinishRebind();
            })
            .OnCancel(operation =>
            {
                Debug.Log("Remapping cancelled.");
                FinishRebind();
            });

        rebindOperation.Start();
    }

    private void FinishRebind()
    {
        rebindOperation?.Dispose();
        rebindOperation = null;

        GameInput.Controls?.Gameplay.Enable();
    }

    private void ResetBindings()
    {
        GameInput.Controls.asset.RemoveAllBindingOverrides();
        GameInput.SaveBindings();

        Debug.Log("Default controls restored.");
    }

    private void OnDisable()
    {
        rebindOperation?.Cancel();
    }
}
