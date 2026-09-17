using System.Collections;
using UnityEngine;

public class WeaponEffects : MonoBehaviour
{
    [Header("Muzzle Flash")]
    public GameObject muzzleFlash;
    public float muzzleFlashTime = 0.05f;

    [Header("Tracer")]
    public Material tracerMaterial;
    public float tracerWidth = 0.02f;
    public float tracerDuration = 0.05f;

    public void PlayMuzzleFlash()
    {
        if (muzzleFlash == null)
            return;

        muzzleFlash.SetActive(true);

        StartCoroutine(HideMuzzleFlash());
    }

    private IEnumerator HideMuzzleFlash()
    {
        yield return new WaitForSeconds(muzzleFlashTime);

        if (muzzleFlash != null)
            muzzleFlash.SetActive(false);
    }

    public void PlayTracer(Vector3 start, Vector3 end)
    {
        GameObject tracerObject = new GameObject("Tracer");

        LineRenderer line = tracerObject.AddComponent<LineRenderer>();

        line.positionCount = 2;

        line.SetPosition(0, start);
        line.SetPosition(1, end);

        line.startWidth = tracerWidth;
        line.endWidth = tracerWidth;

        line.material = tracerMaterial;

        line.useWorldSpace = true;

        StartCoroutine(DestroyTracer(tracerObject));
    }

    private IEnumerator DestroyTracer(GameObject tracer)
    {
        yield return new WaitForSeconds(tracerDuration);

        Destroy(tracer);
    }
}