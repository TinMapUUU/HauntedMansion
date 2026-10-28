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

    public DoorDirection Direction => direction;
    public bool HasDoor => hasDoor;
}