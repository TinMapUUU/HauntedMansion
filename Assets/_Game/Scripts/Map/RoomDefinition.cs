using UnityEngine;

public enum ScenarioType
{
    None,
    Ghost,
    Maniac
}

[System.Serializable]
public class RoomDefinition
{
    public string roomName;
    public RoomPiece prefab;
    public RoomType roomType = RoomType.Normal;
    public ScenarioType scenarioAffinity = ScenarioType.None;

    [Header("Special Room Flags")]
    public bool isGunRoom = false;
    public bool isWineCellar = false;
    public bool isLibrary = false;

    [TextArea(2, 4)]
    public string description = "";
}