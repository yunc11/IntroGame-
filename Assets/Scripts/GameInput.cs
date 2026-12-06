
using UnityEngine;

public class GameInput : MonoBehaviour
{
    public static GameControls Controls { get; private set; }

    private void Awake()
    {
        Controls = new GameControls();
    }

    private void OnEnable()
    {
        Controls.Gameplay.Enable();
    }

    private void OnDisable()
    {
        Controls?.Gameplay.Disable();
    }

    private void OnDestroy()
    {
        Controls?.Dispose();
        Controls = null;
    }
}
