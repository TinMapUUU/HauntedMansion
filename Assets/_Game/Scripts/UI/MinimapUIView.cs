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
    // Minimap tương tác 11 màu dạng khối:
    // - Bản đồ thu gọn gắn ở góc trên bên phải (260x270, không che lấp HUDPanel & BannerPanel tỉ lệ 4:3).
    // - Bản đồ phóng to (960x680) kèm nhãn tiếng Việt rõ ràng hơn.
    // - Các chấm thực thể thời gian thực: Người chơi = xanh lá chanh (#8CFF2E), Boss = đỏ (#FF2438), Tay Sai = cam (#FF9F2E),
    //   Vật phẩm rơi / Chốt Khóa Bẫy = chấm vàng nhấp nháy có viền trắng sắc nét (#FFD43B).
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
        private Button compactExpandButton; // Nút bấm phủ toàn khung minimap thu gọn để mở bản đồ phóng to.

        // Các thành phần UI cho lớp phủ modal bản đồ phóng to tương tác.
        private GameObject expandedOverlay; // Nền phủ toàn màn hình chứa hộp thoại bản đồ lớn.
        private RectTransform expandedMapContainer; // Vùng vẽ các ô phòng, hành lang nối và chấm thực thể phóng to.
        private TMP_Text selectedRoomInfoText; // Thanh chữ ở đáy hiển thị tên, loại và trạng thái phòng đang chọn.
        private Button closeExpandedButton; // Nút đóng bản đồ phóng to.

        private readonly List<GameObject> compactSpawnedNodes = new List<GameObject>(); // Danh sách các node UI đã sinh trong minimap nhỏ để dọn trước khi vẽ lại.
        private readonly List<GameObject> expandedSpawnedNodes = new List<GameObject>(); // Danh sách các node UI đã sinh trong minimap lớn để dọn trước khi vẽ lại.
        private readonly List<RectTransform> pulsingDroppedMarkers = new List<RectTransform>(); // Danh sách các chấm vàng đồ rơi/chốt bẫy cần tạo hiệu ứng phóng thu theo nhịp.

        private RoomZone selectedExpandedRoom; // Phòng hiện đang được người chơi bấm chọn trên bản đồ lớn.
        private bool isExpanded = false; // Cờ đánh dấu bản đồ lớn hiện có đang mở hay không.
        private float liveRefreshTimer = 0f; // Bộ đếm thời gian làm mới minimap tự động mỗi 0.25 giây.
        private int openedFrame = -1; // Lưu frame mở bản đồ lớn để tránh nhấn M/Esc đóng ngay trong cùng frame vừa mở.
        private int lastRenderSignature = int.MinValue; // Chữ ký băm trạng thái lần vẽ gần nhất nhằm bỏ qua vẽ lại khi không có thay đổi.
        private bool lastRenderedExpanded = false; // Lưu trạng thái mở rộng ở lần vẽ trước để nhận biết khi vừa bật/tắt bản đồ lớn.

        public bool IsCompactVisible => compactRoot != null && compactRoot.activeSelf; // Cho biết khung minimap nhỏ đang hiển thị hay không.
        public bool IsExpanded => isExpanded && expandedOverlay != null && expandedOverlay.activeSelf; // Cho biết bản đồ lớn có thực sự đang mở không.
        public string SelectedRoomInfoText => selectedRoomInfoText != null ? selectedRoomInfoText.text : ""; // Đọc dòng mô tả phòng đang được chọn.
        public int RenderedCompactRoomCount { get; private set; } // Số lượng phòng vừa vẽ trên bản đồ thu gọn (dùng kiểm thử/giám sát).
        public int RenderedDroppedItemMarkerCount { get; private set; } // Số chấm vật phẩm rơi vừa vẽ trên bản đồ thu gọn.
        public RectTransform CompactRectTransform => compactRoot != null ? compactRoot.GetComponent<RectTransform>() : null; // Trả về RectTransform của minimap nhỏ.

        // Khởi tạo toàn bộ cấu trúc UI cho cả bản đồ thu gọn góc phải lẫn lớp phủ bản đồ phóng to.
        public void Initialize(Transform canvasParent, TMP_FontAsset font)
        {
            // Tránh khởi tạo trùng lặp nếu compactRoot đã tồn tại
            if (compactRoot != null)
                return;

            // Chọn font chữ truyền vào hoặc dự phòng font mặc định của TextMeshPro
            activeFont = font != null ? font : TMP_Settings.defaultFontAsset;

            // --- 1. Minimap thu gọn ở góc trên bên phải (260x270 — tránh hoàn toàn BannerPanel tỉ lệ 4:3!) ---
            compactRoot = new GameObject("Minimap_CompactPanel");
            compactRoot.transform.SetParent(canvasParent, false);
            RectTransform cRt = compactRoot.AddComponent<RectTransform>();
            cRt.anchorMin = new Vector2(1f, 1f);
            cRt.anchorMax = new Vector2(1f, 1f);
            cRt.pivot = new Vector2(1f, 1f);
            cRt.anchoredPosition = new Vector2(-16f, -16f);
            cRt.sizeDelta = new Vector2(260f, 270f);

            // Tạo nền tối bán trong suốt và gắn nút bấm không đổi màu khi hover để click mở rộng
            Image cFrame = compactRoot.AddComponent<Image>();
            cFrame.color = new Color(0.05f, 0.05f, 0.10f, 0.90f);

            compactExpandButton = compactRoot.AddComponent<Button>();
            compactExpandButton.transition = Selectable.Transition.None;
            compactExpandButton.onClick.AddListener(OpenExpanded);

            // Tạo dòng tiêu đề hiển thị phím tắt [M] và số lượng phòng đã mở
            compactHeaderText = CreateText(compactRoot.transform, "Header", activeFont, 21, TextAlignmentOptions.Center,
                new Color(0.95f, 0.86f, 0.56f), new Vector2(0f, 118f), new Vector2(248f, 28f));
            compactHeaderText.text = "BẢN ĐỒ [M] (1/11)";

            // Tạo vùng chứa MapArea màu tối bên trong khung nhỏ và tắt raycastTarget để click xuyên vào nút mở rộng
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

            // --- 2. Lớp phủ bản đồ phóng to tương tác (960x680) ---
            expandedOverlay = new GameObject("Minimap_ExpandedOverlay");
            expandedOverlay.transform.SetParent(canvasParent, false);
            RectTransform ovRt = expandedOverlay.AddComponent<RectTransform>();
            ovRt.anchorMin = Vector2.zero;
            ovRt.anchorMax = Vector2.one;
            ovRt.offsetMin = Vector2.zero;
            ovRt.offsetMax = Vector2.zero;
            expandedOverlay.AddComponent<Image>().color = new Color(0.02f, 0.02f, 0.05f, 0.84f);

            // Tạo khung thẻ chính ở chính giữa màn hình
            GameObject card = new GameObject("ExpandedCard");
            card.transform.SetParent(expandedOverlay.transform, false);
            RectTransform cardRt = card.AddComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(960f, 680f);
            card.AddComponent<Image>().color = new Color(0.07f, 0.07f, 0.13f, 0.97f);

            // Dòng tiêu đề hướng dẫn người chơi nhấn vào ô phòng
            CreateText(card.transform, "ExpandedTitle", activeFont, 32, TextAlignmentOptions.Left,
                new Color(0.96f, 0.84f, 0.45f), new Vector2(-120f, 304f), new Vector2(660f, 42f))
                .text = "BẢN ĐỒ DINH THỰ (CLICK Ô PHÒNG ĐỂ XEM TÊN)";

            // Chú thích màu sắc cho từng loại chấm thực thể trên bản đồ
            CreateText(card.transform, "EntityLegend", activeFont, 22, TextAlignmentOptions.Left,
                new Color(0.86f, 0.90f, 0.96f), new Vector2(-100f, 266f), new Vector2(700f, 30f))
                .text = "<color=#8CFF2E>•</color> Bạn   <color=#FF2438>•</color> Boss   <color=#FF9F2E>•</color> Tay Sai   <color=#FFD43B>•</color> Đồ Rơi / Chốt Bẫy";

            // Nút đóng bản đồ phóng to ở góc trên phải khung thẻ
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

            // Vùng chứa vẽ đồ thị bản đồ phòng kích thước 900x480
            GameObject eArea = new GameObject("ExpandedMapArea");
            eArea.transform.SetParent(card.transform, false);
            expandedMapContainer = eArea.AddComponent<RectTransform>();
            expandedMapContainer.anchorMin = new Vector2(0.5f, 0.5f);
            expandedMapContainer.anchorMax = new Vector2(0.5f, 0.5f);
            expandedMapContainer.anchoredPosition = new Vector2(0f, -6f);
            expandedMapContainer.sizeDelta = new Vector2(900f, 480f);
            eArea.AddComponent<Image>().color = new Color(0.03f, 0.03f, 0.07f, 0.96f);

            // Thanh hiển thị thông tin phòng đang chọn nằm ở phía dưới bản đồ
            GameObject infoBg = new GameObject("SelectedRoomInfoBar");
            infoBg.transform.SetParent(card.transform, false);
            RectTransform infoRt = infoBg.AddComponent<RectTransform>();
            infoRt.anchorMin = new Vector2(0.5f, 0.5f);
            infoRt.anchorMax = new Vector2(0.5f, 0.5f);
            infoRt.anchoredPosition = new Vector2(0f, -290f);
            infoRt.sizeDelta = new Vector2(900f, 64f);
            infoBg.AddComponent<Image>().color = new Color(0.11f, 0.11f, 0.18f, 1f);

            // Ô văn bản tự động co cỡ chữ để luôn vừa khung thanh thông tin
            selectedRoomInfoText = CreateText(infoBg.transform, "SelectedInfoText", activeFont, 26, TextAlignmentOptions.Center,
                new Color(0.98f, 0.94f, 0.82f), Vector2.zero, new Vector2(876f, 56f));
            selectedRoomInfoText.enableAutoSizing = true;
            selectedRoomInfoText.fontSizeMin = 20;
            selectedRoomInfoText.fontSizeMax = 26;
            selectedRoomInfoText.text = "Nhấn vào bất kỳ ô màu phòng nào trên bản đồ để xem tên và trạng thái.";

            // Ẩn lớp phủ bản đồ lớn cho tới khi người chơi nhấn mở
            expandedOverlay.SetActive(false);
        }

        // Xử lý phím tắt M/Esc, tạo hiệu ứng đập nhịp cho chấm vàng và tự làm mới bản đồ mỗi 0.25 giây.
        private void Update()
        {
            // Bỏ qua nếu minimap chưa được khởi tạo
            if (compactRoot == null)
                return;

            // Xử lý phím tắt bàn phím để bật/tắt bản đồ phóng to
            if (Keyboard.current != null)
            {
                if (Keyboard.current.mKey.wasPressedThisFrame)
                {
                    // Nếu đang mở thì đóng lại (trừ đúng frame vừa mới mở)
                    if (isExpanded)
                    {
                        if (!Application.isPlaying || openedFrame != Time.frameCount)
                            CloseExpanded();
                    }
                    // Nếu đang đóng thì chỉ cho mở khi không bị modal khác khóa phím và game chưa kết thúc
                    else if (!ModalInputLock.IsInputBlocked &&
                             (GameManager.Instance == null ||
                              (GameManager.Instance.CurrentPhase != GamePhase.GameOver &&
                               GameManager.Instance.CurrentPhase != GamePhase.Victory)))
                    {
                        OpenExpanded();
                    }
                }
                // Cho phép đóng bản đồ lớn bằng phím Esc và đánh dấu Esc đã được tiêu thụ trong frame này
                else if (isExpanded && Keyboard.current.escapeKey.wasPressedThisFrame &&
                         (!Application.isPlaying || openedFrame != Time.frameCount))
                {
                    ModalInputLock.MarkEscapeConsumedThisFrame();
                    CloseExpanded();
                }
            }

            // Tạo hiệu ứng phập phồng (scale 1.0 -> 1.28) cho các chấm vàng vật phẩm rơi / chốt khóa bẫy
            if (pulsingDroppedMarkers.Count > 0 && Application.isPlaying)
            {
                float pulseScale = 1.0f + 0.28f * (0.5f + 0.5f * Mathf.Sin(Time.unscaledTime * 6.0f));
                // Duyệt ngược để xóa an toàn các RectTransform đã bị hủy khỏi danh sách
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

            // Cứ mỗi 0.25s kiểm tra chữ ký trạng thái để cập nhật vị trí thực thể trên minimap khi có thay đổi
            liveRefreshTimer += Time.unscaledDeltaTime;
            if (liveRefreshTimer >= 0.25f)
            {
                liveRefreshTimer = 0f;
                RefreshMinimap(graphOverride: null, forceRebuild: false);
            }
        }

        // Mở bản đồ lớn tương tác, chiếm khóa modal input và ép vẽ lại toàn bộ.
        public void OpenExpanded()
        {
            if (expandedOverlay == null)
                return;

            // Không mở chồng nếu đang có modal khác chiếm quyền nhập liệu
            if (ModalInputLock.IsOtherModalOpen(ModalInputLock.ExpandedMinimap))
                return;

            // Đánh dấu mở, lưu frame hiện tại, đưa overlay lên lớp trên cùng và khóa phím gameplay
            isExpanded = true;
            openedFrame = Time.frameCount;
            expandedOverlay.SetActive(true);
            expandedOverlay.transform.SetAsLastSibling();
            ModalInputLock.Acquire(ModalInputLock.ExpandedMinimap);
            // Vẽ lại cả bản đồ lớn với dữ liệu mới nhất
            RefreshMinimap(graphOverride: null, forceRebuild: true);
        }

        // Đóng bản đồ lớn tương tác và giải phóng khóa nhập liệu modal.
        public void CloseExpanded()
        {
            isExpanded = false; // Cập nhật trạng thái đóng
            if (expandedOverlay != null)
                expandedOverlay.SetActive(false); // Ẩn lớp phủ UI
            ModalInputLock.Release(ModalInputLock.ExpandedMinimap); // Trả lại quyền điều khiển cho gameplay
        }

        // Chọn một phòng trên bản đồ lớn để hiển thị tên tiếng Việt, loại phòng và trạng thái sự kiện ở thanh đáy.
        public void SelectRoomOnExpandedMap(RoomZone room)
        {
            selectedExpandedRoom = room; // Ghi nhớ phòng đang chọn để tô viền trắng khi vẽ lại
            if (selectedRoomInfoText == null || room == null)
                return;

            // Chuyển tên và loại phòng sang chuỗi hiển thị tiếng Việt
            string vnName = VietnameseLocalization.GetRoomDisplayName(room.roomName);
            string typeLabel = VietnameseLocalization.GetRoomTypeLabel(room.roomType);
            string statusNote;

            // Xác định ghi chú trạng thái tùy theo loại phòng (sự kiện, vật phẩm hay an toàn)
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

            // Gắn chuỗi tổng hợp lên thanh thông tin và vẽ lại bản đồ lớn để làm nổi bật viền phòng vừa chọn
            selectedRoomInfoText.text = $"{vnName}  |  {typeLabel}  |  {statusNote}";
            if (isExpanded)
            {
                RefreshMinimap(graphOverride: null, forceRebuild: true);
            }
        }

        // Làm mới minimap thu gọn (và minimap phóng to nếu đang mở) khi trạng thái thay đổi hoặc bị ép vẽ lại.
        public void RefreshMinimap(MansionGraph graphOverride = null, bool forceRebuild = true)
        {
            if (compactRoot == null)
                return;

            // Ưu tiên đồ thị truyền vào (khi test), mặc định lấy MansionGraph.Instance
            MansionGraph graph = graphOverride != null ? graphOverride : MansionGraph.Instance;
            IReadOnlyList<RoomZone> rooms = graph != null ? graph.AllRooms : System.Array.Empty<RoomZone>();
            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            int maxRooms = rpm != null ? rpm.MaxTotalRooms : 11;

            // Tính chữ ký trạng thái để tránh hủy/tạo lại hàng chục node UI nếu mọi thứ không đổi
            int signature = ComputeStateSignature(graph, rooms);
            if (!forceRebuild && graphOverride == null && signature == lastRenderSignature && lastRenderedExpanded == isExpanded)
                return;

            lastRenderSignature = signature;
            lastRenderedExpanded = isExpanded;

            // Cập nhật số đếm phòng đã mở trên tiêu đề minimap nhỏ
            if (compactHeaderText != null)
                compactHeaderText.text = $"BẢN ĐỒ [M] ({rooms.Count}/{maxRooms})";

            // Đặt lại bộ đếm thống kê và xóa danh sách chấm nhấp nháy cũ
            RenderedCompactRoomCount = rooms.Count;
            RenderedDroppedItemMarkerCount = 0;
            pulsingDroppedMarkers.Clear();

            // Vẽ lại bản đồ thu gọn; nếu bản đồ phóng to đang mở thì vẽ luôn bản tương tác
            RenderGraphIntoContainer(graph, rooms, compactMapContainer, compactSpawnedNodes, interactive: false);
            if (isExpanded && expandedMapContainer != null)
            {
                RenderGraphIntoContainer(graph, rooms, expandedMapContainer, expandedSpawnedNodes, interactive: true);
            }
        }

        // Tính mã băm (hash) đại diện cho toàn bộ trạng thái phòng, kết nối, người chơi, quái, đồ rơi và chốt bẫy.
        private int ComputeStateSignature(MansionGraph graph, IReadOnlyList<RoomZone> rooms)
        {
            // Cho phép tràn số int an toàn khi cộng dồn mã băm
            unchecked
            {
                int hash = 17;
                int roomCount = rooms != null ? rooms.Count : 0;
                hash = hash * 31 + roomCount;
                // Băm danh sách các phòng và số lượng phòng kề của từng phòng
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

                // Băm phòng hiện tại của người chơi, phòng đang chọn và số sự kiện phòng đã hoàn thành
                PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>();
                hash = hash * 31 + (tracker != null && tracker.CurrentRoom != null ? tracker.CurrentRoom.GetHashCode() : 0);
                hash = hash * 31 + (selectedExpandedRoom != null ? selectedExpandedRoom.GetHashCode() : 0);
                hash = hash * 31 + (RoomEventManager.Instance != null ? RoomEventManager.Instance.CompletedEventsCount : 0);

                // Băm loại và phòng hiện tại của từng quái vật còn sống
                MonsterStats[] monsters = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude);
                for (int i = 0; i < monsters.Length; i++)
                {
                    MonsterStats m = monsters[i];
                    if (m == null || m.Health <= 0) continue;
                    hash = hash * 31 + (int)m.Type;
                    hash = hash * 31 + (m.CurrentRoom != null ? m.CurrentRoom.GetHashCode() : 0);
                }

                // Băm số lượng và vị trí phòng của các vật phẩm đang rơi trên đất
                var dropped = ItemPickup.ActiveDroppedItems;
                hash = hash * 31 + dropped.Count;
                for (int i = 0; i < dropped.Count; i++)
                {
                    if (dropped[i] != null && dropped[i].DroppedInRoom != null)
                        hash = hash * 31 + dropped[i].DroppedInRoom.GetHashCode();
                }

                // Băm trạng thái đã nhặt hay chưa và phòng chứa Chốt Khóa Bẫy của Kẻ Sát Nhân
                bool hasPin = ScenarioManager.Instance != null && ScenarioManager.Instance.HasManiacTrapPin;
                hash = hash * 31 + (hasPin ? 1 : 0);
                if (ScenarioManager.Instance != null && ScenarioManager.Instance.ManiacTrapPinRoom != null)
                    hash = hash * 31 + ScenarioManager.Instance.ManiacTrapPinRoom.GetHashCode();

                return hash;
            }
        }

        // Xóa các node cũ và vẽ lại toàn bộ đường nối cửa, khối phòng 11 màu, chấm thực thể và điểm đánh dấu vàng vào container.
        private void RenderGraphIntoContainer(
            MansionGraph graph,
            IReadOnlyList<RoomZone> rooms,
            RectTransform container,
            List<GameObject> spawnedList,
            bool interactive)
        {
            // Hủy toàn bộ phần tử UI của lần vẽ trước
            for (int i = 0; i < spawnedList.Count; i++)
            {
                if (spawnedList[i] != null)
                {
                    if (Application.isPlaying) Destroy(spawnedList[i]);
                    else DestroyImmediate(spawnedList[i]);
                }
            }
            spawnedList.Clear();

            // Thoát sớm nếu thiếu khung chứa hoặc chưa có phòng nào
            if (container == null || rooms == null || rooms.Count == 0)
                return;

            // 1. Tính tọa độ lưới chính xác (bước lưới 14x14m) tương đối theo phòng đầu tiên làm gốc
            Dictionary<RoomZone, Vector2Int> gridCoords = new Dictionary<RoomZone, Vector2Int>();
            Vector2 origin = rooms[0].GetCenterPosition();
            int minX = int.MaxValue, maxX = int.MinValue, minY = int.MaxValue, maxY = int.MinValue;

            // Quy đổi từng tâm phòng từ mét sang tọa độ ô nguyên (gx, gy) và xác định biên lưới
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

            // Tính kích thước từng ô phòng vừa khít khung chứa (có chừa lề pad và giới hạn cỡ tối đa maxCell)
            int spanX = Mathf.Max(1, maxX - minX + 1);
            int spanY = Mathf.Max(1, maxY - minY + 1);
            float pad = interactive ? 26f : 14f;
            float availW = Mathf.Max(40f, container.sizeDelta.x - pad * 2f);
            float availH = Mathf.Max(40f, container.sizeDelta.y - pad * 2f);
            float maxCell = interactive ? 64f : 32f;
            float step = Mathf.Min(maxCell, Mathf.Min(availW / spanX, availH / spanY));
            float blockSize = step * 0.78f;

            // Tìm tâm của toàn bộ bản đồ trên lưới để căn giữa trong khung UI
            float centerGridX = (minX + maxX) * 0.5f;
            float centerGridY = (minY + maxY) * 0.5f;

            // Hàm cục bộ quy đổi tọa độ lưới nguyên sang tọa độ pixel UI bên trong container
            Vector2 GridToLocal(Vector2Int g) => new Vector2((g.x - centerGridX) * step, (g.y - centerGridY) * step);

            // 2. Vẽ các thanh nối hành lang/cửa giữa hai phòng kề nhau trong MansionGraph
            if (graph != null)
            {
                // Đánh chỉ số số nguyên cho từng phòng để tạo khóa cặp (long) duy nhất không trùng hướng A-B / B-A
                Dictionary<RoomZone, int> roomIndices = new Dictionary<RoomZone, int>();
                for (int idx = 0; idx < rooms.Count; idx++)
                {
                    if (rooms[idx] != null && !roomIndices.ContainsKey(rooms[idx]))
                        roomIndices[rooms[idx]] = idx;
                }

                HashSet<long> drawnPairs = new HashSet<long>(); // Tập hợp các cặp phòng đã vẽ đường nối
                foreach (RoomZone a in rooms)
                {
                    if (a == null || !gridCoords.TryGetValue(a, out Vector2Int ga) || !roomIndices.TryGetValue(a, out int idA)) continue;
                    foreach (RoomZone b in graph.GetNeighbors(a))
                    {
                        if (b == null || !gridCoords.TryGetValue(b, out Vector2Int gb) || !roomIndices.TryGetValue(b, out int idB)) continue;
                        // Ghép chỉ số nhỏ trước, lớn sau thành khóa 64-bit để mỗi cạnh chỉ vẽ đúng 1 lần
                        long key = idA < idB ? (((long)idA << 32) | (uint)idB) : (((long)idB << 32) | (uint)idA);
                        if (!drawnPairs.Add(key)) continue;

                        // Tính trung điểm, độ dài và góc nghiêng của thanh nối giữa hai phòng
                        Vector2 pa = GridToLocal(ga);
                        Vector2 pb = GridToLocal(gb);
                        Vector2 mid = (pa + pb) * 0.5f;
                        Vector2 diff = pb - pa;
                        float len = diff.magnitude;
                        float angle = Mathf.Atan2(diff.y, diff.x) * Mathf.Rad2Deg;

                        // Sinh đối tượng UI DoorLink nối hai phòng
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

            // 3. Vẽ các khối phòng theo bảng 11 màu đặc trưng
            PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>();
            RoomZone playerRoom = tracker != null ? tracker.CurrentRoom : null;

            foreach (RoomZone r in rooms)
            {
                if (r == null || !gridCoords.TryGetValue(r, out Vector2Int g)) continue;
                Vector2 pos = GridToLocal(g);
                Color roomColor = VietnameseLocalization.GetRoomMinimapColor(r.roomName);

                // Tạo ô nền ngoài đóng vai trò viền khung phòng
                GameObject node = new GameObject($"RoomBlock_{r.roomName}");
                node.transform.SetParent(container, false);
                RectTransform nRt = node.AddComponent<RectTransform>();
                nRt.anchorMin = new Vector2(0.5f, 0.5f);
                nRt.anchorMax = new Vector2(0.5f, 0.5f);
                nRt.anchoredPosition = pos;
                nRt.sizeDelta = new Vector2(blockSize, blockSize);

                bool isSelected = interactive && selectedExpandedRoom == r;
                bool isCurrentPlayerRoom = playerRoom == r;

                // Viền tối mặc định; viền sáng xanh lá cho phòng người chơi đang đứng; viền trắng khi đang được chọn
                Image border = node.AddComponent<Image>();
                border.color = isSelected
                    ? Color.white
                    : (isCurrentPlayerRoom ? new Color(0.75f, 1.0f, 0.55f, 1f) : new Color(0.08f, 0.08f, 0.12f, 1f));
                border.raycastTarget = interactive;

                // Lớp màu bên trong thể hiện màu nhận diện của từng loại phòng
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

                // Nếu là bản đồ phóng to thì gắn nút để click vào từng ô phòng xem chi tiết
                if (interactive)
                {
                    RoomZone captured = r; // Chụp biến cục bộ tránh lỗi closure trong vòng lặp
                    Button btn = node.AddComponent<Button>();
                    btn.transition = Selectable.Transition.ColorTint;
                    btn.onClick.AddListener(() => SelectRoomOnExpandedMap(captured));
                }

                spawnedList.Add(node);
            }

            // 4. Vẽ các chấm thực thể: Người chơi (xanh lá #8CFF2E), Boss (đỏ #FF2438), Tay Sai (cam nhỏ #FF9F2E)
            float dotSize = interactive ? 14f : 8f;
            float minionDotSize = interactive ? 10f : 6f;

            // Vẽ chấm người chơi lệch nhẹ sang trái để không đè khít lên chấm Boss nếu chung phòng
            if (playerRoom != null && gridCoords.TryGetValue(playerRoom, out Vector2Int pg))
            {
                SpawnEntityDot(container, spawnedList, "PlayerDot", GridToLocal(pg) + new Vector2(-dotSize * 0.35f, 0f), dotSize, PlayerDotColor);
            }

            // Quét toàn bộ quái vật đang sống và vẽ chấm đỏ cho Boss, chấm cam cho Tay Sai
            MonsterStats[] monsters = FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude);
            int minionIndex = 0;
            foreach (MonsterStats m in monsters)
            {
                if (m == null || m.Health <= 0 || m.CurrentRoom == null) continue;
                if (!gridCoords.TryGetValue(m.CurrentRoom, out Vector2Int mg)) continue;

                // Boss (Maniac/Ghost) được vẽ chấm lớn màu đỏ lệch nhẹ sang phải
                if (m.Type == MonsterType.Maniac || m.Type == MonsterType.Ghost)
                {
                    SpawnEntityDot(container, spawnedList, "BossDot", GridToLocal(mg) + new Vector2(dotSize * 0.35f, 0f), dotSize, BossDotColor);
                }
                // Các tay sai còn lại được vẽ chấm cam nhỏ hơn xếp ở phần dưới của ô phòng
                else
                {
                    Vector2 mOffset = new Vector2(minionIndex == 0 ? -minionDotSize * 0.5f : minionDotSize * 0.5f, -minionDotSize * 0.65f);
                    SpawnEntityDot(container, spawnedList, $"MinionDot_{minionIndex}", GridToLocal(mg) + mOffset, minionDotSize, MinionDotColor);
                    minionIndex++;
                }
            }

            // 5. Vẽ chấm vàng viền trắng nhấp nháy cho vật phẩm bị rơi & Chốt Khóa Mồi Bẫy đang hiện trên bản đồ!
            float goldMarkerSize = interactive ? 15f : 10f;
            var droppedList = ItemPickup.ActiveDroppedItems;
            for (int i = 0; i < droppedList.Count; i++)
            {
                ItemPickup dp = droppedList[i];
                if (dp == null || dp.IsCollected || dp.DroppedInRoom == null) continue;
                if (!gridCoords.TryGetValue(dp.DroppedInRoom, out Vector2Int dg)) continue;

                // Đặt chấm đồ rơi ở cạnh trên ô phòng và đưa vào danh sách nhấp nháy
                Vector2 dPos = GridToLocal(dg) + new Vector2(0f, goldMarkerSize * 0.65f);
                RectTransform markerRt = SpawnGoldBorderedMarker(container, spawnedList, $"DroppedItemDot_{i}", dPos, goldMarkerSize, DroppedItemDotColor);
                pulsingDroppedMarkers.Add(markerRt);
                if (!interactive) RenderedDroppedItemMarkerCount++;
            }

            // Nếu đang ở kịch bản Kẻ Sát Nhân và người chơi chưa nhặt Chốt Khóa Bẫy thì đánh dấu phòng chứa chốt
            if (ScenarioManager.Instance != null &&
                ScenarioManager.Instance.HauntTriggered &&
                ScenarioManager.Instance.ActiveScenario == ScenarioType.Maniac &&
                !ScenarioManager.Instance.HasManiacTrapPin &&
                ScenarioManager.Instance.ManiacTrapPinRoom != null &&
                gridCoords.TryGetValue(ScenarioManager.Instance.ManiacTrapPinRoom, out Vector2Int pinG))
            {
                // Đặt chấm chốt bẫy ở cạnh dưới ô phòng và thêm vào danh sách hiệu ứng nhấp nháy
                Vector2 pPos = GridToLocal(pinG) + new Vector2(0f, -goldMarkerSize * 0.65f);
                RectTransform pinRt = SpawnGoldBorderedMarker(container, spawnedList, "TrapPinDot", pPos, goldMarkerSize, DroppedItemDotColor);
                pulsingDroppedMarkers.Add(pinRt);
            }
        }

        // Tạo một dấu tròn viền trắng lõi vàng nổi bật để đánh dấu vật phẩm rơi hoặc Chốt Khóa Mồi Bẫy.
        private static RectTransform SpawnGoldBorderedMarker(
            RectTransform container,
            List<GameObject> spawnedList,
            string name,
            Vector2 pos,
            float size,
            Color innerColor)
        {
            // Tạo vòng ngoài màu trắng lớn hơn lõi 4px làm viền tương phản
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

            // Tạo lõi màu vàng nằm đồng tâm phía trong vòng trắng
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

            // Ghi vào danh sách node để dọn sau này và trả về RectTransform để diễn hoạt co giãn
            spawnedList.Add(outer);
            return rt;
        }

        // Sinh một chấm tròn đơn sắc biểu diễn vị trí người chơi, Boss hoặc Tay Sai trên minimap.
        private static void SpawnEntityDot(
            RectTransform container,
            List<GameObject> spawnedList,
            string name,
            Vector2 pos,
            float size,
            Color color)
        {
            // Tạo GameObject chấm tròn căn tâm container ở tọa độ pos
            GameObject dot = new GameObject(name);
            dot.transform.SetParent(container, false);
            RectTransform rt = dot.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = new Vector2(size, size);

            // Gắn sprite hình tròn, tô màu và tắt raycast để không chắn thao tác nhấn chọn phòng
            Image img = dot.AddComponent<Image>();
            img.sprite = PixelArtUIGenerator.GetCircleDotSprite();
            img.color = color;
            img.raycastTarget = false;
            spawnedList.Add(dot);
        }

        // Hàm tiện ích tạo nhanh một đối tượng TextMeshProUGUI căn giữa anchor với cấu hình sẵn.
        private static TMP_Text CreateText(
            Transform parent, string name, TMP_FontAsset font, float size,
            TextAlignmentOptions align, Color color, Vector2 pos, Vector2 sizeDelta)
        {
            // Tạo GameObject UI và thiết lập RectTransform theo vị trí/kích thước truyền vào
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchorMin = new Vector2(0.5f, 0.5f);
            rt.anchorMax = new Vector2(0.5f, 0.5f);
            rt.anchoredPosition = pos;
            rt.sizeDelta = sizeDelta;
            // Gắn TextMeshProUGUI, áp dụng font/cỡ chữ/căn lề/màu và tắt raycastTarget
            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            if (font != null) tmp.font = font;
            tmp.fontSize = size;
            tmp.alignment = align;
            tmp.color = color;
            tmp.raycastTarget = false;
            return tmp;
        }

        // Chuyển mã màu hex (ví dụ "#FF2438") thành kiểu Color; trả về trắng nếu chuỗi không hợp lệ.
        private static Color ParseHex(string hex)
        {
            return ColorUtility.TryParseHtmlString(hex, out Color c) ? c : Color.white;
        }
    }
}
