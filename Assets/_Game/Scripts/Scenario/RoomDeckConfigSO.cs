using System;
using System.Collections.Generic;
using UnityEngine;

namespace HauntedMansion.Scenario
{
    [CreateAssetMenu(fileName = "RoomDeckConfig", menuName = "HauntedMansion/Room Deck Config")]
    public class RoomDeckConfigSO : ScriptableObject
    {
        [Header("Room Data Assets (10 total rooms)")]
        [Tooltip("The starting safe foyer.")]
        public RoomDataSO startingFoyer;

        [Tooltip("The 9 rooms to form the deck.")]
        public List<RoomDataSO> deckRooms = new List<RoomDataSO>();

        [Header("Early Batch Constraints")]
        [Tooltip("Total rooms in early guaranteed batch (slots 0..earlyBatchSize-1). Default 5.")]
        public int earlyBatchSize = 5;

        [Tooltip("Guaranteed Event rooms in early batch. Default 2.")]
        public int earlyGuaranteedEvents = 2;

        [Tooltip("Guaranteed Gun room in early batch. Default true.")]
        public bool earlyGuaranteedGun = true;

        /// <summary>
        /// Builds and shuffles a weighted deck guaranteeing Gun room and 2 Event rooms in the early batch
        /// (slots 0..4 in deck, corresponding to explored rooms 2..6 of the mansion).
        /// </summary>
        public List<RoomDataSO> BuildWeightedDeck(int seed = -1)
        {
            if (seed >= 0)
            {
                UnityEngine.Random.InitState(seed);
            }

            List<RoomDataSO> itemPool = new List<RoomDataSO>();
            List<RoomDataSO> eventPool = new List<RoomDataSO>();
            List<RoomDataSO> normalPool = new List<RoomDataSO>();

            foreach (var r in deckRooms)
            {
                if (r == null) continue;
                r.SyncClassificationAndRoomType();
                if (r.classification == RoomClassification.Item || r.roomType == RoomType.Item)
                    itemPool.Add(r);
                else if (r.classification == RoomClassification.Event || r.roomType == RoomType.Event)
                    eventPool.Add(r);
                else
                    normalPool.Add(r);
            }

            Shuffle(itemPool);
            Shuffle(eventPool);
            Shuffle(normalPool);

            List<RoomDataSO> earlyBatch = new List<RoomDataSO>();

            // 1. Prioritize Gun Room
            if (earlyGuaranteedGun)
            {
                RoomDataSO gunRoom = itemPool.Find(r => r.isGunRoom);
                if (gunRoom != null)
                {
                    earlyBatch.Add(gunRoom);
                    itemPool.Remove(gunRoom);
                }
                else if (itemPool.Count > 0)
                {
                    earlyBatch.Add(itemPool[0]);
                    itemPool.RemoveAt(0);
                }
            }

            // 2. Guarantee 2 Event rooms
            for (int i = 0; i < earlyGuaranteedEvents && eventPool.Count > 0; i++)
            {
                earlyBatch.Add(eventPool[0]);
                eventPool.RemoveAt(0);
            }

            // 3. Fill remaining early batch slots with Normal rooms
            while (earlyBatch.Count < earlyBatchSize && normalPool.Count > 0)
            {
                earlyBatch.Add(normalPool[0]);
                normalPool.RemoveAt(0);
            }

            // Shuffle early batch so specific order within slots 0..4 is randomized
            Shuffle(earlyBatch);

            // 4. Combine remaining cards
            List<RoomDataSO> remainingPool = new List<RoomDataSO>();
            remainingPool.AddRange(itemPool);
            remainingPool.AddRange(eventPool);
            remainingPool.AddRange(normalPool);
            Shuffle(remainingPool);

            List<RoomDataSO> finalDeck = new List<RoomDataSO>();
            finalDeck.AddRange(earlyBatch);
            finalDeck.AddRange(remainingPool);

            return finalDeck;
        }

        private static void Shuffle<T>(List<T> list)
        {
            for (int i = list.Count - 1; i > 0; i--)
            {
                int rnd = UnityEngine.Random.Range(0, i + 1);
                T tmp = list[i];
                list[i] = list[rnd];
                list[rnd] = tmp;
            }
        }
    }
}
