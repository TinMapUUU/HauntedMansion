using System;
using System.Collections.Generic;
using UnityEngine;
using HauntedMansion.Core;
using HauntedMansion.UI;

namespace HauntedMansion.Items
{
    // Cấu trúc lưu ảnh chụp trạng thái kho đồ và số đạn để khôi phục về mốc Checkpoint
    [System.Serializable]
    public struct InventorySnapshot
    {
        // Bản sao danh sách các vật phẩm đang có tại thời điểm chụp
        public List<ItemData> items;
        // Số đạn súng hiện có tại thời điểm chụp
        public int currentAmmo;

        // Khởi tạo snapshot bằng cách sao chép danh sách vật phẩm và lưu số đạn hiện tại
        public InventorySnapshot(List<ItemData> items, int ammo)
        {
            // Tạo danh sách mới để tránh bị tham chiếu chung với danh sách gốc khi thay đổi về sau
            this.items = new List<ItemData>(items);
            // Lưu trữ số đạn hiện thời
            this.currentAmmo = ammo;
        }
    }

    // Quản lý kho đồ, trang bị khởi đầu, tính cộng dồn chỉ số, đánh rơi đồ và lưu/khôi phục snapshot
    public class InventoryManager : MonoBehaviour
    {
        // Singleton cho phép các hệ thống khác truy cập nhanh vào kho đồ hiện tại
        public static InventoryManager Instance { get; private set; }

        // Danh sách các vật phẩm khởi đầu sẽ được cấp lại mỗi khi reset ván chơi
        [SerializeField] private List<ItemData> startingItems = new List<ItemData>();

        // Danh sách vật phẩm thực tế người chơi đang mang trong túi
        private readonly List<ItemData> items = new List<ItemData>();
        // Tổng số đạn súng đang lưu trữ
        private int gunAmmo = 0;

        // Trả về danh sách chỉ đọc các vật phẩm trong túi để bên ngoài không tự sửa trực tiếp
        public IReadOnlyList<ItemData> Items => items;
        // Tổng số vật phẩm hiện đang có trong túi đồ
        public int ItemCount => items.Count;
        // Đếm số lượng vật phẩm phụ (không tính khẩu súng lục khởi đầu)
        public int NonStartingItemCount
        {
            get
            {
                // Khởi tạo bộ đếm vật phẩm phụ bằng 0
                int count = 0;
                // Duyệt qua toàn bộ danh sách vật phẩm trong túi
                for (int i = 0; i < items.Count; i++)
                {
                    // Tăng bộ đếm nếu vật phẩm hợp lệ và không phải trang bị khởi đầu
                    if (items[i] != null && !IsStartingItem(items[i]))
                        count++;
                }
                // Trả về tổng số vật phẩm phụ có thể bị đánh rơi
                return count;
            }
        }
        // Số đạn súng hiện có
        public int GunAmmo => gunAmmo;

        // Kiểm tra một vật phẩm có phải khẩu súng khởi đầu (không được làm rơi) hay không
        public static bool IsStartingItem(ItemData item)
        {
            // Khớp chính xác mã itemId "starting_revolver" không phân biệt hoa thường
            return item != null &&
                   !string.IsNullOrEmpty(item.itemId) &&
                   item.itemId.Equals("starting_revolver", StringComparison.OrdinalIgnoreCase);
        }

        public bool HasGun => items.Exists(i => i.itemType == ItemType.Gun); // Thuộc tính kiểm tra trong túi đồ hiện có món trang bị Súng hay không.
        public bool HasInfiniteAmmo => HasGun; // Chỉ cần người chơi có Súng thì mặc định được bắn không giới hạn đạn.
        public bool HasArmor => items.Exists(i => i.itemType == ItemType.Armor); // Kiểm tra xem người chơi có đang mang Giáp bảo vệ trong túi không.
        public bool HasShoes => items.Exists(i => i.itemType == ItemType.Shoes); // Kiểm tra xem người chơi có sở hữu Giày tăng tốc di chuyển không.

        public int ArmorReduction // Thuộc tính trả về mức giảm sát thương cao nhất từ Giáp đang có.
        {
            get // Hàm đọc giá trị tính toán mức giảm sát thương của giáp.
            {
                int best = 0; // Khởi tạo mức giảm sát thương tốt nhất ban đầu bằng 0.
                foreach (var item in items) // Duyệt qua toàn bộ các vật phẩm có trong túi đồ người chơi.
                {
                    if (item != null && item.itemType == ItemType.Armor && item.damageReduction > best) // Tìm vật phẩm loại Giáp hợp lệ có chỉ số giảm sát thương lớn hơn mức tốt nhất.
                    {
                        best = item.damageReduction; // Cập nhật lại mức giảm sát thương cao nhất tìm thấy từ chiếc giáp này.
                    }
                }
                // Trả về mức giảm sát thương lớn nhất tìm được
                return best;
            }
        }

        // Trả về số xúc xắc thưởng thêm cao nhất từ các khẩu súng đang giữ
        public int GunBonusDice
        {
            get
            {
                // Khởi tạo giá trị bonus tốt nhất bằng 0
                int best = 0;
                // Duyệt qua toàn bộ vật phẩm trong túi
                foreach (var item in items)
                {
                    // Chọn khẩu súng có lượng bonusDice lớn nhất (không cộng dồn nhiều súng)
                    if (item != null && item.itemType == ItemType.Gun && item.bonusDice > best)
                    {
                        best = item.bonusDice;
                    }
                }
                // Trả về số xúc xắc cộng thêm cao nhất
                return best;
            }
        }

        // Trả về điểm cộng tốc độ cao nhất từ các đôi giày đang có trong túi
        public int SpeedBonus
        {
            get
            {
                // Khởi tạo điểm tốc độ cộng thêm tốt nhất bằng 0
                int best = 0;
                // Duyệt qua từng vật phẩm trong túi
                foreach (var item in items)
                {
                    // Lấy đôi giày cho mức tăng tốc độ lớn nhất
                    if (item != null && item.itemType == ItemType.Shoes && item.speedBonus > best)
                    {
                        best = item.speedBonus;
                    }
                }
                // Trả về điểm cộng tốc độ lớn nhất
                return best;
            }
        }

        // Sự kiện phát ra mỗi khi danh sách vật phẩm thay đổi
        public event Action OnInventoryChanged;
        // Sự kiện phát ra mỗi khi số đạn thay đổi
        public event Action<int> OnAmmoChanged;
        // Sự kiện phát ra khi một vật phẩm bị đánh rơi sang một phòng cụ thể
        public event Action<ItemData, RoomZone> OnItemDroppedToRoom;

        // Cho phép gán thủ công Instance (hữu ích khi viết unit test)
        public static void SetInstance(InventoryManager instance)
        {
            Instance = instance;
        }

        // Thiết lập Singleton và khởi tạo kho đồ với trang bị mặc định ban đầu
        private void Awake()
        {
            // Nếu chưa có Instance thì đăng ký chính đối tượng này
            if (Instance == null)
            {
                Instance = this;
            }
            // Nếu đã tồn tại bản khác thì hủy object trùng để tránh xung đột
            else if (Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            // Làm sạch túi đồ và thêm các vật phẩm khởi đầu
            ResetInventory();
        }

        // Dọn tham chiếu Singleton khi đối tượng bị phá hủy
        private void OnDestroy()
        {
            // Chỉ xóa Instance nếu đối tượng hiện tại đang là Instance chính
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Xóa toàn bộ đồ cũ và cấp lại các bản sao của vật phẩm khởi đầu
        public void ResetInventory()
        {
            // Xóa sạch danh sách vật phẩm đang giữ
            items.Clear();
            // Đặt lại số đạn về 0 trước khi nạp từ đồ khởi đầu
            gunAmmo = 0;

            // Duyệt qua danh sách vật phẩm khởi đầu và thêm bản sao độc lập vào túi
            foreach (var item in startingItems)
            {
                AddItem(item.Clone());
            }

            // Phát sự kiện để giao diện và hệ thống liên quan cập nhật lại kho đồ
            NotifyChanged();
        }

        public void AddItem(ItemData item) // Hàm thêm một vật phẩm vào kho đồ và nạp đạn nếu vật phẩm là súng
        {
            if (item == null) // Kiểm tra an toàn nếu đối tượng vật phẩm truyền vào bị null
                return; // Thoát hàm để tránh thêm phần tử rỗng vào danh sách kho đồ

            items.Add(item); // Thêm vật phẩm mới vào danh sách items của người chơi

            if (item.itemType == ItemType.Gun) // Kiểm tra vật phẩm vừa nhặt có phải loại Súng (Gun) hay không
            {
                gunAmmo += item.ammo; // Cộng dồn số viên đạn đi kèm súng vào tổng đạn hiện có
                OnAmmoChanged?.Invoke(gunAmmo); // Phát sự kiện thông báo UI cập nhật lại số đạn trên HUD
            }

            Debug.Log($"[InventoryManager] Collected item: {item.itemName}. Total items: {items.Count}"); // Ghi log tên vật phẩm vừa nhặt và tổng số món đang giữ trong túi
            NotifyChanged(); // Gọi thông báo cho giao diện và hệ thống khác làm mới kho đồ
        }

        // Xóa một vật phẩm cụ thể khỏi túi đồ nếu tồn tại
        public void RemoveItem(ItemData item)
        {
            // Nếu xóa thành công khỏi danh sách thì thông báo cập nhật lại UI
            if (items.Remove(item))
            {
                NotifyChanged();
            }
        }

        // Tước ngẫu nhiên 1 vật phẩm không phải đồ khởi đầu (Giáp, Giày hoặc Súng phụ)
        // và sinh lại pickup có thể nhặt ở một phòng khác đã đặt để tránh kẹt game (soft-lock)
        public bool TryDropRandomNonStartingItem(
            RoomZone avoidRoom,
            out ItemData droppedItem,
            out RoomZone destinationRoom,
            MansionGraph graphOverride = null,
            RoomZone forcedDestinationRoom = null)
        {
            // Khởi tạo giá trị đầu ra mặc định là null
            droppedItem = null;
            destinationRoom = null;

            // Lọc ra tất cả vật phẩm phụ hợp lệ có thể bị đánh rơi
            List<ItemData> droppable = new List<ItemData>();
            for (int i = 0; i < items.Count; i++)
            {
                ItemData candidate = items[i];
                // Bỏ qua phần tử null và giữ an toàn khẩu súng khởi đầu
                if (candidate != null && !IsStartingItem(candidate))
                {
                    droppable.Add(candidate);
                }
            }

            // Không có vật phẩm phụ nào thì báo thất bại để sự kiện chuyển sang trừ chỉ số
            if (droppable.Count == 0)
                return false;

            // Chọn ngẫu nhiên một món trong danh sách có thể rơi
            ItemData chosen = droppable[UnityEngine.Random.Range(0, droppable.Count)];
            // Xóa món đồ đó khỏi túi người chơi
            items.Remove(chosen);
            // Ghi nhận vật phẩm vừa rơi vào tham số out
            droppedItem = chosen;

            // Ưu tiên đồ thị phòng truyền vào (dành cho test), nếu không dùng MansionGraph.Instance
            MansionGraph graph = graphOverride != null ? graphOverride : MansionGraph.Instance;
            // Dùng phòng đích ép buộc nếu có chỉ định sẵn
            destinationRoom = forcedDestinationRoom;
            // Nếu chưa có phòng đích và đồ thị phòng có dữ liệu thì tự chọn phòng khác
            if (destinationRoom == null && graph != null && graph.AllRooms.Count > 0)
            {
                // Danh sách phòng ưu tiên: khác phòng hiện tại và không phải Sảnh an toàn
                List<RoomZone> preferred = new List<RoomZone>();
                // Danh sách dự phòng: khác phòng hiện tại (kể cả Sảnh)
                List<RoomZone> fallback = new List<RoomZone>();
                // Phân loại từng phòng đã đặt trên bản đồ
                foreach (RoomZone r in graph.AllRooms)
                {
                    if (r == null) continue;
                    if (r != avoidRoom && !r.IsSafeFoyerZone)
                        preferred.Add(r);
                    else if (r != avoidRoom)
                        fallback.Add(r);
                }

                // Ưu tiên chọn ngẫu nhiên từ danh sách preferred, sau đó fallback, cuối cùng giữ phòng cũ hoặc phòng đầu
                if (preferred.Count > 0)
                    destinationRoom = preferred[UnityEngine.Random.Range(0, preferred.Count)];
                else if (fallback.Count > 0)
                    destinationRoom = fallback[UnityEngine.Random.Range(0, fallback.Count)];
                else
                    destinationRoom = avoidRoom != null ? avoidRoom : graph.AllRooms[0];
            }

            // Phương án cuối nếu đồ thị rỗng thì thả ngay tại phòng hiện tại
            if (destinationRoom == null)
                destinationRoom = avoidRoom;

            // Sinh vật phẩm pickup có thể nhặt lại tại phòng đích
            if (destinationRoom != null)
            {
                ItemPickup.SpawnDroppedItemInRoom(chosen.Clone(), destinationRoom);
            }

            // Phát sự kiện cập nhật kho đồ
            NotifyChanged();
            // Thông báo cho các hệ thống khác biết vật phẩm nào đã rơi vào phòng nào
            OnItemDroppedToRoom?.Invoke(chosen, destinationRoom);

            // Đổi tên vật phẩm và tên phòng sang tiếng Việt để hiển thị thông báo
            string vnItem = VietnameseLocalization.GetItemDisplayName(chosen);
            string vnRoom = destinationRoom != null
                ? VietnameseLocalization.GetRoomDisplayName(destinationRoom.roomName)
                : "Dinh Thự";
            string warnMsg = $"Bạn đã đánh rơi {vnItem} tại phòng {vnRoom}! Hãy xem chấm vàng trên Minimap để nhặt lại.";
            // Ghi log cảnh báo vị trí rơi vật phẩm
            Debug.LogWarning($"[InventoryManager] {warnMsg}");

            // Hiển thị banner cảnh báo và ép Minimap vẽ lại chấm vàng nếu UIManager đang sẵn sàng
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowBanner($"MẤT TRANG BỊ! {warnMsg}", 5.5f);
                UIManager.Instance.MinimapView?.RefreshMinimap(forceRebuild: true);
            }

            // Trả về true vì đã đánh rơi và đặt lại vật phẩm thành công
            return true;
        }

        // Kiểm tra và cho phép bắn súng (áp dụng luật đạn vô hạn khi đang sở hữu súng)
        public bool ConsumeGunAmmo(int amount = 1)
        {
            // Luật đạn vô hạn: bất kỳ khẩu súng nào đang giữ đều bắn liên tục mà không bị cạn đạn về 0
            if (HasGun)
            {
                // Vẫn phát sự kiện để đồng bộ UI đạn và túi đồ
                OnAmmoChanged?.Invoke(gunAmmo);
                NotifyChanged();
                // Ghi log xác nhận vừa bắn ở chế độ đạn vô hạn
                Debug.Log("[InventoryManager] Fired gun (Infinite Ammo).");
                return true;
            }

            // Ghi cảnh báo và trả về false nếu người chơi chưa có súng
            Debug.LogWarning("[InventoryManager] Cannot fire: no gun in inventory!");
            return false;
        }

        // Cộng thêm số lượng đạn súng khi nhận được phần thưởng hoặc nạp thêm
        public void AddGunAmmo(int amount)
        {
            // Chỉ cộng và phát sự kiện khi lượng đạn thêm vào lớn hơn 0
            if (amount > 0)
            {
                gunAmmo += amount;
                // Thông báo cập nhật số đạn mới lên UI
                OnAmmoChanged?.Invoke(gunAmmo);
                // Thông báo kho đồ đã có thay đổi
                NotifyChanged();
            }
        }

        // Hàm nội bộ phát sự kiện thông báo danh sách kho đồ đã thay đổi
        private void NotifyChanged()
        {
            OnInventoryChanged?.Invoke();
        }

        // Chụp lại trạng thái hiện tại của túi đồ và số đạn để lưu Checkpoint
        public InventorySnapshot CreateSnapshot()
        {
            return new InventorySnapshot(items, gunAmmo);
        }

        // Khôi phục lại danh sách vật phẩm và số đạn từ bản snapshot đã lưu
        public void RestoreSnapshot(InventorySnapshot snapshot)
        {
            // Xóa toàn bộ vật phẩm hiện có trước khi nạp lại dữ liệu cũ
            items.Clear();
            // Nếu snapshot có danh sách hợp lệ thì nhân bản từng món đưa lại vào túi
            if (snapshot.items != null)
            {
                foreach (var item in snapshot.items)
                {
                    items.Add(item.Clone());
                }
            }
            // Khôi phục số đạn theo đúng mốc snapshot
            gunAmmo = snapshot.currentAmmo;
            // Cập nhật giao diện túi đồ
            NotifyChanged();
            // Cập nhật hiển thị số đạn
            OnAmmoChanged?.Invoke(gunAmmo);
            // Ghi log xác nhận số lượng vật phẩm và đạn sau khi khôi phục
            Debug.Log($"[InventoryManager] Restored inventory snapshot. Total items: {items.Count}, Ammo: {gunAmmo}");
        }
    }
}
