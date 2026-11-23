using UnityEngine;

[CreateAssetMenu(fileName = "RoomData_", menuName = "Haunted Mansion/Room Data")]
public class RoomDataSO : ScriptableObject
{
    [Header("Room Identity")]
    public string roomName;
    public RoomType roomType = RoomType.Normal;
    public ScenarioType scenarioAffinity = ScenarioType.None;
    public GameObject roomPrefab;

    [TextArea(2, 4)]
    public string description = "";

    [Header("Special Room Flags")]
    public bool isSafeRoom = false;
    public bool isGunRoom = false;
    public bool isWineCellar = false;
    public bool isLibrary = false;
    public bool isMirrorRoom = false;

    [Header("Item Spawn Settings")]
    [Range(0f, 1f)]
    public float itemSpawnProbability = 0f;

    public RoomPiece RoomPiecePrefab => roomPrefab != null ? roomPrefab.GetComponent<RoomPiece>() : null;
}
