using UnityEngine;

public class Dorm4DoorInteractable : DoorInteractable
{
    [Header("Dorm 4 Settings")]
    [SerializeField] private float dormOpenAngle = 75f;

    protected override void Awake()
    {
        openAngle = dormOpenAngle;
        startsLocked = false;
        base.Awake();
    }

    public override void Interact()
    {
        if (isOpen || isAnimating)
            return;

        StartOpenRoutine();
    }
}
