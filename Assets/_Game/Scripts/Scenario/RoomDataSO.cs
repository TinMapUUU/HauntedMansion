using System;
using UnityEngine;

namespace HauntedMansion.Scenario
{
    public enum RoomClassification
    {
        Safe,
        Item,
        Normal,
        Event
    }

    [CreateAssetMenu(fileName = "RoomData_", menuName = "HauntedMansion/Room Data")]
    public class RoomDataSO : ScriptableObject
    {
        [Header("Room Identity")]
        public string roomName;
        public RoomPiece prefab;
        public RoomClassification classification = RoomClassification.Normal;
        public RoomType roomType = RoomType.Normal;
        public ScenarioType scenarioAffinity = ScenarioType.None;

        [Header("Special Room Flags")]
        public bool isGunRoom = false;
        public bool isWineCellar = false;
        public bool isLibrary = false;

        [Header("Deck Weighting")]
        [Range(1, 10)]
        public int weight = 1;

        [TextArea(2, 4)]
        public string description = "";

        public void SyncClassificationAndRoomType()
        {
            switch (classification)
            {
                case RoomClassification.Safe:
                    roomType = RoomType.Foyer;
                    break;
                case RoomClassification.Item:
                    roomType = RoomType.Item;
                    break;
                case RoomClassification.Event:
                    roomType = RoomType.Event;
                    break;
                case RoomClassification.Normal:
                    roomType = RoomType.Normal;
                    break;
            }
        }

        private void OnValidate()
        {
            SyncClassificationAndRoomType();
        }

        public RoomDefinition ToRoomDefinition()
        {
            SyncClassificationAndRoomType();
            return new RoomDefinition
            {
                roomName = this.roomName,
                prefab = this.prefab,
                roomType = this.roomType,
                scenarioAffinity = this.scenarioAffinity,
                isGunRoom = this.isGunRoom,
                isWineCellar = this.isWineCellar,
                isLibrary = this.isLibrary,
                description = this.description
            };
        }
    }
}
