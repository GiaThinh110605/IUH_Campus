# Tủ đồ — thay trang phục nhân vật (02/12/2026)

## Mục đích
Thịnh thấy game còn đơn điệu. Thêm phần thưởng sau cốt truyện: người chơi dùng vàng kiếm từ bóng rổ, vườn hoa, đánh quái để mua trang phục mới cho nhân vật. Cho các trò cũ thêm lý do chơi lại và có màn khoe nhân vật khi demo. Bản PC (Minh Nhật).

## Người dùng đã quyết
- **3 bộ đồ mới** + bộ hiện tại (mặc định, miễn phí). Người dùng tự làm trong VRoid Studio: mở lại project nhân vật cũ, chỉ đổi quần áo, giữ mặt/chiều cao/vóc dáng, xuất VRM 1.0 mỗi bộ một file.
- **Mua bằng vàng.** Chỉ mua/mở Tủ đồ khi đã xong cốt truyện (`IUHStoryDirector.IsFreeRoam`).
- **Không đặt chỗ nào trên campus**: bấm **R** ở đâu cũng mở Tủ đồ.
- Trong Tủ đồ: nhân vật đứng yên quay mặt ra, camera vòng ra trước, kéo chuột xoay nhân vật; `◀ ▶` (A/D, mũi tên) thử từng bộ, nhân vật mặc thử ngay; `[E]` Mua / Mặc; `[Esc]` thoát.
- **Cách đổi đồ: thay cả model** (mỗi bộ một prefab từ file .vrm).

## Cách chơi chi tiết (Claude đề xuất, người dùng đã xem)
- Chưa xong cốt truyện: bấm R → thông báo ngắn "Hoàn thành cốt truyện để mở Tủ đồ".
- Không mở được khi: đang match-3, đang tập kích, đang chơi bóng rổ, đang mở cửa hàng/hội thoại/bảng khác. Tập kích bắt đầu giữa chừng → tự thoát Tủ đồ.
- Bảng dưới màn hình: tên bộ, giá, vàng hiện có, nút `[E]` theo trạng thái:
  - chưa có + đủ vàng → **Mua (giá)**; trừ vàng, mặc luôn;
  - chưa có + thiếu vàng → **Không đủ vàng** (mờ, bấm không làm gì);
  - đã có, đang mặc bộ khác → **Mặc**;
  - đang mặc → **Đang mặc**.
- Esc: nhân vật trở lại bộ đang mặc thật (bộ xem thử chưa mua không giữ lại), camera và điều khiển trả lại như cũ.
- Giá tạm: 80 / 120 / 150 vàng (chỉnh khi playtest). Tham chiếu: 1 lượt bóng rổ tối đa 35, tưới vườn 10.
- Lưu: bộ đã mua và bộ đang mặc trong PlayerPrefs (`IUH_WARDROBE_OWNED`, `IUH_WARDROBE_WORN`). Vào game lại → mặc đúng bộ đã chọn ngay từ đầu.
- Chơi lại cốt truyện từ đầu (`ResetStory`) không xóa đồ đã mua; vẫn mặc bộ đang chọn, chỉ Tủ đồ khóa lại tới khi xong cốt truyện lần nữa (quyết định của Claude).
- Demo: F10/Shift+F10 nhảy tới mốc cuối cốt truyện là mở được Tủ đồ.

## Cách làm
### Các hướng đã cân nhắc
1. **Thay cả model (đã chọn).** Đổi bộ = thay phần hình nhân vật (xương + lưới) dưới object người chơi bằng bản trong prefab của bộ đó, gán avatar mới cho Animator ở gốc, `Rebind`, rồi báo các thành phần bám vào xương/lưới cập nhật. Chắc chạy vì mỗi file VRoid là nhân vật hoàn chỉnh; thêm bộ = thêm prefab. Có thể khựng một nhịp khi đổi — chỉ xảy ra trong Tủ đồ.
2. **Giữ xương, chỉ thay lưới quần áo.** Nhẹ hơn nhưng file VRoid khác nhau về xương tóc/spring bone → dễ méo, mất tóc. Bỏ vì rủi ro với hạn 10/12.
3. Đổi màu/gắn phụ kiện bằng code — bỏ, người dùng muốn bộ đồ khác hẳn.

### Cấu trúc (quyết định của Claude, giống bóng rổ/SkyRaid)
- Luật thuần trong asmdef `IUHCampus.Guardian.Wardrobe.Core` (`noEngineReferences`): danh mục bộ đồ (id, tên, giá), trạng thái sở hữu/đang mặc, nhãn nút theo trạng thái, mua (trả về số vàng cần trừ, không tự trừ), serialize/deserialize an toàn (dữ liệu hỏng → chỉ còn bộ mặc định). Test EditMode.
- `IUHWardrobe` (Assembly-CSharp): phím R, khóa/mở điều khiển, camera xem trước, xoay bằng chuột, thay model, trừ vàng qua `IUHGuardianInventory.Instance.TrySpendGold` (API sẵn có — **không sửa code kho đồ của Thịnh**), static `BlocksExplorationInput` nối vào `IUHConceptPreviewController.IsAnyUIOpen` như bóng rổ.
- `IUHWardrobeHUD`: uGUI dựng bằng code, cùng phong cách HUD bóng rổ.
- Danh sách bộ đồ là một asset (ScriptableObject) trỏ tới prefab từng bộ, để thêm bộ không phải sửa code.
- Prefab mỗi bộ dựng từ .vrm theo cùng cách `PF_Student_VRoid` (Humanoid, vật liệu MToon10 URP); có test kiểm tra giống `VroidStudentTests`.
- Khi đổi model phải giữ đúng: chân chạm đất (`IUHVisualFeetGrounder`), tư thế ném bóng rổ (lấy Animator lúc bắt đầu lượt — đã ổn), SpringBone tóc/váy nếu có, Animator controller và tham số di chuyển.
- Trong lúc chờ file .vrm thật: dùng 3 bản sao của nhân vật hiện tại đổi màu vật liệu làm bộ tạm; khi có file thật chỉ thay prefab trong asset danh mục.

## Ngân sách hình ảnh
Nhân vật hiện tại: ~37.400 tam giác, 2 vật liệu, texture tối đa 2048. Mỗi bộ mới nên ≤ 45.000 tam giác, 2–3 vật liệu, texture ≤ 2048. Chỉ một bộ hiện trên màn hình tại một lúc nên chi phí khi chơi gần như không đổi.

## Không làm
Phòng thay đồ đặt trên campus, đổi màu/phụ kiện từng món, trang phục cho NPC/linh vật, mua bằng tiền thật, đồng bộ trang phục lên server, bản iOS/chạm màn hình, tự tải asset.

## Để người làm tự quyết
Vị trí/góc camera xem trước, bố cục HUD, cách tạo bộ tạm, cách nối lại grounder khi đổi model, tên phím trên HUD.

## Việc chờ người dùng
- 3 file `IUH_Student_Outfit_<tên>.vrm` vào `Assets/IUH_Campus/ThirdParty/VRoid/Player/` + tên hiển thị tiếng Việt cho mỗi bộ + ghi nguồn vào `SOURCE.md`.

## Phối hợp
Không sửa scene campus ngoài việc thêm một object `Wardrobe` (báo Thịnh khi thêm). Không sửa `IUHGuardianInventory`.
