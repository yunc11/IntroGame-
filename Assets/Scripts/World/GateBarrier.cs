using System.Collections;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;


public class GateBarrier : MonoBehaviour
{
    public string gateId = "MineGate";
    public float openDepth = 6f;
    public float openTime = 2.5f;
    public bool startOpen = false;
    public bool debugKey = true;

    public bool IsOpen { get; private set; }
    private Vector3 closedPos;
    private Coroutine moving;

    private void Awake() => closedPos = transform.localPosition;

    private void Start()
    {
        if (startOpen) SetOpenInstant(true);
    }

    /// <summary>Open the barrier with this id (returns false if none found).</summary>
    public static bool Open(string id)
    {
        foreach (var g in FindObjectsByType<GateBarrier>(FindObjectsSortMode.None))
            if (g.gateId == id) { g.Open(); return true; }
        return false;
    }

    public void Open()
    {
        if (IsOpen) return;
        IsOpen = true;
        if (moving != null) StopCoroutine(moving);
        moving = StartCoroutine(Move(closedPos + Vector3.down * openDepth, false));
    }

    public void Close()
    {
        if (!IsOpen) return;
        IsOpen = false;
        if (moving != null) StopCoroutine(moving);
        SetBlocking(true);
        moving = StartCoroutine(Move(closedPos, true));
    }

    private void SetOpenInstant(bool open)
    {
        IsOpen = open;
        transform.localPosition = open ? closedPos + Vector3.down * openDepth : closedPos;
        SetBlocking(!open);
    }

    private IEnumerator Move(Vector3 target, bool closing)
    {
        Vector3 start = transform.localPosition;
        for (float t = 0f; t < 1f; t += Time.deltaTime / openTime)
        {
            float e = t * t * (3f - 2f * t);
            Vector3 shake = closing ? Vector3.zero : new Vector3(Random.Range(-0.03f, 0.03f), 0f, Random.Range(-0.03f, 0.03f));
            transform.localPosition = Vector3.Lerp(start, target, e) + shake;
            yield return null;
        }
        transform.localPosition = target;
        if (!closing) SetBlocking(false);
        moving = null;
    }

    private void SetBlocking(bool on)
    {
        foreach (var c in GetComponentsInChildren<Collider>()) c.enabled = on;
        var obstacle = GetComponent<NavMeshObstacle>();
        if (obstacle != null) obstacle.enabled = on;
    }

#if UNITY_EDITOR
    private void Update()
    {
        if (debugKey && Keyboard.current != null && Keyboard.current.gKey.wasPressedThisFrame)
        {
            if (IsOpen) Close(); else Open();
        }
    }
#endif
}
