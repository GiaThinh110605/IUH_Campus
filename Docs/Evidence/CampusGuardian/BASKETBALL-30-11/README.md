# Minigame ném bóng rổ — bằng chứng (30/11/2026)

- **Nhánh:** `minhnhat/basketball-minigame` (rẽ từ `minhnhat/fix-billboard-raid-nginx` @ fd58706).
- **Môi trường:** Windows 11, Unity 6000.5.8f1, Editor play mode, điều khiển qua Unity MCP.
- **Thiết kế:** `Docs/superpowers/specs/2026-11-30-basketball-minigame-design.md`. **Kế hoạch:** `Docs/superpowers/plans/2026-11-30-basketball-minigame.md`.

## Đã làm
- **Sân 8 × 10 m** ở góc khu thể thao, tâm (34, 0, 26). Menu dựng sân: `IUH/Campus/Add Basketball Court`, chạy lại không tạo trùng.
  - Nền sân ở độ cao 0.07 m. Bản đầu đặt ở 0.02 m thì bị lớp gạch lát 0.045–0.05 m (chỉ có hình, không có va chạm) che mất.
  - Có vùng cấm cam, vạch trắng, cột, bảng, vành cao 3.05 m, vòng ném màu cyan cách vành 4.5 m.
  - Ảnh: `court-overview.png`.
- **Cách chơi:**
  - Đứng trong vòng ném, bấm `[E]` để bắt đầu. Mỗi lượt 5 quả; mỗi quả chốt thanh HƯỚNG rồi thanh LỰC bằng Space hoặc click.
  - Xanh + xanh: vào rổ. Có cam: chạm vành bật ra. Có đỏ: trượt (trái, phải, ngắn, hoặc đập bảng).
  - Mỗi quả vào thì vùng xanh hẹp lại và con trỏ nhanh hơn.
  - Thưởng 5 Vàng mỗi quả vào, vào cả 5/5 thêm 10 Vàng. Lưu kỷ lục.
  - `[Esc]` thoát bất cứ lúc nào. Tập kích bầu trời bắt đầu thì tự thoát.
  - Ảnh: `hud-direction.png`, `hud-power.png`, `ball-in-hoop.png`.

## Chơi thật trong play mode
- Đứng ở (34, 25.1), gọi `TryStart`: nhân vật bị khóa di chuyển, camera nhìn về rổ, HUD tiếng Việt hiện ra.
- Một lượt 5 quả: vào 4. Vàng 7091 → 7111 (**+20**, đúng 4 × 5), kỷ lục = 4.
- Sau lượt: nhân vật được bật lại, chuột khóa lại (`Locked`), đi tiếp được (z 28.1 → 30.9).
- Sửa sau lần chơi đầu: khung trạng thái đè lên dòng "TIẾP TẾ DRONE"; bóng trước ngực bị thân nhân vật che, nên đưa lên trên đầu.

## Test
- `BasketballRulesTests` (EditMode, 5 test): RED (chưa biên dịch) → GREEN.
- `BasketballCourtTests` (PlayMode, 7 test): RED → GREEN. Gồm: một lần bấm chỉ chốt một thanh; Esc không mở khóa chuột ở đúng frame thoát; không bắt đầu được khi đang tập kích; tập kích bắt đầu thì phiên chơi kết thúc.
- `BasketballCourtSceneTests` (EditMode, 5 test): RED → GREEN. Gồm `CourtFloor_IsAboveThePaving` và `Apply_IsIdempotent`.
- Chạy chung tất cả thì `IUHIconSetPlayModeTests` fail: test bóng rổ hủy inventory tạm nhưng `IUHGuardianInventory.Instance` vẫn trỏ vào object đã hủy. Đã sửa trong phần dọn dẹp sau test của bóng rổ.
- **Toàn bộ:** PlayMode **123/123**. EditMode **222/228**: 6 test `IUHARVisionTests` fail, có sẵn trên `main` từ commit "complete the project", không thuộc nhánh này. Console 0 lỗi.

## Chỉnh HUD theo góp ý (30/11)
- Chữ "LỰC" đặt phía trên thanh lực, thay vì xếp dọc bên cạnh.
- Thanh HƯỚNG dùng mũi tên ▼ chỉ vào thanh, thanh LỰC dùng mũi tên ◄, thay cho vạch trắng.
- Bảng điểm bên trái:
  - Viền cam phía trên, tiêu đề "NÉM BÓNG RỔ".
  - 5 chấm bóng cỡ lớn: cam = vào, xám = trượt, trắng = quả đang ném, rỗng = chưa ném.
  - Hàng dưới: "Bóng 3/5 · Kỷ lục 4/5 · +5 Vàng/quả".
- Ảnh `hud-direction.png` và `hud-power.png` đã được chụp lại. Test bóng rổ 17/17, Console 0 lỗi.

## Dời sân ra trước sân khấu (30/11)
- Người dùng chọn bãi cỏ phía trước sân khấu. Tâm sân mới là (47, 0, −30), rổ ở đầu gần sân khấu, nên lúc ném nhìn thấy sân khấu "CAMPUS FESTIVAL" phía sau.
- Phần giữa bãi cỏ có quái PHANTOM ở (37, −24), cột đèn và cây, nên sân đặt ở nửa bên phải.
- Vòng ném cách PHANTOM 12 m, xa hơn bán kính bắt đầu trận của quái (5 m). Test có kiểm tra khoảng cách này phải lớn hơn 8 m.
- Bãi cỏ ở độ cao 0, nền sân giữ ở 0.07 m.
- Commit này gồm cả phần làm đẹp do Antigravity làm song song (người dùng đồng ý commit chung):
  - Đồng hồ HƯỚNG NÉM hình cung, có nhãn TRÁI/PHẢI.
  - Bóng trong bảng điểm có hình quả bóng rổ; thanh LỰC có nhãn MẠNH/YẾU.
  - Nhân vật có tư thế giơ bóng.
  - Sân có vòng 3 điểm, vòng ném phạt, lưới rổ, đệm cột; thêm menu `IUH/Campus/Rebuild Basketball Court`.
- Kiểm chứng với code đã gộp:
  - Test bóng rổ PlayMode 7/7, EditMode (luật + sân + va chạm campus) 16/16, Console 0 lỗi.
  - Chơi một lượt 5/5 ở vị trí mới: Vàng 7584 → 7619 (+35), kỷ lục 5; sau lượt nhân vật đi lại được, chuột khóa lại.
- Ảnh: `court-overview.png`, `court-throw-view.png`, `hud-direction.png`.

## Thanh trắng sót lại và vạch sân theo mẫu (30/11)
- **Thanh trắng sau khi chơi:**
  - Nguyên nhân: `RoundedBox` trả về lớp nền bên trong, nên ẩn gợi ý `[E]` chỉ tắt lớp nền, còn khung viền sáng vẫn hiện.
  - Sửa: ẩn cả khung ngoài.
  - Test mới `Hud_ShowsNothing_AfterARound_AwayFromTheSpot`: RED (còn "Basketball HUD/Prompt") → GREEN.
- **Vòng tròn theo ảnh mẫu `basketball_minigame_demo`:**
  - Vạch ném phạt đi qua tâm vòng ném (cách rổ 4.5 m). Trước đó vòng ném lệch 1.08 m ra ngoài vạch.
  - Vòng ném phạt bán kính 1.5 m bằng nửa bề rộng vùng cấm 3 m, tâm là vòng ném.
  - Vòng 3 điểm bán kính 6.4 m bao ngoài, có đoạn thẳng ở hai góc. Trước đó vòng 3 điểm chỉ 3.65 m nên cắt qua vùng cấm.
  - Thêm nửa vòng tròn giữa sân ở cạnh xa.
  - Sân nới thành 11 × 10.5 m, tâm dịch sang (48, 0, −30). Mép sân cách quái PHANTOM hơn 5 m.
  - Test mới `ThrowSpot_IsInTheFreeThrowCircle_OnTheFreeThrowLine`, `ThreePointArc_EnclosesTheKeyAndTheFreeThrowCircle`: RED → GREEN. Thêm `Court_IsClearOfThePhantomFight`.
- **Toàn bộ:** PlayMode **124/124**. EditMode **225/231**, chỉ còn 6 test AR có sẵn trên `main` fail. Console 0 lỗi. Ảnh `court-overview.png` đã cập nhật.
