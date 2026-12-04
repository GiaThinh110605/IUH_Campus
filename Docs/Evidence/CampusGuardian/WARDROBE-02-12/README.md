# Tủ đồ — bằng chứng (02/12/2026)

Nhánh `minhnhat/wardrobe`. Unity 6000.5.8f1, Windows 11, chạy bằng Unity Editor (`-runTests`, có cửa sổ), scene `IUH_SharedCampus_Concept`.
Spec: `Docs/superpowers/specs/2026-12-02-wardrobe-design.md`. Plan: `Docs/superpowers/plans/2026-12-02-wardrobe.md`.

## Ảnh (chụp trong scene thật, 1920×1080, thu nhỏ còn 1280×720)
| Ảnh | Nội dung |
|---|---|
| `0-locked.jpg` | Bấm R khi chưa xong cốt truyện → "Hoàn thành cốt truyện để mở Tủ đồ" |
| `1-default.jpg` | Mở Tủ đồ: camera ra trước mặt, bộ Đồng phục "Đang mặc" |
| `2-shop1.jpg` … `4-shop3.jpg` | A/D mặc thử Áo hoodie (80), Vest lịch lãm (120), Lễ phục quý tộc (150) |
| `5-bought-shop1.jpg` | [E] mua Áo hoodie: trừ 80 vàng, "Đã mua Áo hoodie!", nút thành "Đang mặc" |
| `6-closed-wearing-shop1.jpg` | Esc: camera về sau lưng, vẫn mặc Áo hoodie, chân chạm đất |

Ảnh do một test tạm (`ZzWardrobeShots`, đã xóa) chụp; vàng và PlayerPrefs Tủ đồ được trả lại như trước khi chụp.

## Test (chạy thật 02/12/2026)
- EditMode: 239/245. 6 test fail là `IUHARVisionTests` (phần AR của Thịnh, fail sẵn trên `main`, không liên quan).
  - Mới: `WardrobeRulesTests` 9/9, `WardrobeOutfitTests` 4/4, `WardrobeSceneTests` 1/1.
- PlayMode: 132/132 (Editor có cửa sổ). Mới: `OutfitSwapTests` 1/1, `WardrobeTests` 7/7.
  - Sau đó thêm `Open_IsRefusedInTheAir` (không mở khi đang nhảy/bay): chạy lại `WardrobeTests` + `OutfitSwapTests` 9/9.
  - Ở batchmode, 2 test `ActualPlayerStableGroundingPlayModeTests` báo lỗi vì `WaitForEndOfFrame` không chạy trong batchmode; chạy có cửa sổ thì pass.

## Ghi chú kỹ thuật
- 3 model ~30.500–31.700 tam giác, 2 vật liệu, texture 2048 (nhẹ hơn model gốc 37.400).
- Vật liệu bộ mới chép từ vật liệu import, áp cùng chỉnh sửa màu/đổ bóng của nhân vật gốc (lấy theo diff, không chép tay).
- Đổi model: thay `Root`/`Face`/`Body`/`secondary` dưới người chơi, thay mới `Vrm10Instance` (nó giữ khung xương cũ trong biến riêng → cảnh báo "does not exist on load" nếu tái dùng; test bắt cảnh báo này), gán avatar mới + `Rebind`, grounder chân đọc lại model.
- Camera khi mở Tủ đồ: 4,4 m (`IUHCameraZoom.TemporaryDistance`), không đổi khoảng cách cuộn chuột đã lưu.
