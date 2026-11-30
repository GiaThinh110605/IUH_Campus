# Thiết kế — "Tập kích bầu trời" (drone bắn nhau ở chế độ tự do)

Ngày: 29/11/2026 · Nhánh: `minhnhat/sky-raid` (từ `main` `46d31f3`) · Người duyệt: Minh Nhật

## 1. Ý định
Thành viên nhóm thấy chế độ tự do (sau Ending) dễ chán. Người dùng muốn **cốt truyện vẫn chỉ có match-3**. Sau khi xong cốt truyện thì "muốn làm gì làm", nên cần một sự kiện hành động có cảnh **drone bắn nhau** trên trời để chơi lại nhiều lần và để demo cho đẹp mắt.

## 2. Mục tiêu / Không làm / Thất bại nếu
- **Mục tiêu**
  - Một sự kiện lặp lại trong chế độ tự do.
  - Phi đội drone hồng tập kích một địa điểm. Hạ hết thì **trùm drone xanh lá, to hơn**, xuất hiện ở một địa điểm khác.
  - 2 drone vàng đồng minh tự giao chiến.
  - Người chơi chiến bằng súng đi bộ có sẵn, hoặc lái drone riêng có súng.
  - Có thưởng Vàng, và có dữ liệu gửi lên backend/Adafruit.
- **Không làm**
  - Không đổi cốt truyện, match-3, hay Dư chấn.
  - Không thêm loại sự kiện mới ở server.
  - Không làm AR/iOS.
  - Không làm phá hủy công trình thật (chỉ có thanh máu và khói).
- **Thất bại nếu**
  - Sự kiện chen vào cốt truyện hoặc vào giữa trận match-3.
  - Drone bay xuyên tòa nhà ở tầm thấp, trông lỗi.
  - Thời gian khung hình trung vị tăng quá 1 ms (ngưỡng dự án).
  - Chặn người chơi không làm việc khác được (sự kiện không được khóa điều khiển).

## 3. Ràng buộc
- Chỉ chạy khi cốt truyện ở pha `Completed`. Không chạy khi đang có Dư chấn, khi `Match3CombatManager.BlocksExplorationInput`, hoặc khi Shop / hộp thoại đang mở.
- Asset: chỉ 3 file từ gói Quaternius Ultimate Space Kit (người dùng đã tải `_downloads/quaternius/ultimate_space_kit-glb.zip`):
  - Drone hồng (lính) = `Spaceship-Jqfed124pQ.glb`, dài 11,1 m.
  - Drone xanh lá (trùm) = `Spaceship-VSxUAFhzbA.glb`, dài 11,6 m.
  - Drone vàng (đồng minh) = `Spaceship-u105mYHLHU.glb`, 7,3 m.
  - Đặt tại `Assets/IUH_Campus/ThirdParty/Quaternius/UltimateSpaceKit/` với tên dễ đọc, kèm `SOURCE.md`, và ghi vào `Docs/Credits.md`.
  - Unity nhập `.glb` sẵn (đã thử, shader `glTF-pbrMetallicRoughness`).
  - Model tĩnh, không có animation.
- Không sửa scene của Thịnh ngoài việc thêm 1 root `SKY_RAID` (Thịnh đã cho phép sửa code của Thịnh).
- Backend chỉ nhận `scan_confirmed / combat_won / combat_lost / upgrade_purchased`.

## 4. Cách làm đã chọn (Approaches)
| Cách | Đánh đổi | Quyết định |
|---|---|---|
| A. Người chơi lái drone có súng đấu 3 drone địch sẵn có | Ít việc, nhưng không có sự kiện, không có trùm, không có cảnh hai phe | Gộp một phần vào C (súng cho drone người chơi) |
| B. Phi đội đồng minh tự đánh, người chơi đứng xem | Đẹp mắt nhưng người chơi ít tham gia | Gộp một phần vào C (2 drone vàng) |
| **C. Sự kiện tập kích có đợt, trùm, đồng minh và mục tiêu đổi chỗ** | Nhiều việc nhất, nhưng có nhịp chơi, chơi lại được, và lấp lỗ hổng rubric IO Cloud | **Người dùng chọn** (29/11), kèm yêu cầu mục tiêu không cố định, lúc Canteen lúc Sân khấu |

## 5. Cách chơi (người dùng đã quyết)
1. **Báo động:** còi báo động, trời chớp đỏ 2 giây. GLITCH (tên đỏ, dùng `SayVillain` sẵn có) nói câu tập kích kèm tên địa điểm.
2. **Đợt lính:** drone **hồng**, giữ nguyên kích thước gốc, tập kích **địa điểm A** (ngẫu nhiên).
3. Hạ hết lính → GLITCH nói câu thứ hai → **trùm drone xanh lá**, phóng to ×1,8, xuất hiện ở **địa điểm B khác A**.
4. Hạ trùm → Core-Bot chúc mừng → bảng tổng kết + Vàng.
5. Suốt sự kiện có **2 drone vàng đồng minh** bay lên giao chiến.

## 6. Thiết kế chi tiết (đề xuất của Claude, người dùng sửa được)
**Kích hoạt**
- Lần đầu: 90 giây sau khi vào chế độ tự do. Sau đó mỗi 180 giây, chỉ khi đủ điều kiện ở mục 3. Nếu đang có Dư chấn thì chờ Dư chấn xong.
- Phím **F11** (chỉ Editor / Development build, giống F9/F10) gọi tập kích ngay để demo.

**Địa điểm** (`SKY_RAID_TARGET_*`, root `SKY_RAID` trong scene)
- Sân khấu Ngày hội, Canteen, Đài phun nước, Cổng chính, Nhà E.
- Mỗi điểm có tên tiếng Việt, tâm và bán kính bay vòng.
- Chọn ngẫu nhiên, không trùng với lần ngay trước (dùng lại ý tưởng `AftershockSchedule.PickZone`).

**Số liệu**
| | Lính hồng | Trùm xanh lá | Đồng minh vàng |
|---|---|---|---|
| Số lượng | 4 | 1 | 2 |
| Kích thước | ×1 (gốc) | ×1,8 | ×0,6 (để không che màn hình khi bay cạnh người chơi) |
| Máu | 60 | 600 | 120 (bị hạ thì 15 giây sau quay lại) |
| Độ cao bay | 18–24 m, vòng quanh địa điểm | 22 m | bám theo địch gần nhất trong 45 m |
| Bắn | laser đỏ mỗi 1,6 s, -2 máu địa điểm | loạt 3 tia mỗi 2,2 s, -4 máu địa điểm | laser vàng-xanh mỗi 1,2 s, 12 sát thương |
| Thưởng | 15 Vàng / con | 80 Vàng | — |

- **Máu địa điểm:** mỗi địa điểm có 100 máu. Về 0 thì địa điểm bốc khói, đợt đó thua (GLITCH chế nhạo), sự kiện kết thúc, chỉ nhận Vàng của những con đã hạ. Giữ được địa điểm thì +50 Vàng.

**Người chơi đánh bằng gì**
- **Đi bộ:** drone địch và trùm mang `IUHRealtimeMonsterTarget`, nên súng và tên lửa phòng không (Q) có sẵn trong `IUHCampusCombatManager` tự nhắm trúng (nó coi mục tiêu có độ cao > 3,5 m là mục tiêu trên không).
- **Lái drone (U):** `IUHGuardianDroneController` có thêm súng (chuột trái, 0,15 s mỗi phát, 10 sát thương), bắn theo hướng mũi drone và trúng mục tiêu gần tâm ngắm nhất.

**Chuyển động**
- Bay vòng quanh địa điểm, nghiêng thân khi rẽ, nhấp nhô nhẹ.
- Không hạ thấp hơn 15 m, để không xuyên tòa nhà.
- Khi bị hạ: bốc khói, rơi xoắn, nổ (dùng VFX CartoonFX có sẵn trong project).

**Giao diện**
- Khung trên giữa màn hình:
  `[TẬP KÍCH BẦU TRỜI — Canteen]  Lính: 2/4  ·  Canteen ████████░░ 80%`
- Đến pha trùm thì đổi thành thanh máu trùm.
- Cột chỉ đường mờ (`IUHStoryBeacon` sẵn có) trỏ tới địa điểm đang bị tấn công.

**Backend**
- Kết thúc sự kiện thì gửi 1 sự kiện qua outbox sẵn có: `combat_won` hoặc `combat_lost`, với `quest_id = "sky_raid"` và `milestone_id = "raid_<địa điểm>"`.
- Hiện trạng thái đồng bộ như các trận match-3.
- 3 drone địch cũ (`SKY_DRONE_PREDATOR_*`) bị ẩn trong lúc tập kích để khỏi lẫn, xong thì hiện lại.

**Cấu trúc code** (thư mục mới `Scripts/Guardian/SkyRaid/`)
- `Core/`: logic thuần, không phụ thuộc Unity scene, có EditMode test:
  - máy trạng thái `Idle → Warning → Raiders → BossIntro → Boss → Victory/Defeat → Cooldown`;
  - chọn địa điểm không lặp;
  - tính thưởng;
  - bộ đếm thời gian kích hoạt.
- `IUHSkyRaidDirector` (điều phối, kết nối cốt truyện/HUD/backend), `IUHSkyRaidDrone` (bay và bắn, dùng cho cả ba loại qua cấu hình), `IUHSkyRaidTarget`, `IUHSkyRaidHUD`.
- `IUHStoryDirector` chỉ thêm 2 thuộc tính đọc: `IsFreeRoam` và `IsAftershockActive`.

**Test**
- **EditMode:** máy trạng thái (thắng, thua do mất địa điểm, trùm chỉ xuất hiện sau khi hết lính), không lặp địa điểm, thưởng, điều kiện kích hoạt.
- **PlayMode:** sự kiện với địa điểm giả (lính chết → trùm ra ở chỗ khác → thắng → có thưởng); đồng minh hạ được lính; sự kiện không bắt đầu khi đang có match-3.
- **Scene test:** đủ 5 địa điểm, không nằm trong tòa nhà.
- Đo hiệu năng A/B xen kẽ trong cùng phiên (trung vị tăng ≤ 1 ms, p95 tăng ≤ 1,5 ms).

## 7. Để người làm tự quyết
Thuật toán bay chi tiết, âm thanh (dùng `IUHCombatAudio` sẵn có), màu và độ dày tia laser, vị trí chính xác của 5 địa điểm (theo bản đồ, cách tòa nhà ít nhất 6 m theo phương ngang), lời thoại cụ thể của GLITCH và Core-Bot (tiếng Việt, ≤ 140 ký tự).
