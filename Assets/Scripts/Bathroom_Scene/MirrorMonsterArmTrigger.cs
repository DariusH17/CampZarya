using System.Collections;
using UnityEngine;
using UnityEngine.Rendering;

[RequireComponent(typeof(Collider))]
public class MirrorMonsterArmTrigger : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Camera mirrorCamera;
    [SerializeField] private GameObject monsterRoot;

    [Header("Timing")]
    [SerializeField] private float armDelay = 2f;

    [Header("Options")]
    [SerializeField] private string monsterLayerName = "MirrorMonster";
    [SerializeField] private bool oneShot = true;
    [SerializeField] private bool disableMonsterShadows = true;

    private bool used;
    private int monsterLayer = -1;

    private void Awake()
    {
        monsterLayer = LayerMask.NameToLayer(monsterLayerName);

        if (monsterLayer == -1)
        {
            Debug.LogError($"Layer '{monsterLayerName}' does not exist.");
            return;
        }

        if (monsterRoot != null)
            SetLayerRecursively(monsterRoot, monsterLayer);

        if (disableMonsterShadows && monsterRoot != null)
            DisableShadowsRecursively(monsterRoot);

        if (mirrorCamera != null)
            SetLayerVisibleOnCamera(mirrorCamera, monsterLayer, false);
    }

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

        if (other.GetComponentInParent<RESurvivalHorrorController>() == null)
            return;

        used = true;
        StartCoroutine(ArmRoutine());
    }

    private IEnumerator ArmRoutine()
    {
        if (armDelay > 0f)
            yield return new WaitForSecondsRealtime(armDelay);

        if (mirrorCamera != null && monsterLayer != -1)
            SetLayerVisibleOnCamera(mirrorCamera, monsterLayer, true);
    }

    private void SetLayerVisibleOnCamera(Camera cam, int layer, bool visible)
    {
        int bit = 1 << layer;

        if (visible)
            cam.cullingMask |= bit;
        else
            cam.cullingMask &= ~bit;
    }

    private void SetLayerRecursively(GameObject obj, int layer)
    {
        obj.layer = layer;

        foreach (Transform child in obj.transform)
            SetLayerRecursively(child.gameObject, layer);
    }

    private void DisableShadowsRecursively(GameObject obj)
    {
        Renderer[] renderers = obj.GetComponentsInChildren<Renderer>(true);

        foreach (Renderer r in renderers)
            r.shadowCastingMode = ShadowCastingMode.Off;
    }
}