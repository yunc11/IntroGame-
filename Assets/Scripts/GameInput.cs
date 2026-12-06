using UnityEngine.InputSystem;
using UnityEngine;

public class GameInput : MonoBehaviour
{
    private const string BindingSaveKey = "GameInputBindings";

    public static GameControls Controls { get; private set; }

    private void Awake()
    {
        Controls = new GameControls();

        // Restore any player-customised control bindings.
        string savedBindings = PlayerPrefs.GetString(
            BindingSaveKey, ""
        );

        if (!string.IsNullOrEmpty(savedBindings))
        {
            Controls.asset.LoadBindingOverridesFromJson(savedBindings);
        }
    }

    private void OnEnable()
    {
        Controls?.Gameplay.Enable();
    }

    private void OnDisable()
    {
        Controls?.Gameplay.Disable();
    }

    public static void SaveBindings()
    {
        if (Controls == null)
            return;

        string json = Controls.asset.SaveBindingOverridesAsJson();

        PlayerPrefs.SetString(BindingSaveKey, json);
        PlayerPrefs.Save();
    }

    private void OnDestroy()
    {
        Controls?.Dispose();
        Controls = null;
    }
}
