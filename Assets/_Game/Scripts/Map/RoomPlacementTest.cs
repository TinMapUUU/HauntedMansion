using UnityEngine;
using UnityEngine.InputSystem;

public class RoomPlacementTest : MonoBehaviour
{
    [SerializeField] private RoomPiece roomPrefab;
    [SerializeField] private Transform placementAnchor;

    private RoomPiece previewRoom;
    private bool placed = false;

    private void Start()
    {
        SpawnPreview();
    }

    private void Update()
    {
        if (previewRoom == null || placed)
            return;

        // R = xoay 90 độ
        if (Keyboard.current.rKey.wasPressedThisFrame)
        {
            previewRoom.Rotate90Clockwise();
        }

        // Enter = xác nhận đặt
        if (Keyboard.current.enterKey.wasPressedThisFrame)
        {
            PlaceRoom();
        }
    }

    private void SpawnPreview()
    {
        previewRoom = Instantiate(
            roomPrefab,
            placementAnchor.position,
            Quaternion.identity
        );

        previewRoom.SetPreview(true);
    }

    private void PlaceRoom()
    {
        previewRoom.SetPreview(false);
        placed = true;

        Debug.Log("Room placed!");
    }
}