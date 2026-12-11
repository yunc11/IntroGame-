using System.Collections;
using UnityEngine;


public class PortalFragment : MonoBehaviour
{
    [Tooltip("Which Energy Core (0, 1 or 2) restores this piece.")]
    public int restoredByCore;
    public Vector3 brokenLocalPos;
    public Quaternion brokenLocalRot = Quaternion.identity;
    public Vector3 restoredLocalPos;
    public Quaternion restoredLocalRot = Quaternion.identity;
    public float floatTime = 2f;

    public void Break()
    {
        StopAllCoroutines();
        transform.localPosition = brokenLocalPos;
        transform.localRotation = brokenLocalRot;
    }

    public void Restore() => StartCoroutine(FloatUp());

    private IEnumerator FloatUp()
    {
        Vector3 startPos = transform.localPosition;
        Quaternion startRot = transform.localRotation;
        // Lift off the ground first, then glide into place.
        Vector3 lifted = startPos + Vector3.up * 1.5f;
        for (float t = 0f; t < 0.5f; t += Time.deltaTime)
        {
            transform.localPosition = Vector3.Lerp(startPos, lifted, Mathf.SmoothStep(0f, 1f, t / 0.5f));
            transform.localRotation = startRot * Quaternion.Euler(0f, t * 120f, 0f);
            yield return null;
        }
        Vector3 from = transform.localPosition;
        Quaternion fromRot = transform.localRotation;
        for (float t = 0f; t < floatTime; t += Time.deltaTime)
        {
            float k = Mathf.SmoothStep(0f, 1f, t / floatTime);
            transform.localPosition = Vector3.Lerp(from, restoredLocalPos, k) + Vector3.up * Mathf.Sin(k * Mathf.PI) * 0.6f;
            transform.localRotation = Quaternion.Slerp(fromRot, restoredLocalRot, k);
            yield return null;
        }
        transform.localPosition = restoredLocalPos;
        transform.localRotation = restoredLocalRot;
    }
}
