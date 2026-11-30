# Minigame ném bóng rổ — thiết kế ngắn (30/11/2026)

## Mục đích
Thịnh thấy game còn đơn điệu. Thêm một trò ngắn, dễ hiểu, chơi lại được, khác hẳn match-3 và bắn drone. Bản PC (Minh Nhật). Demo ý tưởng: `basketball_minigame_demo.md` (Antigravity) — đã duyệt.

## Cách chơi (người dùng quyết định)
- Sân nhỏ, **1 rổ**, trên bãi cỏ phía trước bên phải sân khấu (người dùng chọn 30/11), tâm (47, 0, −30), sân ~8 × 10 m, rổ ở đầu gần sân khấu.
- Đứng vào vòng sáng ở vạch ném → `[E] Ném bóng rổ`. Nhân vật đứng yên, camera sau vai nhìn về rổ. `[Esc] Thoát` bất cứ lúc nào.
- Mỗi lượt 5 quả. Mỗi quả 2 bước:
  1. **HƯỚNG** — thanh ngang dưới giữa màn hình, 5 vùng `đỏ | cam | XANH | cam | đỏ`, con trỏ chạy qua lại, Space/click để chốt.
  2. **LỰC** — thanh dọc bên phải, 5 vùng như trên (dưới = yếu, trên = mạnh), Space/click để chốt.
- Kết quả: xanh + xanh → vào rổ; có cam (không đỏ) → chạm vành bật ra; có đỏ → trượt xa (lệch hướng: bay trái/phải; lực đỏ: yếu rơi trước rổ, mạnh đập bảng).
- Mỗi quả vào: vùng xanh hẹp lại, con trỏ nhanh hơn.
- Thưởng: +5 Vàng mỗi quả vào, vào 5/5 thêm +10 Vàng (`IUHGuardianInventory.AddGold`). Lưu kỷ lục cá nhân (PlayerPrefs).
- HUD tiếng Việt: 5 biểu tượng bóng, "Bóng 3/5 · Kỷ lục 4/5", "HƯỚNG", "LỰC", "[Space / Click] Chốt", "[Esc] Thoát".

## Không làm
Bóng vật lý thật (quỹ đạo tính sẵn để luôn khớp màu), animation ném (bóng hiện trước ngực rồi bay), nhiều người chơi, bảng xếp hạng server, chạm màn hình iOS, asset tải ngoài (sân dựng bằng khối cơ bản).

## Cách làm (quyết định của Claude)
- Giống SkyRaid: luật thuần trong asmdef `IUHCampus.Guardian.Basketball.Core` (`noEngineReferences`) + test EditMode; phần chạy (`IUHBasketballCourt`, `IUHBasketballHUD` uGUI dựng bằng code) trong Assembly-CSharp; test PlayMode qua reflection.
- Sân dựng bằng menu Editor `IUH/Campus/Add Basketball Court` (chạy lại không tạo trùng); vật liệu là asset trong `Materials/Basketball/`.
- Không chơi được khi đang match-3 hoặc tập kích; tập kích bắt đầu giữa chừng → tự thoát minigame. Trong lúc chơi: tắt `ThirdPersonController`, `IUHConceptPreviewController.IsAnyUIOpen` trả true; thoát → bật lại.
- Thông số khởi đầu (chỉnh khi playtest): vùng xanh rộng 0.20 (giảm 0.025 mỗi quả vào, tối thiểu 0.08), mỗi vùng cam 0.15, con trỏ 0.9 vòng/giây (+0.15 mỗi quả vào), rổ cao 3.05 m, vạch ném cách rổ ~4.5 m.

## Phối hợp
Sửa scene campus: báo Thịnh đang giữ scene trong lúc thêm sân.
