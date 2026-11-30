# Bằng chứng — Tập kích bầu trời (drone bắn nhau ở chế độ tự do)

- **Ngày:** 2026-11-29
- **Nhánh:** `minhnhat/sky-raid` (từ `main` `46d31f3`)
- **Môi trường:** Windows 11, Unity 6000.5.8f1 (URP), Unity chạy dòng lệnh `D:\IUH\Unity Hub\6000.5.8f1\Editor\Unity.exe` khi Unity Editor đóng.
- **Thiết kế:** [spec](../../../superpowers/specs/2026-11-29-sky-raid-design.md) · **Kế hoạch:** [plan](../../../superpowers/plans/2026-11-29-sky-raid.md)

## Đã làm
- **Asset:** 3 model Quaternius Ultimate Space Kit (CC0), [SOURCE.md](../../../../Assets/IUH_Campus/ThirdParty/Quaternius/UltimateSpaceKit/SOURCE.md). Gồm lính hồng (`SkyRaid_Raider`), trùm xanh lá (`SkyRaid_Boss`, ×1,8) và đồng minh vàng (`SkyRaid_Ally`, ×0,6). [Ảnh 7 model ứng viên](models-preview.png): chọn 3 model, 4 model còn lại đã xóa khỏi project.
- **Logic:** `SkyRaidSession` (Idle → Warning → Raiders → BossIntro → Boss → Victory/Defeat), số liệu trong `SkyRaidRules`. Lịch kích hoạt và cách chọn địa điểm không lặp dùng lại `AftershockSchedule`.
- **Drone** (`IUHSkyRaidDrone`):
  - Lính/trùm bay vòng quanh địa điểm và bắn laser đỏ.
  - Đồng minh săn drone địch gần nhất và bắn laser vàng.
  - Khi bị hạ: bốc khói, rơi xoắn, nổ.
  - Lính/trùm mang `IUHRealtimeMonsterTarget` trên vật con "Hitbox", nên súng và tên lửa phòng không có sẵn của người chơi tự nhắm được.
- **Điều phối** (`IUHSkyRaidDirector`):
  - Chỉ chạy khi cốt truyện `Completed`. Không chạy khi có Dư chấn, match-3, Shop hoặc hộp thoại.
  - Lần đầu sau 90 s, sau đó mỗi 180 s. **F11** (Editor/Development build) gọi ngay để demo.
  - GLITCH và Core-Bot nói qua hộp thoại cốt truyện.
  - HUD 2 dòng, trời chớp đỏ, cột chỉ đường mờ trỏ tới địa điểm.
  - Thắng: +50 Vàng (cộng thêm 15 Vàng mỗi lính, 80 Vàng trùm). Thua: địa điểm bốc khói 20 s.
  - Gửi `combat_won`/`combat_lost` (`quest_id = sky_raid`, `milestone_id = raid_<địa điểm>`) qua outbox có sẵn.
  - 3 drone địch cũ `SKY_DRONE_PREDATOR_*` bị ẩn trong lúc tập kích.
- **Drone người chơi (U):** chuột trái bắn tia xanh, 0,15 s mỗi phát, 10 sát thương, nhắm mục tiêu gần tâm (≤ 12°, ≤ 90 m).
- **Scene:** thêm 1 root `SKY_RAID` (diff scene chỉ có thêm, không sửa dòng cũ) với 5 địa điểm:

| Địa điểm | Vị trí (x, z) | Độ cao bay tối thiểu |
|---|---|---|
| Sân khấu Ngày hội | (24.9, -18.4) | mặc định 18–24 m |
| Canteen | (-15, -12) | mặc định |
| Đài phun nước | (0, 2) | mặc định |
| Cổng chính | (0, -42) | mặc định |
| Thư viện | (-37.7, 37.2) | 28 m (tòa nhà cao 21 m) |

Mỗi địa điểm cách tòa nhà ít nhất 4 m (kiểm tra bằng collider) và cách nhau ít nhất 20 m. "Nhà E" trong spec được thay bằng "Thư viện", vì tâm Nhà E của project (18, -15) chỉ cách Sân khấu 10 m.

## Backend
- Rà soát cuối phát hiện server chỉ nhận `combat_won` có `milestone_id` nằm trong `Server/config/rewards.json`, nên `raid_*` sẽ bị từ chối với lỗi `invalid_milestone`.
- Đã sửa bằng cách thêm `raid_stage`, `raid_canteen`, `raid_fountain`, `raid_gate`, `raid_library` (10 điểm Core, chỉ lần thắng đầu tiên mỗi phiên). Không thêm loại sự kiện mới.
- Test `test_sky_raid_win_is_accepted_for_every_raid_site` (5 trường hợp) RED→GREEN. `pytest Server/tests` **139/139**.
- **Cần build lại container `api`** (`docker compose -f Server/docker-compose.yml up -d --build`) để server nhận file thưởng mới.

## Chạy thật trong campus
[raid-run.txt](raid-run.txt): đặt tiến trình `Completed`, gọi `TryStartRaid()`:
- Lính tấn công **Đài phun nước** → hạ hết → trùm xuất hiện ở **Canteen** (khác chỗ) → hạ trùm → **Victory**.
- Sau khi kết thúc: `IsRunning = false`, **0 drone còn lại**.
- Ảnh: [lính + đồng minh](raid-raiders.png) · [trùm](raid-boss.png) · [HUD báo động](raid-warning-hud.png) · [HUD lính](raid-raiders-hud.png) · [HUD trùm](raid-boss-hud.png).

**Hiệu năng** (đo A/B xen kẽ trong cùng phiên, 300 frame mỗi lượt, Editor 1920×1080):

| | Trung vị (ms) | p95 (ms) |
|---|---|---|
| Không tập kích (2 lượt) | 8.86 / 8.82 | 10.42 / 10.79 |
| Đang tập kích (lính, rồi trùm) | 9.08 / 9.44 | 10.77 / 11.87 |
| Chênh lệch | +0.22 / +0.62 | +0.35 / +1.08 |

Trong ngưỡng dự án: trung vị tăng ≤ 1 ms, p95 tăng ≤ 1,5 ms. Lần đo trước khi sửa HUD: +0.11 / +0.19 ms trung vị.

## Kiểm thử
| Bộ | Kết quả |
|---|---|
| EditMode (`-batchmode`) | 175/175 (trước: 164), `error CS` = 0 |
| PlayMode (`-batchmode`) | 92/93 (trước: 79/80) |
| PlayMode `ActualPlayerStableGroundingPlayModeTests` (không batchmode) | 1/1 ⇒ PlayMode 93/93 |

Test mới:
- `SkyRaidSessionTests` (9)
- `SkyRaidSceneTests` (2)
- `SkyRaidDroneTests` (7): gây sát thương địa điểm, giữ độ cao, độ cao tối thiểu theo địa điểm, đồng minh hạ lính, chết đúng 1 lần và tắt laser, trùm ×1,8, súng người chơi nhắm được
- `SkyRaidDirectorTests` (6): trọn luồng thắng và trả thưởng 1 lần, HUD vừa khung, không chạy khi bị chặn, thua và dọn sạch, hủy giữa chừng không để lại gì, hàm ngắm

Test fail duy nhất ở batchmode là lỗi đã biết `WaitForEndOfFrame`.

## Chơi thử lần 2 qua MCP — cân lại độ khó + sửa camera (2026-11-29)
Chạy trong Unity Editor đang mở. Server MCP for Unity được gọi trực tiếp qua HTTP.

**Phát hiện**
- Tập kích quá dễ: thắng sau khoảng 45 s dù người chơi không bắn phát nào.
- Đo máu trùm theo thời gian: mọi lần mất máu đều là bội số 12. Như vậy **chỉ "Drone bảo vệ IUH" (drone vàng) gây sát thương**, khoảng 22 sát thương/giây. Khinh khí cầu đậu dưới đất, không bắn.

**Cân lại** (`SkyRaidRules`):

| | Cũ | Mới |
|---|---|---|
| Lính | 4 × 60 máu, 2 sát thương / 1,6 s | 6 × 150 máu, 1 sát thương / 1,4 s |
| Trùm | 600 máu, loạt 3 × 4 / 2,2 s | 1500 máu, loạt 3 × 3 / 2,5 s |
| Drone bảo vệ IUH | 12 sát thương / 1,2 s | 3 sát thương / 1,5 s |

- Test cân bằng mới (`Balance_*`), đã thấy RED rồi GREEN:
  - drone bảo vệ không tự thắng được;
  - độ khó ít nhất gấp đôi lần thử đầu;
  - súng drone của người chơi (66 sát thương/s) cùng drone bảo vệ vẫn thắng kịp trước khi địa điểm gục, dư 20%.
- Chạy thật khi người chơi không làm gì: lính tấn công **Canteen** → Canteen gục sau khoảng 34 s (Defeat). Drone bảo vệ chỉ gây khoảng 78 sát thương. Không còn drone nào sau trận.

**Camera chui xuống đất khi ngửa lên trời**
- Nguyên nhân:
  - `IUHConceptPreviewController` tắt `AvoidObstacles` của Cinemachine (để chống rung);
  - camera được ngửa tới −45° và cách nhân vật 3,6 m.
  - Ngửa hết cỡ thì camera ở độ cao **−1,25 m**, dưới mặt đất. [Ảnh trước](camera-lookup-before.png): màn hình đen.
- Sửa: thêm `IUHCameraGroundGuard`, một extension Cinemachine.
  - Khi camera sắp xuống dưới mặt đất (cách tối thiểu 0,35 m), nó trượt camera dọc tay đòn về phía nhân vật, giữ nguyên góc nhìn.
  - Chỉ can thiệp khi camera thấp hơn mắt nhân vật. Bỏ qua mái che và tán cây cao hơn chân nhân vật quá 1 m.
  - Được gắn vào `PlayerFollowCamera` trong `EnsurePlayerCameras`.
  - [Ảnh sau](camera-lookup-after.png): nhìn thấy trời.
- Test `CameraGroundGuardTests` (4): tái hiện lỗi khi không có bảo vệ; khi có bảo vệ camera ở trên mặt đất; mái che thấp không bị coi là mặt đất; nhìn thẳng thì camera giữ nguyên.

**Test (chạy trong Editor qua MCP):** EditMode **178/178**, PlayMode **97/97**, Console 0 lỗi, scene không bị đổi.

## Chưa kiểm
- Chưa chơi tay: lái drone (U) bắn bằng chuột, bắn bằng súng đi bộ và tên lửa (Q) vào drone tập kích, cảm giác độ khó.
- Chưa kiểm tra sự kiện gửi lên Adafruit thật (cần backend Docker đang chạy).
