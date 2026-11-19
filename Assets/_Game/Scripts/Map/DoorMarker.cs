using UnityEngine;

public enum DoorDirection
{
    North,
    East,
    South,
    West
}

public class DoorMarker : MonoBehaviour
{
    [SerializeField] private DoorDirection direction;
    [SerializeField] private bool hasDoor = true;

    public DoorDirection Direction
    {
        get => direction;
        set => direction = value;
    }

    public bool HasDoor
    {
        get => hasDoor;
        set => hasDoor = value;
    }
}