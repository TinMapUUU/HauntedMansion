using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using HauntedMansion.Core;
using HauntedMansion.Enemy;
using HauntedMansion.Events;
using HauntedMansion.Items;
using HauntedMansion.Scenario;

namespace HauntedMansion.UI
{
    /// <summary>
    /// Interactive 11-Color Block Minimap:
    /// - Compact view docked at top-right (260x270, zero overlap with 4:3 HUDPanel & BannerPanel).
    /// - Expanded view (960x680) with enlarged Vietnamese labels.
    /// - Live entity dots: Player = lime green (#8CFF2E), Boss = red (#FF2438), Minions = orange (#FF9F2E),
    ///   Dropped Items / Trap Locking Pin = pulsing golden marker with crisp white outline (#FFD43B).
    /// </summary>
    public class MinimapUIView : MonoBehaviour // Lớp vẽ và cập nhật bản đồ nhỏ góc phải cùng bản đồ toàn màn hình (phím M).
    {
        public const float RoomGridSpacing = 14.0f; // Bước lưới chuẩn 14m dùng quy đổi tọa độ thế giới sang ô trên minimap.

        private static readonly Color PlayerDotColor = ParseHex("#8CFF2E"); // Màu xanh lá sáng biểu thị chấm vị trí người chơi trên bản đồ.
        private static readonly Color BossDotColor = ParseHex("#FF2438"); // Màu đỏ rực đánh dấu vị trí Boss đang di chuyển trên minimap.
        private static readonly Color MinionDotColor = ParseHex("#FF9F2E"); // Màu cam biểu thị vị trí Tay Sai (Minion) trên bản đồ.
        private static readonly Color DroppedItemDotColor = ParseHex("#FFD43B"); // Màu vàng sáng đánh dấu vị trí vật phẩm bị đánh rơi trên mặt đất.

        private TMP_FontAsset activeFont; // Font chữ TextMeshPro dùng chung để hiển thị tiêu đề và nhãn phòng.

        // Các thành phần UI cho khung minimap thu gọn ở góc trên bên phải.
        private GameObject compactRoot; // Đối tượng gốc bật/tắt khung minimap thu gọn trên HUD.
        private RectTransform compactMapContainer; // Khung chứa RectTransform nơi vẽ các ô phòng và chấm thực thể thu gọn.
        private TMP_Text compactHeaderText; // Dòng tiêu đề hiển thị số phòng đã mở hoặc trạng thái khóa trên góc minimap.
        private Button compactExpandButton;

        // Expanded interactive modal
        private GameObject expandedOverlay;
        private RectTransform expandedMapContainer;
        private TMP_Text selectedRoomInfoText;
        private Button closeExpandedButton;

        private readonly List<GameObject> compactSpawnedNodes = new List<GameObject>();
        private readonly List<GameObject> expandedSpawnedNodes = new List<GameObject>();
        private readonly List<RectTransform> pulsingDroppedMarkers = new List<RectTransform>();

        private RoomZone selectedExpandedRoom;
        private bool isExpanded = false;
        private float liveRefreshTimer = 0f;
        private int openedFrame = -1;
        private int lastRenderSignature = int.MinValue;
        private bool lastRenderedExpanded = false;

        public bool IsCompactVisible => compactRoot != null && compactRoot.activeSelf;
        public bool IsExpanded => isExpanded && expandedOverlay != null && expandedOverlay.activeSelf;
        public string SelectedRoomInfoText => selectedRoomInfoText != null ? selectedRoomInfoText.text : "";
        public int RenderedCompactRoomCount { get; private set; }
        public int RenderedDroppedItemMarkerCount { get; private set; }
        public RectTransform CompactRectTransform => compactRoot != null ? compactRoot.GetComponent<RectTransform>() : null;

        public void Initialize(Transform canvasParent, TMP_FontAsset font)
        {
            if (compactRoot != null)
                return;

            activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            // --- 1. Compact Top-Right Minimap (260x270 — strictly clear of 4:3 BannerPanel!) ---
            compactRoot = new GameObject("Minimap_CompactPanel");
            compactRoot.transform.SetParent(canvasParent, false);
            RectTransform cRt = compactRoot.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(1f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(1f, 1f);
            cRt.anchoredPosition = new Vector2(-16f, -16f);
            cRt.sizeDelta = new Vector2(260f, 270f);

            Image cFrame = compactRoot.AddComponent<Image>();
            cFrame.color = new Color(0.05f, 0.05f, 0.10f, 0.90f);

            compactExpandButton = compactRoot.AddComponent<Button>();
            compactExpandButton.transition = Selectable.Transition.None;
            compactExpandButton.onClick.AddListener(OpenExpanded);

            compactHeaderText = CreateText(compactRoot.transform, "Header", activeFont, 21, TextAlignmentOptions.Center,
                new Color(0.95f, 0.86f, 0.56f), new Vector2(0f, 118f), new Vector2(248f, 28f));
            compactHeaderText.text = "BẢN ĐỒ [M] (1/11)";

            GameObject cArea = new GameObject("MapArea");
            cArea.transform.SetParent(compactRoot.transform, false);
            compactMapContainer = cArea.AddComponent<RectTransform>();
            compactMapContainer.anchorMin = new Vector2(0.5f, 0.5f);
            compactMapContainer.anchorMax = new Vector2(0.5f, 0.5f);
            compactMapContainer.anchoredPosition = new Vector2(0f, -14f);
            compactMapContainer.sizeDelta = new Vector2(240f, 222f);
            Image cAreaBg = cArea.AddComponent<Image>();
            cAreaBg.color = new Color(0.02f, 0.02f, 0.05f, 0.94f);
            cAreaBg.raycastTarget = false;

            // --- 2. Expanded Interactive Minimap Overlay (960x680) ---
            expandedOverlay = new GameObject("Minimap_ExpandedOverlay");
            expandedOverlay.transform.SetParent(canvasParent, false);
            RectTransform ovRt = expandedOverlay.AddComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = Vector2.zero;
            ovRt.offsetMax = Vector2.zero;
            expandedOverlay.AddComponent<Image>().color = new Color(0.02f, 0.02f, 0.05f, 0.84f);

            GameObject card = new GameObject("ExpandedCard");
            card.transform.SetParent(expandedOverlay.transform, false);
            RectTransform cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(960f, 680f);
            card.AddComponent<Image>().color = new Color(0.07f, 0.07f, 0.13f, 0.97f);

            CreateText(card.transform, "ExpandedTitle", activeFont, 32, TextAlignmentOptions.Left,
                new Color(0.96f, 0.84f, 0.45f), new Vector2(-120f, 304f), new Vector2(660f, 42f))
                .text = "BẢN ĐỒ DINH THỰ (CLICK Ô PHÒNG ĐỂ XEM TÊN)";

            // Entity Legend
            CreateText(card.transform, "EntityLegend", activeFont, 22, TextAlignmentOptions.Left,
                new Color(0.86f, 0.90f, 0.96f), new Vector2(-100f, 266f), new Vector2(700f, 30f))
                .text = "<color=#8CFF2E>•</color> Bạn   <color=#FF2438>•</color> Boss   <color=#FF9F2E>•</color> Tay Sai   <color=#FFD43B>•</color> Đồ Rơi / Chốt Bẫy";

            // Close button
            GameObject closeObj = new GameObject("CloseBtn");
            closeObj.transform.SetParent(card.transform, false);
            RectTransform clRt = closeObj.AddComponent<RectTransform>();
            clRt.anchorMin = new Vector2(0.5f, 0.5f);
            clRt.anchorMax = new Vector2(0.5f, 0.5f);
            clRt.anchoredPosition = new Vector2(360f, 298f);
            clRt.sizeDelta = new Vector2(190f, 44f);
            closeObj.AddComponent<Image>().color = new Color(0.52f, 0.14f, 0.18f, 1f);
            closeExpandedButton = closeObj.AddComponent<Button>();
            closeExpandedButton.onClick.AddListener(CloseExpanded);
            CreateText(closeObj.transform, "Label", activeFont, 23, TextAlignmentOptions.Center,
                Color.white, Vector2.zero, new Vector2(180f, 38f)).text = "[M / Esc] ĐÓNG";

            // Expanded Map Container
            GameObject eArea = new GameObject("ExpandedMapArea");
            eArea.transform.SetParent(card.transform, false);
            expandedMapContainer = eArea.AddComponent<RectTransform>();
            expandedMapContainer.anchorMin = new Vector2(0.5f, 0.5f);
            expandedMapContainer.anchorMax = new Vector2(0.5f, 0.5f);
            expandedMapContainer.anchoredPosition = new Vector2(0f, -6f);
            expandedMapContainer.sizeDelta = new Vector2(900f, 480f);
            eArea.AddComponent<Image>().color = new Color(0.03f, 0.03f, 0.07f, 0.96f);

            // Selected room info bar at bottom
            GameObject infoBg = new GameObject("SelectedRoomInfoBar");
            infoBg.transform.SetParent(card.transform, false);
            RectTransform infoRt = infoBg.AddComponent<RectTransform>();
            infoRt.anchorMin = new Vector2(0.5f, 0.5f);
            infoRt.anchorMax = new Vector2(0.5f, 0.5f);
            infoRt.anchoredPosition = new Vector2(0f, -290f);
            infoRt.sizeDelta = new Vector2(900f, 64f);
            infoBg.AddComponent<Image>().color = new Color(0.11f, 0.11f, 0.18f, 1f);

            selectedRoomInfoText = CreateText(infoBg.transform, "SelectedInfoText", activeFont, 26, TextAlignmentOptions.Center,
                new Color(0.98f, 0.94f, 0.82f), Vector2.zero, new Vector2(876f, 56f));
            selectedRoomInfoText.enableAutoSizing = true;
            selectedRoomInfoText.fontSizeMin = 20;
            selectedRoomInfoText.fontSizeMax = 26;
            selectedRoomInfoText.text = "Nhấn vào bất kỳ ô màu phòng nào trên bản đồ để xem tên và trạng thái.";

            expandedOverlay.SetActive(false);
        }

        private void Update()
        {
            if (compactRoot == null)
                return;

            if (Keyboard.current != null)
            {
                if (Keyboard.current.mKey.wasPressedThisFrame)
                {
                    if (isExpanded)
                    {
                        if (!Application.isPlaying || openedFrame != Time.frameCount)
                            CloseExpanded();
                    }
                    else if (!ModalInputLock.IsInputBlocked &&
                             (GameManager.Instance == null ||
                              (GameManager.Instance.CurrentPhase != GamePhase.GameOver &&
                               GameManager.Instance.CurrentPhase != GamePhase.Victory)))
                    {
                        OpenExpanded();
                    }
                }
                else if (isExpanded && Keyboard.current.escapeKey.wasPressedThisFrame &&
                         (!Application.isPlaying || openedFrame != Time.frameCount))
                {
                    ModalInputLock.MarkEscapeConsumedThisFrame();
                    CloseExpanded();
                }
            }

            if (pulsingDroppedMarkers.Count > 0 && Application.isPlaying)
            {
                float pulseScale = 1.0f + 0.28f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.0f));
                for (int i = pulsingDroppedMarkers.Count - 1; i >= 0; i--)
                {
                    if (pulsingDroppedMarkers[i] == null)
                    {
                        pulsingDroppedMarkers.RemoveAt(i);
                        continue;
                    }
                    pulsingDroppedMarkers[i].localScale = new Vector3(pulseScale, pulseScale, 1f);
                }
            }

            liveRefreshTimer += Time.unscaledDeltaTime;
            if (liveRefreshTimer >= 0.25f)
            {
                liveRefreshTimer = 0f;
                RefreshMinimap(graphOverride: null, forceRebuild: false);
            }
        }

        public void OpenExpanded()
        {
            if (expandedOverlay == null)
                return;

            if (ModalInputLock.IsOtherModalOpen(ModalInputLock.ExpandedMinimap))
                return;

            isExpanded = true;
            openedFrame = Time.frameCount;
            expandedOverlay.SetActive(true);
            expandedOverlay.transform.SetAsLastSibling();
            ModalInputLock.Acquire(ModalInputLock.ExpandedMinimap);
            RefreshMinimap(graphOverride: null, forceRebuild: true);
        }

        public void CloseExpanded()
        {
            isExpanded = false;
            if (expandedOverlay != null)
                expandedOverlay.SetActive(false);
            ModalInputLock.Release(ModalInputLock.ExpandedMinimap);
        }

        public void SelectRoomOnExpandedMap(RoomZone room)
        {
            selectedExpandedRoom = room;
            if (selectedRoomInfoText == null || room == null)
                return;

            string vnName = VietnameseLocalization.GetRoomDisplayName(room.roomName);
            string typeLabel = VietnameseLocalization.GetRoomTypeLabel(room.roomType);
            string statusNote;

            if (RoomEventCatalog.IsEventRoom(room.roomName))
            {
                bool done = RoomEventManager.Instance != null && RoomEventManager.Instance.IsEventCompleted(room.roomName);
                statusNote = done ? "Sự kiện phòng: Đã hoàn thành" : "Sự kiện phòng: Chưa kích hoạt [E]";
            }
            else if (room.roomType == RoomType.Item)
            {
                statusNote = "Phòng chứa vật phẩm trang bị";
            }
            else
            {
                statusNote = "Khu vực an toàn";
            }

            selectedRoomInfoText.text = $"{vnName}  |  {typeLabel}  |  {statusNote}";
            if (isExpanded)
            {
                RefreshMinimap(graphOverride: null, forceRebuild: true);
            }
        }

        public void RefreshMinimap(MansionGraph graphOverride = null, bool forceRebuild = true)
        {
            if (compactRoot == null)
                return;

            MansionGraph graph = graphOverride != null ? graphOverride : MansionGraph.Instance;
            IReadOnlyList<RoomZone> rooms = graph != null ? graph.AllRooms : System.Array.Empty<RoomZone>();
            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            int maxRooms = rpm != null ? rpm.MaxTotalRooms : 11;

            int signature = ComputeStateSignature(graph, rooms);
            if (!forceRebuild && graphOverride == null && signature == lastRenderSignature && lastRenderedExpanded == isExpanded)
                return;

            lastRenderSignature = signature;
            lastRenderedExpanded = isExpanded;

            if (compactHeaderText != null)
                compactHeaderText.text = $"BẢN ĐỒ [M] ({rooms.Count}/{maxRooms})";

            RenderedCompactRoomCount = rooms.Count;
            RenderedDroppedItemMarkerCount = 0;
            pulsingDroppedMarkers.Clear();

            RenderGraphIntoContainer(graph, rooms, compactMapContainer, compactSpawnedNodes, interactive: false);
            if (isExpanded && expandedMapContainer != null)
            {
                RenderGraphIntoContainer(graph, rooms, expandedMapContainer, expandedSpawnedNodes, interactive: true);
            }
        }

        private int ComputeStateSignature(MansionGraph graph, IReadOnlyList<RoomZone> rooms)
        {
            unchecked
            {
                int hash = 17;
                int roomCount = rooms != null ? rooms.Count : 0;
                hash = hash * 31 + roomCount;
                if (graph != null && rooms != null)
                {
                    for (int i = 0; i < rooms.Count; i++)
                    {
                        RoomZone r = rooms[i];
                        hash = hash * 31 + (r != null ? r.GetHashCode() : 0);
                        if (r != null)
                            hash = hash * 31 + graph.GetNeighbors(r).Count;
                    }
                }

                PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>();
                hash = hash * 31 + (tracker != null && tracker.CurrentRoom != null ? tracker.CurrentRoom.GetHashCode() : 0);
                hash = hash * 31 + (selectedExpandedRoom != null ? selectedExpandedRoom.GetHashCode() : 0);
                hash = hash * 31 + (RoomEventManager.Instance != null ? RoomEventManager.Instance.CompletedEventsCount : 0);

                MonsterStats[] monsters = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude);
                for (int i = 0; i < monsters.Length; i++)
                {
                    MonsterStats m = monsters[i];
                    if (m == null || m.Health <= 0) continue;
                    hash = hash * 31 + (int)m.Type;
                    hash = hash * 31 + (m.CurrentRoom != null ? m.CurrentRoom.GetHashCode() : 0);
                }

                var dropped = ItemPickup.ActiveDroppedItems;
                hash = hash * 31 + dropped.Count;
                for (int i = 0; i < dropped.Count; i++)
                {
                    if (dropped[i] != null && dropped[i].DroppedInRoom != null)
                        hash = hash * 31 + dropped[i].DroppedInRoom.GetHashCode();
                }

                bool hasPin = ScenarioManager.Instance != null && ScenarioManager.Instance.HasManiacTrapPin;
                hash = hash * 31 + (hasPin ? 1 : 0);
                if (ScenarioManager.Instance != null && ScenarioManager.Instance.ManiacTrapPinRoom != null)
                    hash = hash * 31 + ScenarioManager.Instance.ManiacTrapPinRoom.GetHashCode();

                return hash;
            }
        }

        private void RenderGraphIntoContainer(
            MansionGraph graph,
            IReadOnlyList<RoomZone> rooms,
            RectTransform container,
            List<GameObject> spawnedList,
            bool interactive)
        {
            for (int i = 0; i < spawnedList.Count; i++)
            {
                if (spawnedList[i] != null)
                {
                    if (Application.isPlaying) Destroy(spawnedList[i]);
                    else DestroyImmediate(spawnedList[i]);
                }
            }
            spawnedList.Clear();

            if (container == null || rooms == null || rooms.Count == 0)
                return;

            // 1. Compute exact grid coordinates (14x14m spacing) relative to first room / origin
            Dictionary<RoomZone, Vector2Int> gridCoords = new Dictionary<RoomZone, Vector2Int>();
            Vector2 origin = rooms[0].GetCenterPosition();
            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;

            foreach (RoomZone r in rooms)
            {
                if (r == null) continue;
                Vector2 offset = r.GetCenterPosition() - origin;
                int gx = Mathf.RoundToInt(offset.x / RoomGridSpacing);
                int gy = Mathf.RoundToInt(offset.y / RoomGridSpacing);
                gridCoords[r] = new Vector2Int(gx, gy);
                if (gx < minX) minX = gx;
                if (gx > maxX) maxX = gx;
                if (gy < minY) minY = gy;
                if (gy > maxY) maxY = gy;
            }

            int spanX = Mathf.Max(1, maxX - minX + 1);
            int spanY = Mathf.Max(1, maxY - minY + 1);
            float pad = interactive ? 26f : 14f;
            float availW = Mathf.Max(40f, container.sizeDelta.x - pad * 2f);
            float availH = Mathf.Max(40f, container.sizeDelta.y - pad * 2f);
            float maxCell = interactive ? 64f : 32f;
            float step = Mathf.Min(maxCell, Mathf.Min(availW / spanX, availH / spanY));
            float blockSize = step * 0.78f;

            float centerGridX = (minX + maxX) * 0.5f;
            float centerGridY = (minY + maxY) * 0.5f;

            Vector2 GridToLocal(Vector2Int g) => new Vector2((g.x - centerGridX) * step, (g.y - centerGridY) * step);

            // 2. Draw door connector corridors between adjacent rooms in MansionGraph
            if (graph != null)
            {
                Dictionary<RoomZone, int> roomIndices = new Dictionary<RoomZone, int>();
                for (int idx = 0; idx < rooms.Count; idx++)
                {
                    if (rooms[idx] != null && !roomIndices.ContainsKey(rooms[idx]))
                        roomIndices[rooms[idx]] = idx;
                }

                HashSet<long> drawnPairs = new HashSet<long>();
                foreach (RoomZone a in rooms)
                {
                    if (a == null || !gridCoords.TryGetValue(a, out Vector2Int ga) || !roomIndices.TryGetValue(a, out int idA)) continue;
                    foreach (RoomZone b in graph.GetNeighbors(a))
                    {
                        if (b == null || !gridCoords.TryGetValue(b, out Vector2Int gb) || !roomIndices.TryGetValue(b, out int idB)) continue;
                        long key = idA < idB ? (((long)idA << 32) | (uint)idB) : (((long)idB << 32) | (uint)idA);
                        if (!drawnPairs.Add(key)) continue;

                        Vector2 pa = GridToLocal(ga);
                        Vector2 pb = GridToLocal(gb);
                        Vector2 mid = (pa + pb) * 0.5f;
                        Vector2 diff = pb - pa;
                        float len = diff.magnitude;
                        float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;

                        GameObject link = new GameObject("DoorLink");
                        link.transform.SetParent(container, false);
                        RectTransform lRt = link.AddComponent<RectTransform>();
                        lRt.anchorMin = new Vector2(0.5f, 0.5f);
                        lRt.anchorMax = new Vector2(0.5f, 0.5f);
                        lRt.anchoredPosition = mid;
                        lRt.sizeDelta = new Vector2(len, interactive ? 8f : 4f);
                        lRt.localRotation = Quaternion.Euler(0f, 0f, angle);
                        Image lImg = link.AddComponent<Image>();
                        lImg.color = new Color(0.82f, 0.84f, 0.90f, 0.72f);
                        lImg.raycastTarget = false;
                        spawnedList.Add(link);
                    }
                }
            }

            // 3. Draw 11-Color Room Blocks
            PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>();
            RoomZone playerRoom = tracker != null ? tracker.CurrentRoom : null;

            foreach (RoomZone r in rooms)
            {
                if (r == null || !gridCoords.TryGetValue(r, out Vector2Int g)) continue;
                Vector2 pos = GridToLocal(g);
                Color roomColor = VietnameseLocalization.GetRoomMinimapColor(r.roomName);

                GameObject node = new GameObject($"RoomBlock_{r.roomName}");
                node.transform.SetParent(container, false);
                RectTransform nRt = node.AddComponent<RectTransform>();
                nRt.anchorMin = new Vector2(0.5f, 0.5f);
                nRt.anchorMax = new Vector2(0.5f, 0.5f);
                nRt.anchoredPosition = pos;
                nRt.sizeDelta = new Vector2(blockSize, blockSize);

                bool isSelected = interactive && selectedExpandedRoom == r;
                bool isCurrentPlayerRoom = playerRoom == r;

                // Crisp dark / highlight outline
                Image border = node.AddComponent<Image>();
                border.color = isSelected
                    ? Color.white
                    : (isCurrentPlayerRoom ? new Color(0.75f, 1.0f, 0.55f, 1f) : new Color(0.08f, 0.08f, 0.12f, 1f));
                border.raycastTarget = interactive;

                // Inner colored room fill
                GameObject fillObj = new GameObject("Fill");
                fillObj.transform.SetParent(node.transform, false);
                RectTransform fRt = fillObj.AddComponent<RectTransform>();
                fRt.anchorMin = Vector2.zero;
                fRt.anchorMax = Vector2.one;
                float inset = interactive ? 3f : 2f;
                fRt.offsetMin = new Vector2(inset, inset);
                fRt.offsetMax = new Vector2(-inset, -inset);
                Image fillImg = fillObj.AddComponent<Image>();
                fillImg.color = roomColor;
                fillImg.raycastTarget = false;

                if (interactive)
                {
                    RoomZone captured = r;
                    Button btn = node.AddComponent<Button>();
                    btn.transition = Selectable.Transition.ColorTint;
                    btn.onClick.AddListener(() => SelectRoomOnExpandedMap(captured));
                }

                spawnedList.Add(node);
            }

            // 4. Draw Entity Dots: Player (lime green #8CFF2E), Boss (red #FF2438), Minions (smaller orange #FF9F2E)
            float dotSize = interactive ? 14f : 8f;
            float minionDotSize = interactive ? 10f : 6f;

            if (playerRoom != null && gridCoords.TryGetValue(playerRoom, out Vector2Int pg))
            {
                SpawnEntityDot(container, spawnedList, "PlayerDot", GridToLocal(pg) + new Vector2(-dotSize * 0.35f, 0f), dotSize, PlayerDotColor);
            }

            MonsterStats[] monsters = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude);
            int minionIndex = 0;
            foreach (MonsterStats m in monsters)
            {
                if (m == null || m.Health <= 0 || m.CurrentRoom == null) continue;
                if (!gridCoords.TryGetValue(m.CurrentRoom, out Vector2Int mg)) continue;

                if (m.Type == MonsterType.Maniac || m.Type == MonsterType.Ghost)
                {
                    SpawnEntityDot(container, spawnedList, "BossDot", GridToLocal(mg) + new Vector2(dotSize * 0.35f, 0f), dotSize, BossDotColor);
                }
                else
                {
                    Vector2 mOffset = new Vector2(minionIndex == 0 ? -minionDotSize * 0.5f : minionDotSize * 0.5f, -minionDotSize * 0.65f);
                    SpawnEntityDot(container, spawnedList, $"MinionDot_{minionIndex}", GridToLocal(mg) + mOffset, minionDotSize, MinionDotColor);
                    minionIndex++;
                }
            }

            // 5. Pulsing golden markers with white outline for Dropped Items & active Maniac Trap Locking Pin!
            float goldMarkerSize = interactive ? 15f : 10f;
            var droppedList = ItemPickup.ActiveDroppedItems;
            for (int i = 0; i < droppedList.Count; i++)
            {
                ItemPickup dp = droppedList[i];
                if (dp == null || dp.IsCollected || dp.DroppedInRoom == null) continue;
                if (!gridCoords.TryGetValue(dp.DroppedInRoom, out Vector2Int dg)) continue;

                Vector2 dPos = GridToLocal(dg) + new Vector2(0f, goldMarkerSize * 0.65f);
                RectTransform markerRt = SpawnGoldBorderedMarker(container, spawnedList, $"DroppedItemDot_{i}", dPos, goldMarkerSize, DroppedItemDotColor);
                pulsingDroppedMarkers.Add(markerRt);
                if (!interactive) RenderedDroppedItemMarkerCount++;
            }

            if (ScenarioManager.Instance != null &&
                ScenarioManager.Instance.HauntTriggered &&
                ScenarioManager.Instance.ActiveScenario == ScenarioType.Maniac &&
                !ScenarioManager.Instance.HasManiacTrapPin &&
                ScenarioManager.Instance.ManiacTrapPinRoom != null &&
                gridCoords.TryGetValue(ScenarioManager.Instance.ManiacTrapPinRoom, out Vector2Int pinG))
            {
                Vector2 pPos = GridToLocal(pinG) + new Vector2(0f, -goldMarkerSize * 0.65f);
                RectTransform pinRt = SpawnGoldBorderedMarker(container, spawnedList, "TrapPinDot", pPos, goldMarkerSize, DroppedItemDotColor);
                pulsingDroppedMarkers.Add(pinRt);
            }
        }

        private static RectTransform SpawnGoldBorderedMarker(
            RectTransform container,
            List<GameObject> spawnedList,
            string name,
            Vector2 pos,
            float size,
            Color innerColor)
        {
            GameObject outer = new GameObject(name);
            outer.transform.SetParent(container, false);
            RectTransform rt = outer.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size + 3f, size + 3f);

            Image borderImg = outer.AddComponent<Image>();
            borderImg.sprite = PixelArtUIGenerator.GetCircleDotSprite();
            borderImg.color = Color.white;
            borderImg.raycastTarget = false;

            GameObject inner = new GameObject("GoldCore");
            inner.transform.SetParent(outer.transform, false);
            RectTransform inRt = inner.AddComponent<RectTransform>();
            inRt.anchorMin = new Vector2(0.5f, 0.5f);
            inRt.anchorMax = new Vector2(0.5f, 0.5f);
            inRt.sizeDelta = new Vector2(size - 1f, size - 1f);
            Image inImg = inner.AddComponent<Image>();
            inImg.sprite = PixelArtUIGenerator.GetCircleDotSprite();
            inImg.color = innerColor;
            inImg.raycastTarget = false;

            spawnedList.Add(outer);
            return rt;
        }

        private static void SpawnEntityDot(
            RectTransform container,
            List<GameObject> spawnedList,
            string name,
            Vector2 pos,
            float size,
            Color color)
        {
            GameObject dot = new GameObject(name);
            dot.transform.SetParent(container, false);
            RectTransform rt = dot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);

            Image img = dot.AddComponent<Image>();
            img.sprite = PixelArtUIGenerator.GetCircleDotSprite();
            img.color = color;
            img.raycastTarget = false;
            spawnedList.Add(dot);
        }

        private static TMP_Text CreateText(
            Transform parent, string name, TMP_FontAsset font, float size,
            TextAlignmentOptions align, Color color, Vector2 pos, Vector2 sizeDelta)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        private static Color ParseHex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }
    }
}
