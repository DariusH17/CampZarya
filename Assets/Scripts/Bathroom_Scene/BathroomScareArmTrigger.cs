using System.Collections;
using UnityEngine;

[RequireComponent(typeof(Collider))]
public class BathroomScareArmTrigger : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private MirrorLookPullTrigger mirrorTrigger;

    [Header("Timing")]
    [SerializeField] private float armDelay = 2f;

    [Header("Options")]
    [SerializeField] private bool oneShot = true;

    private bool used;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
            col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (oneShot && used)
            return;

        RESurvivalHorrorController horrorController = other.GetComponentInParent<RESurvivalHorrorController>();
        if (horrorController == null)
            return;

        if (mirrorTrigger == null)
        {
            Debug.LogWarning("BathroomScareArmTrigger: Mirror trigger is not assigned.");
            return;
        }

        used = true;

        mirrorTrigger.BindPlayer(horrorController);

        StartCoroutine(ArmRoutine());
    }

    private IEnumerator ArmRoutine()
    {
        if (armDelay > 0f)
            yield return new WaitForSecondsRealtime(armDelay);

        if (mirrorTrigger != null)
            mirrorTrigger.Arm();
    }
}