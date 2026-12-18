using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using TMPro;
using HauntedMansion.Audio;
using HauntedMansion.Combat;
using HauntedMansion.Core;
using HauntedMansion.Dice;
using HauntedMansion.Effects;
using HauntedMansion.Enemy;
using HauntedMansion.Events;
using HauntedMansion.Items;
using HauntedMansion.Player;
using HauntedMansion.Scenario;

namespace HauntedMansion.UI
{
    // Bộ quản lý giao diện trung tâm (singleton): điều phối HUD, các cửa sổ tương tác (modal),
    // lắng nghe sự kiện từ game/người chơi/boss và vẽ giao diện dự phòng bằng OnGUI.
    public class UIManager : MonoBehaviour
    {
        // Thực thể singleton duy nhất của UIManager đang hoạt động trong scene.
        public static UIManager Instance { get; private set; }

        [Header("Optional Canvas UI References")]
        // Tham chiếu tới các View UI trên Canvas (tùy chọn, sẽ tự tìm hoặc instantiate nếu để trống).
        [SerializeField] private HUDCanvasView hudView;
        [SerializeField] private DiceDuelModalView diceDuelModalView;
        [SerializeField] private HUDCanvasView hudPrefab;
        [SerializeField] private DiceDuelModalView diceDuelModalPrefab;

        [Header("Legacy TMP References (Optional)")]
        // Các tham chiếu TextMeshPro và Panel kiểu cũ để tương thích ngược nếu scene vẫn còn dùng.
        [SerializeField] private TMP_Text statsText;
        [SerializeField] private TMP_Text speedText;
        [SerializeField] private TMP_Text inventoryText;
        [SerializeField] private TMP_Text turnText;
        [SerializeField] private GameObject gameOverPanel;
        [SerializeField] private GameObject victoryPanel;

        [Header("Room Lore Catalog (All 11 RoomDataSOs)")]
        // Danh sách dữ liệu 11 phòng (RoomDataSO) dùng để tra cứu mô tả cốt truyện (lore).
        [SerializeField] private RoomDataSO[] roomLoreCatalog;

        // Các View UI dạng mô-đun của bản nâng cấp (tự động khởi tạo gắn vào HUD_Canvas).
        private DiceTrayOverlayView diceTrayView;
        private RoomEventLetterView eventLetterView;
        private RangedShootPromptView rangedShootPromptView;
        private BossProximityIndicatorView bossProximityView;
        private QuestBookModalView questBookView;
        private VictoryBossModalView victoryBossModalView;
        private RoomDiscoveryDialogueView roomDiscoveryDialogueView;
        private MinimapUIView minimapView;
        private PauseMenuView pauseMenuView;
        private ArmoryShootingModalView armoryShootingView;
        private MicroChallengeModalView microChallengeView;
        // Ghi nhớ root Canvas đã được khởi tạo các overlay để tránh khởi tạo lặp.
        private Transform initializedOverlaysCanvas;

        // Trạng thái thanh banner thông báo ngắn hạn.
        private string lastBannerMessage = "";
        private float bannerTimer = 0f;
        // Trạng thái thông báo lore ngắn (toast) khi lần đầu bước vào phòng.
        private string lastLoreToastTitle = "";
        private string lastLoreToastBody = "";
        private float loreToastTimer = 0f;
        private float loreToastDuration = 4.0f;
        // Tập các khóa tên phòng đã hiển thị lore để không lặp lại (không phân biệt hoa/thường).
        private readonly HashSet<string> visitedLoreRooms = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        // Trạng thái hiển thị kết quả giao chiến xúc xắc gần nhất.
        private DuelResult lastDuelResult;
        private bool showDuelResult = false;
        private float duelResultTimer = 0f;
        // Lý do thua/thắng và trạng thái chờ bật màn hình kết thúc trận.
        private string gameOverReason = "";
        private string victoryReason = "";
        private bool victoryOverlayReady = false;
        private Coroutine victoryRevealCoroutine;
        // Các cờ trì hoãn màn hình Thắng/Thua cho tới khi hoàn tất diễn hoạt giao tranh (2 nhịp).
        private bool deferEndModalForCombatBeat = false;
        private bool pendingVictoryRevealAfterCombat = false;
        private bool pendingGameOverRevealAfterCombat = false;
        // Cờ theo dõi đăng ký sự kiện và các tham chiếu đang gắn listener.
        private bool managersSubscribed = false;
        private PlayerStats boundPlayerStats = null;
        private PlayerRoomTracker boundRoomTracker = null;
        private MonsterStats boundBoss = null;
        private RoomPlacementManager boundPlacementManager = null;
        private MansionGraph boundGraph = null;
        private HUDCanvasView wiredHudButtons = null;
        // Cờ đảm bảo Sổ Nhiệm Vụ chỉ tự mở một lần lúc bắt đầu ván và lúc Ám Ảnh bùng phát.
        private bool hasAutoOpenedStartQuest = false;
        private bool hasAutoOpenedHauntQuest = false;

        // Dữ liệu lưu tạm một lượt tung xúc xắc đơn (ví dụ tung bước đi đầu lượt) bị trì hoãn khi modal khác đang mở.
        private struct DeferredSingleRoll
        {
            public bool hasPending;
            public string title;
            public string subtitle;
            public int[] rolls;
            public int total;
            public string outcomeSummary;
            public float autoDismissSeconds;
        }
        // Lưu lượt tung xúc xắc di chuyển đang chờ hiển thị lại sau khi người chơi đóng Sổ Nhiệm Vụ.
        private DeferredSingleRoll pendingTurnMovementRoll;

        // Các thuộc tính chỉ đọc để module khác truy cập vào từng View UI.
        public HUDCanvasView HudView => hudView;
        public DiceDuelModalView DuelModalView => diceDuelModalView;
        public DiceTrayOverlayView DiceTrayView => diceTrayView;
        public RoomEventLetterView EventLetterView => eventLetterView;
        public RangedShootPromptView RangedShootPromptView => rangedShootPromptView;
        public BossProximityIndicatorView BossProximityView => bossProximityView;
        public QuestBookModalView QuestBookView => questBookView;
        public VictoryBossModalView VictoryBossModalView => victoryBossModalView;
        public RoomDiscoveryDialogueView RoomDiscoveryDialogueView => roomDiscoveryDialogueView;
        public MinimapUIView MinimapView => minimapView;
        public PauseMenuView PauseMenuView => pauseMenuView;
        public ArmoryShootingModalView ArmoryShootingView => armoryShootingView;
        public MicroChallengeModalView MicroChallengeView => microChallengeView;
        // Cho biết màn hình kết thúc trận có đang bị hoãn để chờ khay xúc xắc hoặc nhịp diễn hoạt combat kết thúc hay không.
        public bool IsCombatEndDeferred =>
            deferEndModalForCombatBeat ||
            (diceTrayView != null && diceTrayView.IsShowing) ||
            (CombatFeedbackController.Instance != null && CombatFeedbackController.Instance.IsPlayingBeat);
        // Thông tin lore toast hiện tại và tổng số phòng đã ghi nhận lore.
        public string LastLoreToastTitle => lastLoreToastTitle;
        public string LastLoreToastBody => lastLoreToastBody;
        public int VisitedLoreRoomsCount => visitedLoreRooms.Count;

        // Khởi tạo singleton UIManager khi đối tượng được nạp; tự hủy nếu đã tồn tại bản sao khác.
        private void Awake()
        {
            // Chưa có instance nào thì gán đối tượng hiện tại làm singleton.
            if (Instance == null)
            {
                Instance = this;
            }
            // Nếu đã có instance khác thì hủy GameObject trùng lặp này.
            else if (Instance != this)
            {
                Destroy(gameObject);
            }
        }

        // Khởi tạo UI, đăng ký sự kiện, đồng bộ dữ liệu ban đầu và xử lý mở Sổ Nhiệm Vụ đầu ván.
        private void Start()
        {
            // Bảo đảm toàn bộ View chính và các overlay trên Canvas đã sẵn sàng.
            EnsureUIViews();
            // Lắng nghe sự kiện từ các manager, người chơi, phòng và boss.
            SubscribeEvents();
            // Cập nhật toàn bộ chữ và chỉ số UI ngay khi vào scene.
            RefreshAllUI();

            // Hiển thị lore phòng khởi đầu kể cả khi PlayerRoomTracker.Start() đã chạy trước UIManager.Start().
            if (boundRoomTracker != null && boundRoomTracker.CurrentRoom != null)
            {
                TryShowFirstVisitRoomLore(boundRoomTracker.CurrentRoom.roomName);
            }

            // Nếu game đã ở trạng thái Chiến Thắng ngay lúc Start thì mở ngay luồng hiển thị chiến thắng.
            if (GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Victory)
            {
                HandleVictoryTriggered(victoryReason);
            }
            // Ngược lại, khi đang chạy Play Mode ở pha Khám Phá và chưa tự mở sổ lần đầu thì xử lý mở màn.
            else if (Application.isPlaying && !hasAutoOpenedStartQuest && questBookView != null &&
                     (GameManager.Instance == null || GameManager.Instance.CurrentPhase == GamePhase.Exploration))
            {
                // Làm sáng màn hình dần từ màu đen (fade-in).
                ScreenFlashOverlay.EnsureInstance().FadeFromBlack(0.55f);
                // Đánh dấu đã thực hiện luồng giới thiệu đầu ván.
                hasAutoOpenedStartQuest = true;
                // Nếu là lần chơi đầu tiên chưa từng xem Sổ Nhiệm Vụ mở đầu thì tự mở luôn.
                if (!BossCodexProgress.HasSeenIntroQuestBook)
                {
                    // Đánh dấu đã xem để các lần chơi sau không tự bật đè màn hình nữa.
                    BossCodexProgress.MarkIntroQuestBookSeen();
                    // Mở thẳng trang Nhiệm Vụ Chính không kèm hiệu ứng lật trang.
                    questBookView.Show(QuestBookTab.MainQuest, animateFlip: false);
                }
                else
                {
                    // Với người đã chơi rồi: chỉ hiện banner hướng dẫn ngắn và làm nổi nút mở Sổ Nhiệm Vụ.
                    ShowBanner("Bước vào Dinh Thự Blackford — Mở cửa khám phá phòng & tìm manh mối! Nhấn [Tab] xem Sổ Nhiệm Vụ.", 4.8f);
                    questBookView.PulseOpenButton(3.2f);
                }
            }
        }

        // Dừng coroutine trễ hiện màn hình chiến thắng khi UIManager bị tắt để tránh chạy lỗi.
        private void OnDisable()
        {
            // Hủy coroutine chờ mở màn hình chiến thắng nếu vẫn đang chạy.
            if (victoryRevealCoroutine != null)
            {
                StopCoroutine(victoryRevealCoroutine);
                victoryRevealCoroutine = null;
            }
        }

        // Gỡ toàn bộ listener sự kiện và xóa tham chiếu singleton khi UIManager bị hủy.
        private void OnDestroy()
        {
            // Hủy đăng ký sự kiện người chơi/phòng/boss.
            UnbindPlayerEvents();
            // Hủy đăng ký sự kiện từ các manager toàn cục.
            UnsubscribeManagerEvents();

            // Chỉ xóa Instance nếu chính đối tượng này đang giữ vai trò singleton.
            if (Instance == this)
            {
                Instance = null;
            }
        }

        // Đặt lại toàn bộ trạng thái, đồng hồ đếm và các cửa sổ UI để chuẩn bị cho một lượt chơi mới.
        public void ResetForNewRun()
        {
            // Ngừng coroutine mở màn hình chiến thắng còn sót từ ván trước (nếu có).
            if (victoryRevealCoroutine != null)
            {
                StopCoroutine(victoryRevealCoroutine);
                victoryRevealCoroutine = null;
            }

            // Xóa sạch bộ đếm thời gian, thông báo tạm, lịch sử phòng đã xem lore và cờ chờ.
            lastBannerMessage = "";
            bannerTimer = 0f;
            lastLoreToastTitle = "";
            lastLoreToastBody = "";
            loreToastTimer = 0f;
            visitedLoreRooms.Clear();
            showDuelResult = false;
            duelResultTimer = 0f;
            gameOverReason = "";
            victoryReason = "";
            victoryOverlayReady = false;
            deferEndModalForCombatBeat = false;
            pendingVictoryRevealAfterCombat = false;
            pendingGameOverRevealAfterCombat = false;
            hasAutoOpenedStartQuest = false;
            hasAutoOpenedHauntQuest = false;
            pendingTurnMovementRoll = default;

            // Bảo đảm View UI tồn tại rồi đóng toàn bộ modal tương tác và menu tạm dừng.
            EnsureUIViews();
            CloseAllInteractiveModals();
            if (pauseMenuView != null) pauseMenuView.Close();

            // Ẩn các panel kết thúc ván kiểu cũ nếu có.
            if (gameOverPanel != null) gameOverPanel.SetActive(false);
            if (victoryPanel != null) victoryPanel.SetActive(false);
            // Xóa banner, toast lore và ẩn trạng thái thắng/thua trên HUD chính.
            if (hudView != null)
            {
                hudView.SetBanner("");
                hudView.HideLoreToast();
                hudView.ShowGameOver(false);
                hudView.ShowVictory(false);
            }
            // Ẩn hộp xúc xắc cũ, màn hình thắng boss, chỉ báo khoảng cách boss và hộp thoại khám phá phòng.
            if (diceDuelModalView != null) diceDuelModalView.Hide();
            if (victoryBossModalView != null) victoryBossModalView.HideAll();
            if (bossProximityView != null) bossProximityView.HideAll();
            if (roomDiscoveryDialogueView != null) roomDiscoveryDialogueView.Hide();

            // Đăng ký lại sự kiện (phòng trường hợp có manager/player mới tạo) và vẽ lại toàn bộ UI.
            SubscribeEvents();
            RefreshAllUI();
        }

        // Tìm hoặc khởi tạo HUD chính, modal đấu xúc xắc cũ, gắn sự kiện nút bấm và dựng các overlay mô-đun.
        public void EnsureUIViews()
        {
            // Nếu chưa có hudView thì tìm trong scene; không thấy thì tạo mới từ prefab.
            if (hudView == null)
            {
                hudView = FindAnyObjectByType<HUDCanvasView>();
                if (hudView == null && hudPrefab != null)
                {
                    hudView = Instantiate(hudPrefab);
                }
            }

            // Tương tự, bảo đảm có diceDuelModalView (dự phòng khi không dùng khay xúc xắc mới).
            if (diceDuelModalView == null)
            {
                diceDuelModalView = FindAnyObjectByType<DiceDuelModalView>();
                if (diceDuelModalView == null && diceDuelModalPrefab != null)
                {
                    diceDuelModalView = Instantiate(diceDuelModalPrefab);
                }
            }

            // Gắn lại listener cho các nút Hồi Sinh / Chơi Lại / Chơi Tiếp chỉ một lần cho mỗi đối tượng hudView.
            if (hudView != null && wiredHudButtons != hudView)
            {
                wiredHudButtons = hudView;
                // Gỡ listener cũ trước khi thêm mới để tránh bấm 1 lần gọi nhiều lần.
                if (hudView.RespawnSetpointButton != null)
                {
                    hudView.RespawnSetpointButton.onClick.RemoveListener(OnRespawnClicked);
                    hudView.RespawnSetpointButton.onClick.AddListener(OnRespawnClicked);
                }
                if (hudView.RestartButton != null)
                {
                    hudView.RestartButton.onClick.RemoveListener(OnRestartClicked);
                    hudView.RestartButton.onClick.AddListener(OnRestartClicked);
                }
                if (hudView.PlayAgainButton != null)
                {
                    hudView.PlayAgainButton.onClick.RemoveListener(OnRestartClicked);
                    hudView.PlayAgainButton.onClick.AddListener(OnRestartClicked);
                }
            }

            // Khởi tạo toàn bộ overlay mới trên Canvas của hudView nếu chưa khởi tạo cho Canvas này.
            if (hudView != null && initializedOverlaysCanvas != hudView.transform)
            {
                EnsureOverlayViewsOnCanvas(hudView.transform);
            }
        }

        // Khởi tạo toàn bộ các overlay giao diện nâng cấp (Minimap, Hộp thoại khám phá phòng, Mũi tên/khoảng cách Boss,
        // Khay xúc xắc 2.5D, Thư sự kiện phòng, Gợi ý bắn tầm xa, Sổ Nhiệm Vụ, Màn hình chiến thắng Boss, Tạm dừng, Kho vũ khí, Thử thách nhỏ)
        // lên Canvas gốc được truyền vào.
        public void EnsureOverlayViewsOnCanvas(Transform canvasRoot)
        {
            // Bỏ qua nếu Canvas null hoặc đã được khởi tạo trước đó.
            if (canvasRoot == null || initializedOverlaysCanvas == canvasRoot)
                return;

            // Lưu lại Canvas đã khởi tạo và tìm font pixel hỗ trợ tiếng Việt.
            initializedOverlaysCanvas = canvasRoot;
            TMP_FontAsset font = ResolvePixelVietnameseFont();

            // Lấy 3 mặt sprite xúc xắc từ modal cũ (nếu có) để dùng lại cho khay xúc xắc 2.5D.
            Sprite f0 = diceDuelModalView != null ? diceDuelModalView.DiceFace0 : null;
            Sprite f1 = diceDuelModalView != null ? diceDuelModalView.DiceFace1 : null;
            Sprite f2 = diceDuelModalView != null ? diceDuelModalView.DiceFace2 : null;

            // Khởi tạo bản đồ thu nhỏ (minimap).
            minimapView = GetOrAddView<MinimapUIView>(canvasRoot.gameObject);
            minimapView.Initialize(canvasRoot, font);

            // Khởi tạo hộp thoại giới thiệu khi khám phá ra phòng mới.
            roomDiscoveryDialogueView = GetOrAddView<RoomDiscoveryDialogueView>(canvasRoot.gameObject);
            roomDiscoveryDialogueView.Initialize(canvasRoot, font);

            // Khởi tạo chỉ báo hướng và khoảng cách tới boss.
            bossProximityView = GetOrAddView<BossProximityIndicatorView>(canvasRoot.gameObject);
            bossProximityView.Initialize(canvasRoot, font);

            // Khởi tạo nút/gợi ý bắn tầm xa khi ở đúng khoảng cách với boss.
            rangedShootPromptView = GetOrAddView<RangedShootPromptView>(canvasRoot.gameObject);
            rangedShootPromptView.Initialize(canvasRoot, font);

            // Khởi tạo thư mô tả sự kiện phòng.
            eventLetterView = GetOrAddView<RoomEventLetterView>(canvasRoot.gameObject);
            eventLetterView.Initialize(canvasRoot, font);

            // Khởi tạo khay tung xúc xắc 2.5D với bộ sprite mặt xúc xắc.
            diceTrayView = GetOrAddView<DiceTrayOverlayView>(canvasRoot.gameObject);
            diceTrayView.Initialize(canvasRoot, f0, f1, f2, font);

            // Khởi tạo Sổ Nhiệm Vụ và đăng ký sự kiện đóng sổ để chạy tiếp lượt tung xúc xắc đang chờ.
            questBookView = GetOrAddView<QuestBookModalView>(canvasRoot.gameObject);
            questBookView.Initialize(canvasRoot, font);
            questBookView.OnClosed -= HandleQuestBookClosed;
            questBookView.OnClosed += HandleQuestBookClosed;

            // Khởi tạo màn hình chiến thắng theo từng boss kèm callback chơi lại và về menu chính.
            victoryBossModalView = GetOrAddView<VictoryBossModalView>(canvasRoot.gameObject);
            victoryBossModalView.Initialize(canvasRoot, font, OnRestartClicked, OnReturnToMainMenuClicked);

            // Khởi tạo menu tạm dừng kèm callback chơi lại và về menu chính.
            pauseMenuView = GetOrAddView<PauseMenuView>(canvasRoot.gameObject);
            pauseMenuView.Initialize(canvasRoot, font, OnRestartClicked, OnReturnToMainMenuClicked);

            // Khởi tạo modal mini-game bắn súng trong kho vũ khí.
            armoryShootingView = GetOrAddView<ArmoryShootingModalView>(canvasRoot.gameObject);
            armoryShootingView.Initialize(canvasRoot, font);

            // Khởi tạo modal thử thách tương tác nhỏ (micro-challenge).
            microChallengeView = GetOrAddView<MicroChallengeModalView>(canvasRoot.gameObject);
            microChallengeView.Initialize(canvasRoot, font);

            // Bổ sung nút "Về Màn Hình Chính" trên panel Game Over của HUD chính nếu chưa có.
            if (hudView != null)
            {
                hudView.EnsureGameOverMainMenuButton(font, OnReturnToMainMenuClicked);
            }
        }

        // Lấy component UI sẵn có trên GameObject chủ hoặc tự thêm mới nếu chưa tồn tại.
        private static T GetOrAddView<T>(GameObject host) where T : Component
        {
            // Kiểm tra xem component kiểu T đã được gắn chưa.
            T existing = host.GetComponent<T>();
            // Trả về component có sẵn; nếu chưa có thì AddComponent mới.
            return existing != null ? existing : host.AddComponent<T>();
        }

        // Tìm font TextMeshPro mặc định hỗ trợ tiếng Việt; trong Editor thì nạp thẳng PixelGothic_SDF nếu thiếu.
        private static TMP_FontAsset ResolvePixelVietnameseFont()
        {
            // Ưu tiên font mặc định được cấu hình trong TMP_Settings.
            if (TMP_Settings.defaultFontAsset != null)
                return TMP_Settings.defaultFontAsset;
#if UNITY_EDITOR
            // Dự phòng trong Unity Editor: tải trực tiếp asset font tiếng Việt theo đường dẫn cố định.
            return UnityEditor.AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/_Game/Art/Fonts/PixelGothic_SDF.asset");
#else
            // Ở bản build runtime nếu không có defaultFontAsset thì trả về null.
            return null;
#endif
        }

        // Đóng cưỡng bức tất cả cửa sổ tương tác (không kích hoạt callback hủy/xác nhận) và nhả mọi khóa nhập liệu.
        private void CloseAllInteractiveModals()
        {
            // Ẩn lần lượt từng modal tương tác nếu đã được khởi tạo.
            if (diceTrayView != null) diceTrayView.Hide(invokePendingCallback: false);
            if (eventLetterView != null) eventLetterView.Hide();
            if (rangedShootPromptView != null) rangedShootPromptView.HideSilently();
            if (questBookView != null) questBookView.Hide();
            if (minimapView != null) minimapView.CloseExpanded();
            if (armoryShootingView != null) armoryShootingView.Hide(notifyCancel: false);
            if (microChallengeView != null) microChallengeView.Hide(invokeCancel: false);
            // Giải phóng toàn bộ cờ khóa input để người chơi hoặc UI kết thúc trận không bị kẹt.
            ModalInputLock.ReleaseAll();
        }

        // Xử lý khi người chơi bấm nút Hồi Sinh tại điểm lưu (setpoint).
        private void OnRespawnClicked()
        {
            // Nhờ GameManager khôi phục lại bản chụp trạng thái đã lưu.
            GameManager.Instance?.RestoreSetpointSnapshot();
        }

        // Xử lý khi người chơi bấm nút Chơi Lại.
        private void OnRestartClicked()
        {
            // Nhờ GameManager khởi động lại toàn bộ ván chơi.
            GameManager.Instance?.RestartGame();
        }

        // Xử lý khi người chơi bấm nút Về Màn Hình Chính.
        private void OnReturnToMainMenuClicked()
        {
            // Nhờ GameManager chuyển về cảnh menu chính.
            GameManager.Instance?.ReturnToMainMenu();
        }

        // Đăng ký lắng nghe sự kiện từ người chơi, phòng, đồ thị dinh thự, boss và các manager toàn cục.
        private void SubscribeEvents()
        {
            // Luôn đảm bảo gắn sự kiện cho các đối tượng gameplay có thể thay đổi theo scene/lượt chơi.
            BindPlayerEvents();

            // Nếu đã đăng ký sự kiện của các manager rồi thì không đăng ký lặp lại.
            if (managersSubscribed)
                return;

            // Đánh dấu đã đăng ký nhóm sự kiện manager.
            managersSubscribed = true;

            // Lắng nghe thay đổi túi đồ và số đạn từ InventoryManager.
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnInventoryChanged += HandleInventoryChanged;
                InventoryManager.Instance.OnAmmoChanged += HandleAmmoChanged;
            }

            // Lắng nghe khi Ám Ảnh bùng phát và khi mở ra manh mối kịch bản.
            if (ScenarioManager.Instance != null)
            {
                ScenarioManager.Instance.OnHauntTriggered += HandleHauntTriggered;
                ScenarioManager.Instance.OnScenarioClueRevealed += HandleScenarioClueRevealed;
            }

            // Lắng nghe kết quả hoàn tất của mỗi pha giao chiến xúc xắc.
            if (DiceCombatSystem.Instance != null)
            {
                DiceCombatSystem.Instance.OnDuelCompleted += HandleDuelCompleted;
            }

            // Lắng nghe thay đổi giai đoạn game, thua cuộc và chiến thắng từ GameManager.
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGamePhaseChanged += HandleGamePhaseChanged;
                GameManager.Instance.OnGameOverTriggered += HandleGameOverTriggered;
                GameManager.Instance.OnVictoryTriggered += HandleVictoryTriggered;
            }

            // Lắng nghe đổi pha lượt và số thứ tự lượt từ TurnManager.
            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnPhaseChanged += HandleTurnChanged;
                TurnManager.Instance.OnTurnStarted += HandleTurnNumberChanged;
            }

            // Lắng nghe khi nhật ký nhiệm vụ cập nhật để làm mới Sổ Nhiệm Vụ nếu đang mở.
            if (QuestJournalManager.Instance != null)
            {
                QuestJournalManager.Instance.OnJournalUpdated += HandleJournalUpdated;
            }
        }

        // Hủy đăng ký toàn bộ sự kiện đã gắn với các manager toàn cục.
        private void UnsubscribeManagerEvents()
        {
            // Nếu chưa từng đăng ký thì bỏ qua luôn.
            if (!managersSubscribed)
                return;

            // Đặt lại cờ chưa đăng ký để có thể đăng ký lại về sau nếu cần.
            managersSubscribed = false;

            // Gỡ listener túi đồ và đạn.
            if (InventoryManager.Instance != null)
            {
                InventoryManager.Instance.OnInventoryChanged -= HandleInventoryChanged;
                InventoryManager.Instance.OnAmmoChanged -= HandleAmmoChanged;
            }

            // Gỡ listener Ám Ảnh và manh mối kịch bản.
            if (ScenarioManager.Instance != null)
            {
                ScenarioManager.Instance.OnHauntTriggered -= HandleHauntTriggered;
                ScenarioManager.Instance.OnScenarioClueRevealed -= HandleScenarioClueRevealed;
            }

            // Gỡ listener kết thúc giao tranh xúc xắc.
            if (DiceCombatSystem.Instance != null)
            {
                DiceCombatSystem.Instance.OnDuelCompleted -= HandleDuelCompleted;
            }

            // Gỡ listener trạng thái game, thua và thắng.
            if (GameManager.Instance != null)
            {
                GameManager.Instance.OnGamePhaseChanged -= HandleGamePhaseChanged;
                GameManager.Instance.OnGameOverTriggered -= HandleGameOverTriggered;
                GameManager.Instance.OnVictoryTriggered -= HandleVictoryTriggered;
            }

            // Gỡ listener lượt chơi.
            if (TurnManager.Instance != null)
            {
                TurnManager.Instance.OnPhaseChanged -= HandleTurnChanged;
                TurnManager.Instance.OnTurnStarted -= HandleTurnNumberChanged;
            }

            // Gỡ listener cập nhật sổ nhiệm vụ.
            if (QuestJournalManager.Instance != null)
            {
                QuestJournalManager.Instance.OnJournalUpdated -= HandleJournalUpdated;
            }
        }

        // Tìm và gắn sự kiện vào các component hiện tại của người chơi, hệ thống đặt phòng, đồ thị dinh thự và boss.
        private void BindPlayerEvents()
        {
            // Kiểm tra PlayerStats hiện có; nếu đổi sang thực thể mới thì gỡ cũ rồi gắn mới.
            PlayerStats stats = FindAnyObjectByType<PlayerStats>();
            if (boundPlayerStats != stats)
            {
                if (boundPlayerStats != null)
                    boundPlayerStats.OnStatsChanged -= HandleStatsChanged;

                boundPlayerStats = stats;
                if (boundPlayerStats != null)
                    boundPlayerStats.OnStatsChanged += HandleStatsChanged;
            }

            // Kiểm tra PlayerRoomTracker để theo dõi việc chuyển phòng và tiêu hao điểm bước đi.
            PlayerRoomTracker tracker = FindAnyObjectByType<PlayerRoomTracker>();
            if (boundRoomTracker != tracker)
            {
                if (boundRoomTracker != null)
                {
                    boundRoomTracker.OnRoomChanged -= HandleRoomChanged;
                    boundRoomTracker.OnSpeedChanged -= HandleSpeedPointsChanged;
                }

                boundRoomTracker = tracker;
                if (boundRoomTracker != null)
                {
                    boundRoomTracker.OnRoomChanged += HandleRoomChanged;
                    boundRoomTracker.OnSpeedChanged += HandleSpeedPointsChanged;
                }
            }

            // Kiểm tra RoomPlacementManager để biết khi nào người chơi vừa đặt thêm một phòng mới.
            RoomPlacementManager rpm = FindAnyObjectByType<RoomPlacementManager>();
            if (boundPlacementManager != rpm)
            {
                if (boundPlacementManager != null)
                    boundPlacementManager.OnRoomPlaced -= HandleRoomPlaced;
                boundPlacementManager = rpm;
                if (boundPlacementManager != null)
                    boundPlacementManager.OnRoomPlaced += HandleRoomPlaced;
            }

            // Kiểm tra MansionGraph để làm mới minimap và chỉ báo khoảng cách boss khi cấu trúc phòng đổi.
            MansionGraph graph = MansionGraph.Instance;
            if (boundGraph != graph)
            {
                if (boundGraph != null)
                    boundGraph.OnGraphChanged -= HandleGraphChanged;
                boundGraph = graph;
                if (boundGraph != null)
                    boundGraph.OnGraphChanged += HandleGraphChanged;
            }

            // Gắn thêm listener theo dõi boss đang hoạt động (nếu đã xuất hiện).
            BindActiveBossEvents();
        }

        // Tìm boss hiện tại (ưu tiên HauntSpawnManager, sau đó quét quái Ghost/Maniac) và đăng ký theo dõi vị trí/linh lực.
        private void BindActiveBossEvents()
        {
            // Lấy boss đã được HauntSpawnManager triệu hồi (nếu có).
            MonsterStats boss = HauntSpawnManager.Instance != null ? HauntSpawnManager.Instance.SpawnedBoss : null;
            // Nếu chưa lấy được từ spawner thì duyệt các MonsterStats đang bật trong scene để tìm Ghost hoặc Maniac.
            if (boss == null)
            {
                foreach (var m in FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude))
                {
                    if (m != null && (m.Type == MonsterType.Ghost || m.Type == MonsterType.Maniac))
                    {
                        boss = m;
                        break;
                    }
                }
            }

            // Chỉ thay đổi đăng ký sự kiện khi đối tượng boss khác với boss đang được gắn trước đó.
            if (boundBoss != boss)
            {
                // Gỡ listener khỏi boss cũ nếu có.
                if (boundBoss != null)
                {
                    boundBoss.OnSoulPowerChanged -= HandleSoulPowerChanged;
                    boundBoss.OnRoomChanged -= HandleBossRoomChanged;
                }

                // Lưu tham chiếu boss mới và gắn listener tương ứng.
                boundBoss = boss;
                if (boundBoss != null)
                {
                    // Chỉ boss loại Ác Linh (Ghost) mới có thanh Sức Mạnh Linh Hồn.
                    if (boundBoss.Type == MonsterType.Ghost)
                        boundBoss.OnSoulPowerChanged += HandleSoulPowerChanged;
                    // Theo dõi phòng hiện tại của boss để cập nhật minimap và mũi tên khoảng cách.
                    boundBoss.OnRoomChanged += HandleBossRoomChanged;
                }
            }
        }

        // Gỡ toàn bộ listener khỏi các đối tượng người chơi, phòng, đồ thị và boss rồi xóa tham chiếu đã lưu.
        private void UnbindPlayerEvents()
        {
            // Gỡ sự kiện thay đổi chỉ số người chơi.
            if (boundPlayerStats != null)
            {
                boundPlayerStats.OnStatsChanged -= HandleStatsChanged;
                boundPlayerStats = null;
            }

            // Gỡ sự kiện đổi phòng và điểm bước đi của người chơi.
            if (boundRoomTracker != null)
            {
                boundRoomTracker.OnRoomChanged -= HandleRoomChanged;
                boundRoomTracker.OnSpeedChanged -= HandleSpeedPointsChanged;
                boundRoomTracker = null;
            }

            // Gỡ sự kiện đặt phòng mới.
            if (boundPlacementManager != null)
            {
                boundPlacementManager.OnRoomPlaced -= HandleRoomPlaced;
                boundPlacementManager = null;
            }

            // Gỡ sự kiện thay đổi đồ thị kết nối dinh thự.
            if (boundGraph != null)
            {
                boundGraph.OnGraphChanged -= HandleGraphChanged;
                boundGraph = null;
            }

            // Gỡ sự kiện linh lực và vị trí phòng của boss.
            if (boundBoss != null)
            {
                boundBoss.OnSoulPowerChanged -= HandleSoulPowerChanged;
                boundBoss.OnRoomChanged -= HandleBossRoomChanged;
                boundBoss = null;
            }
        }

        // Cập nhật khu vực chỉ số khi sức mạnh linh hồn của boss Ác Linh thay đổi.
        private void HandleSoulPowerChanged(int newPower) => UpdateStatsUI();
        // Làm mới toàn bộ HUD khi Sức Mạnh, Tinh Thần hoặc Tốc Độ người chơi thay đổi.
        private void HandleStatsChanged(int might, int sanity, int speed) => RefreshAllUI();
        // Khi túi đồ thay đổi: làm mới HUD và cập nhật lại trang Sổ Nhiệm Vụ nếu đang mở.
        private void HandleInventoryChanged()
        {
            RefreshAllUI();
            if (questBookView != null && questBookView.IsShowing)
                questBookView.RefreshCurrentPages();
        }
        // Làm mới toàn bộ UI khi số lượng đạn thay đổi.
        private void HandleAmmoChanged(int ammo) => RefreshAllUI();
        // Khi nhật ký nhiệm vụ có dữ liệu mới, chỉ vẽ lại nếu Sổ Nhiệm Vụ đang hiển thị.
        private void HandleJournalUpdated()
        {
            if (questBookView != null && questBookView.IsShowing)
                questBookView.RefreshCurrentPages();
        }

        // Khi đồ thị dinh thự thay đổi (mở cửa/nối phòng), làm mới minimap và chỉ báo khoảng cách boss.
        private void HandleGraphChanged()
        {
            if (minimapView != null)
                minimapView.RefreshMinimap();
            if (bossProximityView != null)
                bossProximityView.RefreshIndicator();
        }

        // Xử lý giao diện khi người chơi đặt thành công một phòng mới lên bản đồ.
        private void HandleRoomPlaced(RoomDefinition def, RoomPiece piece)
        {
            // Bỏ qua nếu dữ liệu định nghĩa phòng bị null.
            if (def == null)
                return;

            // Tính số phòng đã đặt và tổng số phòng tối đa (dự phòng 1 / 11 nếu không có manager).
            int placed = boundPlacementManager != null ? boundPlacementManager.PlacedRoomsCount : 1;
            int maxRooms = boundPlacementManager != null ? boundPlacementManager.MaxTotalRooms : 11;

            // Lấy mô tả lore từ catalog; nếu trống thì dùng tạm mô tả ngắn trên RoomDefinition.
            string loreLine = ResolveRoomLoreDescription(def.roomName);
            if (string.IsNullOrWhiteSpace(loreLine))
                loreLine = def.description;

            // Tránh chồng chéo LoreToastPanel với RoomDiscoveryDialogueView ở giữa đáy màn hình:
            // Hộp thoại khám phá phòng đã hiển thị tên phòng và câu mô tả không khí ngay khi đặt phòng.
            loreToastTimer = 0f;
            if (hudView != null) hudView.HideLoreToast();
            // Đánh dấu phòng này đã xem lore để không bật lại toast khi bước vào ngay sau đó.
            string placedNormKey = NormalizeRoomKey(def.roomName);
            if (!string.IsNullOrEmpty(placedNormKey))
                visitedLoreRooms.Add(placedNormKey);

            // Hiện hộp thoại khám phá phòng mới kèm tiến độ số phòng.
            if (roomDiscoveryDialogueView != null)
            {
                roomDiscoveryDialogueView.ShowRoomDiscovered(def.roomName, loreLine, placed, maxRooms);
            }

            // Làm mới minimap để hiển thị mảnh phòng vừa đặt.
            if (minimapView != null)
                minimapView.RefreshMinimap();

            // Nếu Sổ Nhiệm Vụ đang mở thì cập nhật lại tiến độ khám phá phòng.
            if (questBookView != null && questBookView.IsShowing)
                questBookView.RefreshCurrentPages();
        }

        // Khi boss di chuyển sang phòng khác, cập nhật chỉ báo khoảng cách boss và minimap.
        private void HandleBossRoomChanged(RoomZone prev, RoomZone next)
        {
            if (bossProximityView != null)
                bossProximityView.RefreshIndicator();
            if (minimapView != null)
                minimapView.RefreshMinimap();
        }

        // Khi người chơi bước sang phòng khác: cập nhật tiêu đề phòng, thử hiện lore lần đầu, chỉ báo boss và minimap.
        private void HandleRoomChanged(RoomZone prev, RoomZone next)
        {
            // Cập nhật tên phòng ở thanh tiêu đề trên cùng.
            UpdateHeaderUI();
            // Nếu phòng mới hợp lệ thì thử hiện lore toast nếu đây là lần đầu tiên đặt chân vào phòng.
            if (next != null)
            {
                TryShowFirstVisitRoomLore(next.roomName);
            }
            // Làm mới mũi tên/khoảng cách tới boss.
            if (bossProximityView != null)
                bossProximityView.RefreshIndicator();
            // Làm mới vị trí người chơi trên minimap.
            if (minimapView != null)
                minimapView.RefreshMinimap();
        }

        // =========================================================
        // API CÔNG KHAI CHO CÁC MODAL VÀ OVERLAY BẢN NÂNG CẤP
        // =========================================================

        // Hiển thị khay tung xúc xắc bước đi đầu lượt của người chơi, hoặc hoãn lại nếu Sổ Nhiệm Vụ đang mở.
        public void ShowOrDeferPlayerTurnMovementRoll(
            string title,
            string subtitle,
            int[] rolls,
            int total,
            string outcomeSummary,
            float autoDismissSeconds = 1.6f)
        {
            // Đóng gói thông tin lượt tung xúc xắc để dùng ngay hoặc lưu tạm nếu bị chặn.
            DeferredSingleRoll roll = new DeferredSingleRoll
            {
                hasPending = false,
                title = title,
                subtitle = subtitle,
                rolls = rolls,
                total = total,
                outcomeSummary = outcomeSummary,
                autoDismissSeconds = autoDismissSeconds
            };

            // Nếu Sổ Nhiệm Vụ đang mở, đánh dấu chờ để hiện lại ngay sau khi người chơi đóng sổ.
            if (ModalInputLock.IsModalOpen(ModalInputLock.QuestBook))
            {
                // Giữ cờ chờ cho đến khi người chơi đóng Sổ Nhiệm Vụ.
                roll.hasPending = true;
                pendingTurnMovementRoll = roll;
                return;
            }

            // Lưu lại nhưng chưa bật hasPending; HandleHauntTriggered sẽ bật cờ nếu Ám Ảnh bùng phát cắt ngang khay lượt 1.
            pendingTurnMovementRoll = roll;
            // Mở khay tung xúc xắc đơn ngay lập tức.
            ShowSingleRollDiceTray(title, subtitle, rolls, total, outcomeSummary, autoDismissSeconds);
        }

        // Khi Sổ Nhiệm Vụ đóng lại, kiểm tra và chạy tiếp lượt tung xúc xắc bước đi đang bị hoãn (nếu vẫn hợp lệ).
        private void HandleQuestBookClosed()
        {
            // Không có lượt tung xúc xắc nào đang chờ thì thoát luôn.
            if (!pendingTurnMovementRoll.hasPending)
                return;

            // Sao chép dữ liệu rồi xóa sạch hàng đợi để tránh phát lặp hai lần.
            DeferredSingleRoll roll = pendingTurnMovementRoll;
            pendingTurnMovementRoll = default;

            // Chỉ mở lại khi đang ở Play Mode, không còn modal nào khác mở, đang trong pha Ám Ảnh và đúng lượt người chơi.
            if (Application.isPlaying &&
                !ModalInputLock.IsAnyModalOpen &&
                GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Haunt &&
                TurnManager.Instance != null && TurnManager.Instance.CurrentPhase == TurnPhase.PlayerTurn)
            {
                ShowSingleRollDiceTray(
                    roll.title,
                    roll.subtitle,
                    roll.rolls,
                    roll.total,
                    roll.outcomeSummary,
                    roll.autoDismissSeconds);
            }
        }

        // Mở khay tung xúc xắc đơn 2.5D; nếu chưa có khay thì hiện tạm qua banner và gọi thẳng callback kết thúc.
        public void ShowSingleRollDiceTray(
            string title,
            string subtitle,
            int[] rolls,
            int total,
            string outcomeSummary,
            float autoDismissSeconds = 0f,
            Action onFinished = null,
            bool interactivePlayerThrow = true)
        {
            // Bảo đảm các View UI đã sẵn sàng.
            EnsureUIViews();
            // Ưu tiên hiển thị trên khay xúc xắc 2.5D nếu tồn tại.
            if (diceTrayView != null)
            {
                diceTrayView.ShowSingleRoll(
                    title, subtitle, rolls, total, outcomeSummary,
                    autoDismissSeconds, onFinished, interactivePlayerThrow);
            }
            else
            {
                // Dự phòng khi không có khay xúc xắc: báo kết quả trên banner và tiếp tục luồng ngay.
                ShowBanner($"{title}: {outcomeSummary}", 3.5f);
                onFinished?.Invoke();
            }
        }

        // Hiển thị thư sự kiện của phòng; nếu thiếu View thư thì tự động gọi thẳng callback xác nhận tung xúc xắc.
        public void ShowRoomEventLetter(RoomEventDefinition def, int diceCount, Action onRollConfirmed)
        {
            // Bảo đảm View UI đã tồn tại.
            EnsureUIViews();
            // Mở modal thư sự kiện nếu có; nếu không có thì bỏ qua bước xem thư để khỏi kẹt gameplay.
            if (eventLetterView != null)
            {
                eventLetterView.Show(def, diceCount, onRollConfirmed);
            }
            else
            {
                onRollConfirmed?.Invoke();
            }
        }

        // Hiển thị gợi ý bắn boss từ xa; nếu thiếu View thì gọi callback hủy/đóng để không chặn lượt.
        public void ShowRangedShootPrompt(MonsterStats boss, int roomDistance, Action onConfirmShoot, Action onDismiss)
        {
            // Bảo đảm View UI đã tồn tại.
            EnsureUIViews();
            // Mở bảng xác nhận bắn tầm xa nếu có; nếu không có thì đóng ngay bằng callback onDismiss.
            if (rangedShootPromptView != null)
            {
                rangedShootPromptView.Show(boss, roomDistance, onConfirmShoot, onDismiss);
            }
            else
            {
                onDismiss?.Invoke();
            }
        }

        // Thử hiển thị toast mô tả cốt truyện (lore) nếu đây là lần đầu tiên người chơi bước vào phòng này.
        public bool TryShowFirstVisitRoomLore(string roomName)
        {
            // Tên phòng rỗng thì không làm gì.
            if (string.IsNullOrWhiteSpace(roomName))
                return false;

            // Chuẩn hóa tên phòng để so khớp không bị sai do khoảng trắng hay dấu/chữ hoa.
            string normalized = NormalizeRoomKey(roomName);
            // Nếu phòng này đã từng hiển thị lore rồi thì bỏ qua.
            if (visitedLoreRooms.Contains(normalized))
                return false;

            // Tra cứu nội dung lore của phòng; không có mô tả thì không bật toast.
            string desc = ResolveRoomLoreDescription(roomName);
            if (string.IsNullOrEmpty(desc))
                return false;

            // Đánh dấu đã ghé phòng, đổi tiêu đề sang tiếng Việt in hoa và hiện toast trong 4.2 giây.
            visitedLoreRooms.Add(normalized);
            string vnTitle = VietnameseLocalization.GetRoomDisplayName(roomName).ToUpperInvariant();
            ShowLoreToast(vnTitle, desc, 4.2f);
            return true;
        }

        // Gán danh sách RoomDataSO làm nguồn tra cứu mô tả lore cho các phòng.
        public void SetRoomLoreCatalog(RoomDataSO[] catalog)
        {
            roomLoreCatalog = catalog;
        }

        // Tìm mô tả lore của phòng theo tên: ưu tiên catalog đã gán trên Inspector, dự phòng quét asset trong Editor.
        public string ResolveRoomLoreDescription(string roomName)
        {
            // Nếu tên phòng trống thì trả chuỗi rỗng.
            if (string.IsNullOrWhiteSpace(roomName))
                return "";

            // Chuẩn hóa tên cần tìm để so khớp với dữ liệu RoomDataSO.
            string targetKey = NormalizeRoomKey(roomName);
            // Duyệt mảng roomLoreCatalog nếu đã được thiết lập.
            if (roomLoreCatalog != null)
            {
                foreach (RoomDataSO data in roomLoreCatalog)
                {
                    // Bỏ qua phần tử null hoặc chưa đặt tên phòng.
                    if (data == null || string.IsNullOrWhiteSpace(data.roomName))
                        continue;

                    // Trùng khóa tên phòng và có mô tả hợp lệ thì trả về ngay.
                    if (NormalizeRoomKey(data.roomName) == targetKey && !string.IsNullOrWhiteSpace(data.description))
                        return data.description;
                }
            }

#if UNITY_EDITOR
            // Dự phòng trong Unity Editor: tìm tất cả asset RoomDataSO nằm trong thư mục dữ liệu phòng.
            string[] guids = UnityEditor.AssetDatabase.FindAssets("t:RoomDataSO", new[] { "Assets/_Game/Data/Rooms" });
            foreach (string guid in guids)
            {
                // Tải từng RoomDataSO theo GUID để so khớp khóa tên phòng.
                string path = UnityEditor.AssetDatabase.GUIDToAssetPath(guid);
                RoomDataSO data = UnityEditor.AssetDatabase.LoadAssetAtPath<RoomDataSO>(path);
                if (data != null && !string.IsNullOrWhiteSpace(data.roomName) &&
                    NormalizeRoomKey(data.roomName) == targetKey && !string.IsNullOrWhiteSpace(data.description))
                {
                    return data.description;
                }
            }
#endif
            // Không tìm thấy mô tả phù hợp thì trả chuỗi rỗng.
            return "";
        }

        // Chuẩn hóa tên phòng thành khóa thống nhất thông qua lớp địa phương hóa tiếng Việt.
        private static string NormalizeRoomKey(string name)
        {
            return VietnameseLocalization.NormalizeRoomKey(name);
        }

        // Cập nhật phần chỉ số (bao gồm số bước đi còn lại) khi SpeedPoints thay đổi.
        private void HandleSpeedPointsChanged(int points) => UpdateStatsUI();
        // Cập nhật thanh tiêu đề khi đổi pha trong lượt (người chơi / quái).
        private void HandleTurnChanged(TurnPhase phase) => UpdateHeaderUI();
        // Cập nhật thanh tiêu đề khi sang số lượt mới.
        private void HandleTurnNumberChanged(int turn) => UpdateHeaderUI();

        // Xử lý khi pha Ám Ảnh bùng phát: gắn boss, báo banner, làm mới UI và tự mở Sổ Nhiệm Vụ với hiệu ứng lật trang.
        private void HandleHauntTriggered(ScenarioType scenario)
        {
            // Gắn sự kiện theo dõi boss mới vừa xuất hiện.
            BindActiveBossEvents();
            // Đổi tên kịch bản sang tiếng Việt và bật banner cảnh báo lớn trong 5.5 giây.
            string scenVn = VietnameseLocalization.GetScenarioDisplayName(scenario);
            ShowBanner($"ÁM ẢNH BÙNG PHÁT!\nKịch bản: {scenVn}\nHãy sống sót và hoàn thành nhiệm vụ!", 5.5f);
            // Cập nhật tiêu đề (chuyển sang hiển thị lượt) và chỉ số HUD.
            UpdateHeaderUI();
            UpdateStatsUI();

            // Làm mới chỉ báo khoảng cách boss và minimap.
            if (bossProximityView != null)
                bossProximityView.RefreshIndicator();
            if (minimapView != null)
                minimapView.RefreshMinimap();

            // Tự mở Sổ Nhiệm Vụ một lần duy nhất khi chuyển sang Ám Ảnh kèm hiệu ứng lật sang nhiệm vụ boss mới.
            // Nếu khay xúc xắc di chuyển Lượt 1 vừa mở ngay trước OnHauntTriggered thì dữ liệu vẫn giữ trong
            // pendingTurnMovementRoll và sẽ tự chạy ngay sau khi người chơi đóng Sổ Nhiệm Vụ.
            if (Application.isPlaying && !hasAutoOpenedHauntQuest && questBookView != null)
            {
                hasAutoOpenedHauntQuest = true;
                // Nếu đang có khay tung xúc xắc của bước đi đầu lượt mở dở thì đánh dấu chờ hiển thị lại.
                if (diceTrayView != null && diceTrayView.IsShowing && !string.IsNullOrEmpty(pendingTurnMovementRoll.title))
                {
                    pendingTurnMovementRoll.hasPending = true;
                }
                // Ẩn tạm khay xúc xắc mà không kích hoạt callback rồi lật mở Sổ Nhiệm Vụ.
                if (diceTrayView != null) diceTrayView.Hide(invokePendingCallback: false);
                questBookView.Show(QuestBookTab.MainQuest, animateFlip: true);
            }
        }

        // Hiện banner manh mối kịch bản trong 6.5 giây và lưu lại vào nhật ký thư viện.
        private void HandleScenarioClueRevealed(string clue)
        {
            ShowBanner(clue, 6.5f);
            QuestJournalManager.Instance?.RecordLibraryClue(clue);
        }

        // Kiểm tra có cần trì hoãn màn hình Thắng/Thua để nhường cho khay xúc xắc hoặc nhịp diễn hoạt giao tranh không.
        private bool ShouldDeferEndRevealForCombat()
        {
            // Ngoài Play Mode (ví dụ edit/test) thì không bao giờ trì hoãn UI kết thúc.
            if (!Application.isPlaying)
                return false;

            // Đang thực thi trận đấu xúc xắc trong Play Mode thì chờ.
            if (DiceCombatSystem.Instance != null && DiceCombatSystem.Instance.IsExecutingPlayModeDuel)
                return true;

            // Cờ chủ động trì hoãn cho nhịp diễn hoạt kết thúc trận đang bật thì chờ.
            if (deferEndModalForCombatBeat)
                return true;

            // Khay xúc xắc vẫn đang hiển thị trên màn hình thì chờ.
            if (diceTrayView != null && diceTrayView.IsShowing)
                return true;

            // Bộ điều khiển phản hồi chiến đấu (đạn bay, chém, đẩy lùi...) đang phát thì chờ.
            if (CombatFeedbackController.Instance != null && CombatFeedbackController.Instance.IsPlayingBeat)
                return true;

            // Không có diễn hoạt nào đang chạy -> có thể hiện màn hình kết thúc ngay.
            return false;
        }

        // Xử lý sự kiện Thua cuộc (Game Over): hủy lượt tung xúc xắc chờ và quyết định hiện ngay hay chờ sau combat.
        private void HandleGameOverTriggered(string msg)
        {
            // Xóa lượt tung xúc xắc di chuyển đang chờ (nếu có) và lưu lý do thua.
            pendingTurnMovementRoll = default;
            gameOverReason = msg;

            // Nếu đang dở pha giao chiến thì đánh dấu chờ diễn hoạt xong mới bật màn hình thua.
            if (ShouldDeferEndRevealForCombat())
            {
                pendingGameOverRevealAfterCombat = true;
                return;
            }

            // Hiện ngay màn hình Game Over.
            RevealGameOverOverlayNow();
        }

        // Đóng toàn bộ modal khác, phát âm thanh thua và bật ngay giao diện Game Over.
        private void RevealGameOverOverlayNow()
        {
            // Xóa cờ chờ, đóng mọi modal tương tác, menu tạm dừng và chỉ báo boss.
            pendingGameOverRevealAfterCombat = false;
            CloseAllInteractiveModals();
            if (pauseMenuView != null) pauseMenuView.Close();
            if (bossProximityView != null) bossProximityView.HideAll();

            // Quy tắc bắt buộc: khi Game Over (Thua), tuyệt đối không được hiện hình ảnh Victory của Boss.
            if (victoryBossModalView != null) victoryBossModalView.HideAll();

            // Phát hiệu ứng âm thanh thua cuộc trong Play Mode.
            if (Application.isPlaying)
            {
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_GameOver_Sting);
            }

            // Bật panel Game Over cũ (nếu dùng) và panel Game Over trên HUD chính kèm tùy chọn hồi sinh ở điểm lưu.
            if (gameOverPanel != null) gameOverPanel.SetActive(true);
            if (hudView != null)
            {
                bool hasSetpoint = GameManager.Instance != null && GameManager.Instance.HasSetpoint;
                hudView.ShowGameOver(true, gameOverReason, hasSetpoint);
            }
        }

        // Đồng bộ trạng thái bật/tắt các modal, màn hình thắng/thua và chỉ báo boss khi GamePhase thay đổi.
        private void HandleGamePhaseChanged(GamePhase phase)
        {
            // Khi quay về pha Khám Phá hoặc Ám Ảnh thì dọn sạch trạng thái giao chiến cũ.
            if (phase == GamePhase.Exploration || phase == GamePhase.Haunt)
            {
                showDuelResult = false;
                duelResultTimer = 0f;
                if (diceDuelModalView != null) diceDuelModalView.Hide();
                if (diceTrayView != null) diceTrayView.Hide(invokePendingCallback: false);
                if (rangedShootPromptView != null) rangedShootPromptView.HideSilently();
            }

            // Nếu không còn ở pha Thua thì ẩn các panel Game Over.
            if (phase != GamePhase.GameOver)
            {
                if (gameOverPanel != null) gameOverPanel.SetActive(false);
                if (hudView != null) hudView.ShowGameOver(false);
            }

            // Nếu không còn ở pha Thắng thì dừng coroutine trễ (nếu có) và ẩn toàn bộ giao diện Victory.
            if (phase != GamePhase.Victory)
            {
                if (victoryRevealCoroutine != null)
                {
                    StopCoroutine(victoryRevealCoroutine);
                    victoryRevealCoroutine = null;
                }
                victoryOverlayReady = false;
                if (victoryPanel != null) victoryPanel.SetActive(false);
                if (hudView != null) hudView.ShowVictory(false);
                if (victoryBossModalView != null) victoryBossModalView.HideAll();
            }

            // Chỉ gắn boss và hiện chỉ báo khoảng cách khi đang ở pha Ám Ảnh; các pha khác thì ẩn đi.
            if (phase == GamePhase.Haunt)
            {
                BindActiveBossEvents();
                if (bossProximityView != null) bossProximityView.RefreshIndicator();
            }
            else if (bossProximityView != null)
            {
                bossProximityView.HideAll();
            }

            // Cập nhật lại thanh tiêu đề theo giai đoạn mới.
            UpdateHeaderUI();
        }

        // Xử lý sự kiện Chiến Thắng: lưu lý do, trì hoãn nếu đang combat hoặc chờ thêm delay trước khi bật màn hình thắng.
        private void HandleVictoryTriggered(string msg)
        {
            // Xóa lượt tung xúc xắc đang chờ và lưu lý do chiến thắng nếu truyền vào không rỗng.
            pendingTurnMovementRoll = default;
            if (!string.IsNullOrEmpty(msg))
            {
                victoryReason = msg;
            }

            // Nếu vẫn còn diễn hoạt combat chưa xong thì đánh dấu chờ kết thúc rồi mới bật màn hình thắng.
            if (ShouldDeferEndRevealForCombat())
            {
                pendingVictoryRevealAfterCombat = true;
                return;
            }

            // Đóng toàn bộ modal tương tác, menu tạm dừng và chỉ báo khoảng cách boss.
            CloseAllInteractiveModals();
            if (pauseMenuView != null) pauseMenuView.Close();
            if (bossProximityView != null) bossProximityView.HideAll();

            // Đọc thời gian chờ trước khi bật UI chiến thắng từ GameManager (nếu có).
            float delay = GameManager.Instance != null ? GameManager.Instance.VictoryUiDelaySeconds : 0f;

            // Hủy coroutine chờ cũ trước khi tạo coroutine mới.
            if (victoryRevealCoroutine != null)
            {
                StopCoroutine(victoryRevealCoroutine);
                victoryRevealCoroutine = null;
            }

            // Nếu có độ trễ trong Play Mode thì hiện banner lý do chiến thắng trước rồi chờ coroutine bật modal.
            if (delay > 0f && Application.isPlaying && gameObject.activeInHierarchy)
            {
                victoryOverlayReady = false;
                if (!string.IsNullOrEmpty(victoryReason))
                {
                    ShowBanner(victoryReason, Mathf.Max(4.5f, delay + 2.5f));
                }
                victoryRevealCoroutine = StartCoroutine(RevealVictoryOverlayAfterDelay(delay));
            }
            else
            {
                // Không có độ trễ thì bật màn hình chiến thắng ngay.
                RevealVictoryOverlayNow();
            }
        }

        // Coroutine đợi một khoảng thời gian thực rồi mới bật màn hình Chiến Thắng (nếu game vẫn ở pha Victory).
        private IEnumerator RevealVictoryOverlayAfterDelay(float delay)
        {
            // Chờ theo thời gian thực để không bị đứng nếu Time.timeScale = 0.
            yield return new WaitForSecondsRealtime(delay);
            victoryRevealCoroutine = null;
            // Kiểm tra lại pha game hiện tại còn đúng là Victory không rồi mới hiển thị overlay.
            if (GameManager.Instance != null && GameManager.Instance.CurrentPhase == GamePhase.Victory)
            {
                RevealVictoryOverlayNow();
            }
        }

        // Phát âm thanh chiến thắng và bật màn hình Victory (ưu tiên artwork riêng theo boss).
        private void RevealVictoryOverlayNow()
        {
            // Tắt cờ chờ, bật cờ đã sẵn sàng hiển thị màn hình thắng và xác định kịch bản boss để chọn tranh minh họa.
            pendingVictoryRevealAfterCombat = false;
            victoryOverlayReady = true;
            ScenarioType activeScenario = ResolveVictoryScenario();

            // Phát âm thanh chiến thắng khi đang ở Play Mode.
            if (Application.isPlaying)
            {
                AudioManager.Instance?.PlaySfx(SoundId.Sfx_Victory_Sting);
            }

            // Ưu tiên hiển thị modal chiến thắng theo boss (ẩn panel Victory cũ để tránh chồng nhau).
            if (victoryBossModalView != null)
            {
                if (hudView != null) hudView.ShowVictory(false);
                if (victoryPanel != null) victoryPanel.SetActive(false);
                victoryBossModalView.ShowForScenario(activeScenario, victoryReason);
            }
            else
            {
                // Dự phòng khi không có victoryBossModalView: bật panel Victory cũ và trên HUD.
                if (victoryPanel != null) victoryPanel.SetActive(true);
                if (hudView != null) hudView.ShowVictory(true, victoryReason);
            }
        }

        // Suy luận kịch bản boss đã chiến thắng từ ScenarioManager, boss đã spawn hoặc từ khóa trong lý do chiến thắng.
        private ScenarioType ResolveVictoryScenario()
        {
            // Ưu tiên lấy trực tiếp từ ScenarioManager nếu đã có kịch bản hoạt động.
            if (ScenarioManager.Instance != null && ScenarioManager.Instance.ActiveScenario != ScenarioType.None)
                return ScenarioManager.Instance.ActiveScenario;

            // Nếu không có thì suy ra từ loại boss do HauntSpawnManager đã triệu hồi.
            if (HauntSpawnManager.Instance != null && HauntSpawnManager.Instance.SpawnedBoss != null)
            {
                return HauntSpawnManager.Instance.SpawnedBoss.Type == MonsterType.Ghost
                    ? ScenarioType.Ghost
                    : ScenarioType.Maniac;
            }

            // Nếu vẫn chưa rõ thì dò từ khóa liên quan tới Ác Linh / Phòng Gương trong chuỗi lý do chiến thắng.
            if (!string.IsNullOrEmpty(victoryReason) &&
                (victoryReason.IndexOf("Ác Linh", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 victoryReason.IndexOf("Phòng Gương", StringComparison.OrdinalIgnoreCase) >= 0 ||
                 victoryReason.IndexOf("Ghost", StringComparison.OrdinalIgnoreCase) >= 0))
            {
                return ScenarioType.Ghost;
            }

            // Mặc định trả về kịch bản Tên Điên (Maniac).
            return ScenarioType.Maniac;
        }

        // Đếm ngược thời gian hiển thị và tự ẩn/làm mờ dần banner, toast lore và hộp kết quả đấu xúc xắc mỗi frame.
        private void Update()
        {
            // Giảm thời gian sống của banner; khi hết giờ thì xóa thông báo trên HUD.
            if (bannerTimer > 0f)
            {
                bannerTimer -= Time.deltaTime;
                if (bannerTimer <= 0f)
                {
                    lastBannerMessage = "";
                    if (hudView != null) hudView.SetBanner("");
                }
            }

            // Giảm thời gian sống của toast lore; ẩn hẳn khi hết giờ hoặc tính alpha mờ vào/ra khi còn hiệu lực.
            if (loreToastTimer > 0f)
            {
                loreToastTimer -= Time.deltaTime;
                if (loreToastTimer <= 0f)
                {
                    lastLoreToastTitle = "";
                    lastLoreToastBody = "";
                    if (hudView != null) hudView.HideLoreToast();
                }
                else if (hudView != null)
                {
                    // Mờ dần vào trong 0.30 giây đầu và mờ dần ra trong 0.55 giây cuối.
                    float elapsed = loreToastDuration - loreToastTimer;
                    float fadeIn = Mathf.Clamp01(elapsed / 0.30f);
                    float fadeOut = Mathf.Clamp01(loreToastTimer / 0.55f);
                    float alpha = Mathf.Min(fadeIn, fadeOut);
                    hudView.SetLoreToast(lastLoreToastTitle, lastLoreToastBody, alpha);
                }
            }

            // Đếm ngược thời gian hiển thị bảng tóm tắt kết quả giao chiến xúc xắc cũ.
            if (duelResultTimer > 0f)
            {
                duelResultTimer -= Time.deltaTime;
                if (duelResultTimer <= 0f)
                {
                    showDuelResult = false;
                    if (diceDuelModalView != null) diceDuelModalView.Hide();
                }
            }
        }

        // Hiển thị thông báo banner ngắn hạn trên HUD trong khoảng thời gian duration giây.
        public void ShowBanner(string message, float duration = 4.5f)
        {
            // Lưu nội dung (để OnGUI dự phòng cũng vẽ được) và đặt lại bộ đếm thời gian.
            lastBannerMessage = message;
            bannerTimer = duration;
            // Đẩy nội dung lên HUDCanvasView nếu đã tồn tại.
            if (hudView != null)
            {
                hudView.SetBanner(message);
            }
        }

        // Hiển thị thông báo lore phòng (toast) ở giữa đáy màn hình, đồng thời ẩn hộp thoại khám phá để khỏi chồng nhau.
        public void ShowLoreToast(string title, string body, float duration = 4.2f)
        {
            // Giữ vùng giữa đáy màn hình gọn gàng: không bao giờ để RoomDiscoveryDialogueView đè lên LoreToastPanel.
            if (roomDiscoveryDialogueView != null && roomDiscoveryDialogueView.IsShowing)
            {
                roomDiscoveryDialogueView.Hide();
            }

            // Chống null cho tiêu đề/nội dung và ép thời lượng tối thiểu 1 giây.
            lastLoreToastTitle = title ?? "";
            lastLoreToastBody = body ?? "";
            loreToastDuration = Mathf.Max(1.0f, duration);
            loreToastTimer = loreToastDuration;
            // Hiển thị ngay với độ mờ alpha = 1 trên HUD.
            if (hudView != null)
            {
                hudView.SetLoreToast(lastLoreToastTitle, lastLoreToastBody, 1f);
            }
        }

        private void HandleDuelCompleted(DuelResult result) // Xử lý hiển thị kết quả và thông báo sau khi kết thúc một pha giao chiến.
        {
            lastDuelResult = result; // Lưu kết quả trận đấu vừa diễn ra để giao diện có thể vẽ lại.
            showDuelResult = true; // Bật cờ cho phép hiển thị bảng tóm tắt kết quả giao chiến.
            duelResultTimer = 4.0f; // Đặt thời gian đếm ngược hiển thị thông báo kết quả là 4 giây.

            bool lethalOutcome = result.monsterDefeated || result.playerDefeated; // Kiểm tra xem trận giao chiến vừa rồi có làm quái hoặc người chơi gục không.
            bool gameEnded = GameManager.Instance != null && // Bắt đầu kiểm tra xem ván chơi đã kết thúc hẳn hay chưa.
                             (GameManager.Instance.CurrentPhase == GamePhase.GameOver || // Kiểm tra trạng thái hiện tại của game có phải là Thua cuộc (GameOver) không.
                              GameManager.Instance.CurrentPhase == GamePhase.Victory); // Hoặc trạng thái game đã chuyển sang Chiến thắng (Victory) hay chưa.

            if (!gameEnded || lethalOutcome) // Chỉ hiện banner kết quả nếu game chưa kết thúc hoặc có bên bị hạ gục.
            {
                ShowBanner(result.message, 4.0f); // Hiện thanh banner thông báo diễn biến trận đấu lên màn hình trong 4 giây.
            }

            // Luồng diễn hoạt giao chiến 2 nhịp:
            // Nhịp 1: Hiện khay xúc xắc 3/4 isometric (ngay cả đòn kết liễu để lượt tung cuối không bao giờ bị cắt ngang).
            // Nhịp 2: Khi khay xúc xắc đóng, chạy hoạt ảnh hành động trên bản đồ (vệt đạn/chém/đẩy lùi/tan biến) rồi mới bật Victory/Game Over nếu chí mạng.
            if (diceTrayView != null && Application.isPlaying && (!gameEnded || lethalOutcome))
            {
                // Chỉ trì hoãn màn hình kết thúc trận khi kết quả có bên tử vong.
                deferEndModalForCombatBeat = lethalOutcome;
                // Đánh lén hoặc đòn kết liễu thì tự đóng khay sau 1.45 giây; giao tranh thường chờ người chơi đóng.
                float autoDismiss = (result.isAmbush || lethalOutcome) ? 1.45f : 0f;
                diceTrayView.ShowDuelRoll(
                    result,
                    autoDismissSeconds: autoDismiss,
                    onFinished: () => OnDuelTrayClosedPlayActionBeat(result),
                    interactivePlayerThrow: true);
                return;
            }

            // Dự phòng dùng modal đấu xúc xắc cũ khi không có khay xúc xắc mới hoặc không ở Play Mode (và game chưa kết thúc).
            if (!gameEnded && diceDuelModalView != null && (!Application.isPlaying || diceTrayView == null))
            {
                diceDuelModalView.ShowDuel(result);
            }
        }

        // Nhịp 2 sau khi khay xúc xắc giao tranh đóng: phát diễn hoạt hành động trên bản đồ rồi hoàn tất trình chiếu.
        private void OnDuelTrayClosedPlayActionBeat(DuelResult result)
        {
            // Nếu có CombatFeedbackController trong Play Mode thì chạy hoạt ảnh phản hồi trước rồi gọi FinishDuelPresentation.
            if (CombatFeedbackController.Instance != null && Application.isPlaying)
            {
                CombatFeedbackController.Instance.PlayDuelActionBeat(result, () => FinishDuelPresentation(result));
            }
            else
            {
                // Nếu không có controller diễn hoạt thì hoàn tất ngay.
                FinishDuelPresentation(result);
            }
        }

        // Kết thúc chuỗi trình chiếu giao tranh: nhả cờ trì hoãn và bật màn hình Thắng/Thua nếu đang chờ.
        private void FinishDuelPresentation(DuelResult result)
        {
            // Tắt cờ trì hoãn màn hình kết thúc trận.
            deferEndModalForCombatBeat = false;
            // Lấy giai đoạn game hiện tại (mặc định Exploration nếu thiếu GameManager).
            GamePhase curPhase = GameManager.Instance != null ? GameManager.Instance.CurrentPhase : GamePhase.Exploration;

            // Ưu tiên bật màn hình Chiến Thắng nếu đang chờ hoặc game đã chuyển sang Victory mà modal chưa sẵn sàng.
            if (pendingVictoryRevealAfterCombat || (curPhase == GamePhase.Victory && !victoryOverlayReady))
            {
                CloseAllInteractiveModals();
                if (pauseMenuView != null) pauseMenuView.Close();
                if (bossProximityView != null) bossProximityView.HideAll();
                RevealVictoryOverlayNow();
            }
            // Ngược lại, nếu đang chờ hoặc game đã sang Game Over thì bật màn hình Thua.
            else if (pendingGameOverRevealAfterCombat || curPhase == GamePhase.GameOver)
            {
                RevealGameOverOverlayNow();
            }
        }

        // Làm mới toàn bộ các phần giao diện: tiêu đề, chỉ số, túi đồ, minimap và chỉ báo khoảng cách boss.
        public void RefreshAllUI()
        {
            UpdateHeaderUI();
            UpdateStatsUI();
            UpdateInventoryUI();
            if (minimapView != null) minimapView.RefreshMinimap();
            if (bossProximityView != null) bossProximityView.RefreshIndicator();
        }

        // Cập nhật tên phòng hiện tại, giai đoạn game và hướng dẫn phím/lượt trên thanh tiêu đề.
        public void UpdateHeaderUI()
        {
            // Dùng tracker đã cache; nếu chưa có thì tìm trực tiếp trong scene.
            PlayerRoomTracker tracker = boundRoomTracker != null ? boundRoomTracker : FindAnyObjectByType<PlayerRoomTracker>();
            GameManager gm = GameManager.Instance;
            TurnManager tm = TurnManager.Instance;

            // Lấy khóa tên phòng hiện tại (mặc định Sảnh Chính "Foyer" nếu chưa xác định).
            string currentRoomKey = tracker != null && tracker.CurrentRoom != null ? tracker.CurrentRoom.roomName : "Foyer";
            // Dịch giai đoạn game sang tiếng Việt (mặc định "Khám Phá").
            string phaseVn = gm != null ? VietnameseLocalization.GetGamePhaseDisplayName(gm.CurrentPhase) : "Khám Phá";
            // Trong pha Ám Ảnh thì hiện số lượt và pha lượt hiện tại; pha Khám Phá thì hiện bảng phím điều khiển cơ bản.
            string turnInfo = tm != null && gm != null && gm.CurrentPhase == GamePhase.Haunt
                ? $"Lượt {tm.TurnNumber} ({VietnameseLocalization.GetTurnPhaseDisplayName(tm.CurrentPhase)}) [Space: Qua Lượt | Tab: Sổ | M: Map]"
                : "WASD: Đi | E: Tương tác | R: Xoay | Tab: Sổ | M: Map";

            // Cập nhật TMP_Text cũ nếu scene còn gán.
            if (turnText != null)
            {
                turnText.text = $"{phaseVn} | {turnInfo}";
            }

            // Cập nhật thanh tiêu đề trên HUD chính.
            if (hudView != null)
            {
                hudView.RefreshHeader(currentRoomKey, $"{phaseVn}  |  {turnInfo}");
            }
        }

        // Cập nhật chỉ số nhân vật, số bước còn lại và thanh Sức Mạnh Linh Hồn của boss Ác Linh (nếu đang tồn tại).
        public void UpdateStatsUI()
        {
            // Lấy PlayerStats, PlayerRoomTracker (ưu tiên cache) và InventoryManager.
            PlayerStats stats = boundPlayerStats != null ? boundPlayerStats : FindAnyObjectByType<PlayerStats>();
            PlayerRoomTracker tracker = boundRoomTracker != null ? boundRoomTracker : FindAnyObjectByType<PlayerRoomTracker>();
            InventoryManager inv = InventoryManager.Instance;

            // Cập nhật dòng chỉ số TMP kiểu cũ nếu còn dùng.
            if (statsText != null && stats != null)
            {
                statsText.text = $"SỨC MẠNH: {stats.Might} | TINH THẦN: {stats.Sanity} | TỐC ĐỘ: {stats.GetEffectiveSpeed(inv)}";
            }

            // Cập nhật dòng điểm tốc độ / bước đi TMP kiểu cũ nếu còn dùng.
            if (speedText != null && tracker != null)
            {
                speedText.text = $"TỐC ĐỘ: {tracker.SpeedPoints}";
            }

            // Cập nhật khối chỉ số trên HUD chính và kiểm tra thanh linh lực của boss Ác Linh.
            if (hudView != null)
            {
                hudView.RefreshStats(stats, tracker, inv);

                // Ưu tiên lấy boss từ HauntSpawnManager; chưa có thì quét scene tìm boss loại Ghost.
                var boss = HauntSpawnManager.Instance != null ? HauntSpawnManager.Instance.SpawnedBoss : null;
                if (boss == null)
                {
                    foreach (var m in FindObjectsByType<MonsterStats>(FindObjectsInactive.Exclude))
                    {
                        if (m != null && m.Type == MonsterType.Ghost)
                        {
                            boss = m;
                            break;
                        }
                    }
                }

                // Nếu tìm thấy boss Ác Linh thì bảo đảm gắn listener vào đúng boss rồi cập nhật thanh linh lực (trên 5).
                if (boss != null && boss.Type == MonsterType.Ghost)
                {
                    if (boundBoss != boss)
                    {
                        if (boundBoss != null)
                        {
                            boundBoss.OnSoulPowerChanged -= HandleSoulPowerChanged;
                            boundBoss.OnRoomChanged -= HandleBossRoomChanged;
                        }
                        boundBoss = boss;
                        boundBoss.OnSoulPowerChanged += HandleSoulPowerChanged;
                        boundBoss.OnRoomChanged += HandleBossRoomChanged;
                    }

                    hudView.RefreshGhostSoulPower(boss.SoulPower, 5);
                }
                else
                {
                    // Không phải boss Ác Linh (hoặc chưa xuất hiện) thì ẩn thanh Sức Mạnh Linh Hồn.
                    hudView.SetGhostSoulPowerVisible(false);
                }
            }
        }

        // Cập nhật số lượng vật phẩm, trạng thái súng/đạn lên nhãn TMP cũ và HUD chính.
        public void UpdateInventoryUI()
        {
            InventoryManager inv = InventoryManager.Instance;
            // Cập nhật text túi đồ cũ nếu có.
            if (inventoryText != null && inv != null)
            {
                string ammoLabel = inv.HasGun ? "VÔ HẠN" : "0";
                inventoryText.text = $"VẬT PHẨM: {inv.ItemCount} | ĐẠN: {ammoLabel}";
            }

            // Làm mới phần hiển thị túi đồ trên HUD chính.
            if (hudView != null)
            {
                hudView.RefreshInventory(inv);
            }
        }

        // =========================================================
        // GIAO DIỆN DỰ PHÒNG RUNTIME BẰNG ONGUI (DÙNG KHI CHƯA CÓ PREFAB CANVAS TRONG SCENE)
        // =========================================================

        // Vẽ giao diện dự phòng bằng OnGUI cho HUD, kết quả đấu xúc xắc, Game Over và Victory khi thiếu Canvas View.
        private void OnGUI()
        {
            // Thu thập các tham chiếu cần thiết để vẽ thông tin trạng thái hiện tại.
            PlayerStats stats = boundPlayerStats != null ? boundPlayerStats : FindAnyObjectByType<PlayerStats>();
            PlayerRoomTracker tracker = boundRoomTracker != null ? boundRoomTracker : FindAnyObjectByType<PlayerRoomTracker>();
            InventoryManager inv = InventoryManager.Instance;
            GameManager gm = GameManager.Instance;
            TurnManager tm = TurnManager.Instance;

            // Style chữ nhỏ màu xanh lơ dùng chung cho các dòng phụ và lý do thắng/thua.
            GUIStyle smallStyle = new GUIStyle(GUI.skin.label)
            {
                fontSize = 11,
                normal = { textColor = Color.cyan }
            };

            // Nếu scene không có HUDCanvasView thì tự vẽ bảng thông tin HUD góc trên trái và banner giữa màn hình.
            if (hudView == null)
            {
                // Tìm boss Ác Linh hiện hành (nếu có) để hiển thị thêm dòng Sức Mạnh Linh Hồn.
                MonsterStats ghostBoss = boundBoss != null && boundBoss.Type == MonsterType.Ghost
                    ? boundBoss
                    : (HauntSpawnManager.Instance != null && HauntSpawnManager.Instance.SpawnedBoss != null && HauntSpawnManager.Instance.SpawnedBoss.Type == MonsterType.Ghost
                        ? HauntSpawnManager.Instance.SpawnedBoss
                        : null);

                // Tăng chiều cao hộp HUD nếu cần chứa thêm dòng linh lực boss.
                int boxHeight = (ghostBoss != null) ? 128 : 105;

                // Vẽ khung nền HUD góc trên trái.
                GUI.Box(new Rect(10, 10, 500, boxHeight), "");

                // Style tiêu đề phòng màu vàng đậm.
                GUIStyle titleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = Color.yellow }
                };

                // Style chỉ số nhân vật màu trắng đậm.
                GUIStyle statStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    normal = { textColor = Color.white }
                };

                // Vẽ tên trò chơi và tên phòng hiện tại đã Việt hóa.
                string currentRoomName = tracker != null && tracker.CurrentRoom != null
                    ? VietnameseLocalization.GetRoomDisplayName(tracker.CurrentRoom.roomName)
                    : "Sảnh Chính";
                GUI.Label(new Rect(20, 14, 480, 24), $"DINH THỰ MA ÁM  |  Phòng: [{currentRoomName}]", titleStyle);

                // Nếu có PlayerStats thì vẽ Sức Mạnh, Tinh Thần, Tốc Độ thực tế và số bước đi còn lại.
                if (stats != null)
                {
                    GUI.Label(new Rect(20, 38, 480, 22),
                        $"Sức Mạnh: {stats.Might}   Tinh Thần: {stats.Sanity}   Tốc Độ: {stats.GetEffectiveSpeed(inv)}   |   Bước còn: {(tracker != null ? tracker.SpeedPoints : 0)}",
                        statStyle);
                }

                // Tóm tắt trạng thái túi đồ và trang bị hiện tại của người chơi.
                int itemsCount = inv != null ? inv.ItemCount : 0;
                bool hasGun = inv != null && inv.HasGun;
                bool hasArmor = inv != null && inv.HasArmor;
                bool hasShoes = inv != null && inv.HasShoes;

                GUI.Label(new Rect(20, 60, 480, 22),
                    $"Túi đồ: {itemsCount} món | Súng: {(hasGun ? "ĐẠN: VÔ HẠN" : "Không")} | Giáp: {(hasArmor ? "Có" : "Không")} | Giày: {(hasShoes ? "+1 TĐ" : "Không")}",
                    smallStyle);

                // Hiển thị giai đoạn game hiện tại và thông tin lượt hoặc phím điều khiển.
                string phaseText = gm != null ? VietnameseLocalization.GetGamePhaseDisplayName(gm.CurrentPhase) : "Khám Phá";
                string turnInfo = tm != null && gm != null && gm.CurrentPhase == GamePhase.Haunt
                    ? $"Lượt {tm.TurnNumber} ({VietnameseLocalization.GetTurnPhaseDisplayName(tm.CurrentPhase)}) [Space: Qua Lượt]"
                    : "WASD: Đi | E: Tương tác | R: Xoay | Tab: Sổ | M: Map";

                GUI.Label(new Rect(20, 82, 480, 22), $"Giai đoạn: {phaseText} | {turnInfo}", smallStyle);

                // Nếu đang đối đầu boss Ác Linh thì hiển thị thêm dòng Sức Mạnh Linh Hồn (giới hạn 0..5).
                if (ghostBoss != null)
                {
                    int sp = Mathf.Clamp(ghostBoss.SoulPower, 0, 5);
                    GUIStyle ghostStyle = new GUIStyle(GUI.skin.label)
                    {
                        fontSize = 11,
                        fontStyle = FontStyle.Bold,
                        normal = { textColor = new Color(0.25f, 0.95f, 1f) }
                    };
                    GUI.Label(new Rect(20, 104, 480, 20), $"Sức Mạnh Linh Hồn Ác Linh: ({sp}/5)", ghostStyle);
                }

                // Nếu đang có banner thông báo tạm thì vẽ hộp banner ở giữa phía trên màn hình.
                if (!string.IsNullOrEmpty(lastBannerMessage))
                {
                    GUIStyle bannerStyle = new GUIStyle(GUI.skin.box)
                    {
                        fontSize = 14,
                        fontStyle = FontStyle.Bold,
                        alignment = TextAnchor.MiddleCenter,
                        normal = { textColor = Color.yellow }
                    };
                    GUI.Box(new Rect(Screen.width * 0.5f - 250, 120, 500, 70), lastBannerMessage, bannerStyle);
                }
            }

            // Nếu thiếu cả modal đấu xúc xắc cũ và khay xúc xắc mới thì vẽ tạm hộp kết quả giao tranh giữa màn hình.
            if (diceDuelModalView == null && diceTrayView == null && showDuelResult)
            {
                // Đổi màu chữ xanh nếu người chơi thắng, đỏ nếu hòa hoặc thua.
                GUIStyle duelBoxStyle = new GUIStyle(GUI.skin.box)
                {
                    fontSize = 13,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = lastDuelResult.isPlayerWinner ? Color.green : Color.red }
                };
                // Chọn tiêu đề Thắng / Hòa / Thua rồi in điểm tung, chênh lệch, sát thương và trạng thái choáng.
                string duelHeader = lastDuelResult.isPlayerWinner ? "=== THẮNG GIAO TRANH ===" : (lastDuelResult.isTie ? "=== HÒA XÚC XẮC ===" : "=== THUA GIAO TRANH ===");
                GUI.Box(new Rect(Screen.width * 0.5f - 200, Screen.height * 0.5f - 60, 400, 100),
                    $"{duelHeader}\nBạn: {lastDuelResult.playerRoll}  vs  Quái: {lastDuelResult.monsterRoll}\nChênh lệch: {lastDuelResult.delta} | Sát thương: {lastDuelResult.damage}\n{(lastDuelResult.monsterStunned ? "QUÁI BỊ CHOÁNG TRONG NGÕ CỤT!" : "")}",
                    duelBoxStyle);
            }

            // Khi thiếu HUD Canvas và game đang ở trạng thái Thua thì vẽ hộp Game Over kèm các nút chức năng.
            if (hudView == null && gm != null && gm.CurrentPhase == GamePhase.GameOver)
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 200, Screen.height * 0.5f - 110, 400, 220), "");

                // Style tiêu đề thất bại màu đỏ đậm canh giữa.
                GUIStyle goTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 20,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = Color.red }
                };

                // Vẽ tiêu đề và lý do thua cuộc.
                GUI.Label(new Rect(Screen.width * 0.5f - 190, Screen.height * 0.5f - 95, 380, 30), "BẠN ĐÃ THẤT BẠI", goTitleStyle);
                GUI.Label(new Rect(Screen.width * 0.5f - 180, Screen.height * 0.5f - 60, 360, 50), gameOverReason, smallStyle);

                // Chỉ hiển thị nút Hồi Sinh nếu đang có điểm lưu (setpoint).
                if (gm.HasSetpoint)
                {
                    if (GUI.Button(new Rect(Screen.width * 0.5f - 120, Screen.height * 0.5f, 240, 38), "Hồi Sinh Tại Điểm Lưu"))
                    {
                        gm.RestoreSetpointSnapshot();
                    }
                }

                // Nút chơi lại từ đầu.
                if (GUI.Button(new Rect(Screen.width * 0.5f - 120, Screen.height * 0.5f + 48, 240, 38), "Chơi Lại Từ Đầu"))
                {
                    gm.RestartGame();
                }

                // Nút quay về màn hình chính.
                if (GUI.Button(new Rect(Screen.width * 0.5f - 120, Screen.height * 0.5f + 92, 240, 34), "Về Màn Hình Chính"))
                {
                    gm.ReturnToMainMenu();
                }
            }

            // Khi thiếu HUD Canvas, game đã Chiến Thắng và hết độ trễ hiển thị thì vẽ hộp Victory.
            if (hudView == null && gm != null && gm.CurrentPhase == GamePhase.Victory && victoryOverlayReady)
            {
                GUI.Box(new Rect(Screen.width * 0.5f - 200, Screen.height * 0.5f - 90, 400, 215), "");

                // Style tiêu đề chiến thắng màu xanh lá đậm canh giữa.
                GUIStyle vicTitleStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 20,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = Color.green }
                };

                // Vẽ tiêu đề và lý do chiến thắng.
                GUI.Label(new Rect(Screen.width * 0.5f - 190, Screen.height * 0.5f - 75, 380, 30), "CHIẾN THẮNG!", vicTitleStyle);
                GUI.Label(new Rect(Screen.width * 0.5f - 180, Screen.height * 0.5f - 40, 360, 45), victoryReason, smallStyle);

                // Nút chơi lại.
                if (GUI.Button(new Rect(Screen.width * 0.5f - 120, Screen.height * 0.5f + 15, 240, 38), "Chơi Lại"))
                {
                    gm.RestartGame();
                }

                // Nút quay về màn hình chính.
                if (GUI.Button(new Rect(Screen.width * 0.5f - 120, Screen.height * 0.5f + 60, 240, 34), "Về Màn Hình Chính"))
                {
                    gm.ReturnToMainMenu();
                }
            }
        }
    }
}
