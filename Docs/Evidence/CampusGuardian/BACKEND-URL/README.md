# Bằng chứng — Lượt 6: nhập địa chỉ backend trong game (IP LAN)

- **Ngày:** 2026-11-29
- **Nhánh:** `minhnhat/backend-url` (tách từ `main` `f6ab9df`)
- **Môi trường:** Windows 11, Unity 6000.5.8f1. Unity Editor đang mở, điều khiển qua MCP for Unity (HTTP). Backend Docker Compose chạy trên cùng laptop (IP LAN `192.168.1.83`).

## Mục đích
Trước lượt này, game luôn gọi `http://127.0.0.1:5001`, nên bản iPhone (của Thịnh) không gọi được backend trên laptop. Lượt này thêm chỗ nhập địa chỉ ngay trong game.

## Đã làm
- **Bảng "Địa chỉ máy chủ Guardian"** (`IUHBackendSettingsPanel`):
  - Mở bằng **F7**, hoặc bấm/chạm vào dòng trạng thái "Máy chủ: …" ở góc dưới bên trái (dòng này giờ có thêm gợi ý "[F7] đổi máy chủ").
  - Nút **Lưu & kiểm tra**: lưu địa chỉ, gọi `/health`, báo kết quả, rồi gửi lại ngay các sự kiện đang chờ.
  - Nút **Mặc định**: xóa địa chỉ đã lưu, quay về `127.0.0.1:5001`.
  - Khi bảng đang mở, nhân vật đứng yên và con trỏ chuột được thả ra.
- **Chuẩn hóa địa chỉ** (`GuardianBackendConfig.TryNormalizeUrl`):
  - `192.168.1.10` → `http://192.168.1.10:5001`. Không ghi scheme thì dùng http; không ghi cổng thì dùng 5001.
  - Từ chối: chuỗi rỗng, có khoảng trắng, `file:`/`ftp:`, URL có user/password, cổng sai.
- **Lỗi phát hiện khi chạy thật và đã sửa:**
  1. **Project chặn HTTP tới máy khác.** "Allow downloads over HTTP" đang là `NotAllowed`, nên Unity chỉ cho gọi `localhost` (lỗi "Insecure connection not allowed").
     - Đã đổi thành **Always Allowed**, theo lựa chọn của người dùng. Trên iOS, Unity cũng tự thêm ngoại lệ App Transport Security.
     - Đánh đổi: sự kiện chơi game đi qua Wi-Fi không mã hóa. Các sự kiện này không chứa khóa hay mật khẩu.
  2. **Hàng đợi gửi sự kiện tự tắt.** Lỗi trên làm vòng gửi dừng hẳn ("Backend outbox stopped") cho tới khi khởi động lại game.
     - Giờ lỗi này được tính là lỗi mạng: hàng đợi thử lại sau, và bảng báo rõ nguyên nhân.
- **Backend:** sau khi build lại `api`, nginx vẫn trỏ tới IP cũ của container nên trả 502. Đã khởi động lại nginx (`docker compose restart nginx`). Cấu hình nginx chưa sửa (xem "Chỗ lệch").

## Chạy thật trong campus
- Nhập `127.0.0.1:9` (không có máy chủ) → bảng báo lỗi đỏ "Không kết nối được…". [Ảnh](backend-url-fail.png)
- Nhập `192.168.1.83` → "Đã kết nối http://192.168.1.83:5001". [Ảnh](backend-url-ok.png)
  - **56 sự kiện đang chờ trong game được gửi hết** (game còn 0 chờ, 0 bị từ chối).
  - Server `/health` sau đó: `outbox_pending 0`, `outbox_failed 0`, tức là đã đồng bộ lên Adafruit.
- Sau khi thử, địa chỉ trong Editor đã được trả về mặc định.

## Lỗi người dùng phát hiện: mở F7 nhưng không bấm được gì
- **Nguyên nhân:** canvas của dòng trạng thái và bảng không có `GraphicRaycaster`, nên cú bấm chuột/chạm không tới nút nào. Các test đầu tiên chỉ gọi thẳng hàm của bảng nên không phát hiện ra.
- **Cách sửa:** `IUHBackendSettingsPanel.Create` tự thêm `GraphicRaycaster` (và tạo `EventSystem` nếu scene chưa có).
- **Test mới:** `Buttons_ReceiveRealClicks` raycast vào nút "Lưu & kiểm tra" (đã thấy RED rồi GREEN).
- **Chạy thật trong campus**, raycast qua toàn bộ EventSystem:
  - Save, Default, Close và ô nhập đều nhận đúng cú bấm, không bị UI khác che.
  - Bấm "Lưu & kiểm tra" với `192.168.1.83` → "Đã kết nối". [Ảnh](backend-url-click.png)
  - "Mặc định" xóa địa chỉ đã lưu. "Đóng" tắt bảng và khóa lại chuột.

## Kiểm thử (chạy trong Editor qua MCP)
| Bộ | Kết quả |
|---|---|
| EditMode | 193/193 |
| PlayMode | 101/101 → sau khi sửa lỗi bấm: 102/102 |

Test mới:
- `NormalizeUrl_*` (12 trường hợp)
- `ResetBaseUrl_ReturnsToAssetDefault`
- `BlockedInsecureHttp_IsNetworkError` (đã thấy RED trước khi sửa)
- `PlainHttpToLanBackend_IsAllowedInBuilds` (đã thấy RED trước khi sửa)
- `BackendSettingsPanelTests` (4)

## Chỗ lệch
- Code bảng cài đặt viết trước test PlayMode của nó. Test chuẩn hóa địa chỉ và 2 test sửa lỗi thì được viết trước.
- Chưa thử trên iPhone thật (phần của Thịnh). Cách dùng: laptop và iPhone cùng Wi-Fi → chạm dòng "Máy chủ" → nhập IP laptop.
- `Server/deploy/nginx/nginx.conf` dùng `upstream` tĩnh, nên mỗi lần build lại `api` cần `docker compose restart nginx`.
