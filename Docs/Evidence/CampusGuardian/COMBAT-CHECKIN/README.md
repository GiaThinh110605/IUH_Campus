# Bằng chứng Combat & Check-in — Cùng cỡ nhân vật, giãn quái, 4 check-in, cột chỉ đường mờ

- **Ngày:** 2026-11-29
- **Nhánh:** `minhnhat/combat-checkin-polish` (nền `minhnhat/story-polish` `e64a5fd`, vì PR story-polish chưa merge vào `main` lúc bắt đầu)
- **Môi trường:** Windows 11, Unity 6000.5.8f1 (URP), Unity chạy dòng lệnh `D:\IUH\Unity Hub\6000.5.8f1\Editor\Unity.exe`. Không dùng Unity MCP.
- **Người thực hiện:** Claude Code (Minh Nhật giao việc).

## 1. Combat: nhân vật lúc to lúc nhỏ
**Nguyên nhân:** `Match3BattleStage.PlaceFighters` lùi camera theo vật cao nhất trong bản sao quái. Bản sao giữ nguyên cột `Beacon_Pillar_Beam` cao 14 m, vòng holo và marker, mỗi quái một kiểu, nên camera lúc ở z ≈ -32 m, lúc gần hơn ([điều tra 24/11](../INVESTIGATIONS-20261124.md#2-nhân-vật-nhỏ-trong-arena)).

**Sửa (`Match3BattleStage`, `IUHCombatWorldVfx`):**
- `FitFighter`: tắt renderer trang trí (Beacon, Pillar, Beam, Holo, Waypoint), rồi đưa thân sinh viên về `m_FighterHeight = 1.8 m` và thân **mọi quái** về `m_MonsterHeight = 2.3 m` (người dùng muốn quái to hơn nhân vật chính, và khung hình xa hơn một chút).
- Camera khung theo thân cao nhất (2.3 m), nên lùi xa hơn bản đầu khoảng 28% (z -4.12 → -5.27), nhưng vẫn đứng đúng một chỗ ở mọi trận.
- Quái đồ vật bị nhiễm (`CORRUPTED_ENCOUNTER_*`): trong arena bật con quỷ thật `AR_Monster` (trên PC vốn ẩn) và ẩn các món đồ ngụy trang (sách, laptop, balo, khói).
- Khung hình tính theo thân (`TryGetBodyBounds`), không theo phụ kiện.

**Đo trên scene thật** ([arena-measurements.txt](arena-measurements.txt), vào trận bằng `IUHMonsterEncounter.TriggerCombat()` thật):

| Quái | Thân sinh viên | Thân quái | Camera |
|---|---|---|---|
| MONSTER_02_ORC | 1.80 m | 2.30 m | (0, -1997.47, -5.27) |
| MONSTER_04_DEMON_BOSS | 1.80 m | 2.30 m | (0, -1997.47, -5.27) |
| CORRUPTED_ENCOUNTER_GARDEN | 1.80 m | 2.28 m | (0, -1997.47, -5.27) |
| MONSTER_01_BLUEDEMON | 1.80 m | 2.30 m | (0, -1997.47, -5.27) |

Ảnh: [Orc](arena-orc.png) · [Boss](arena-boss.png) · [Quái đồ vật Garden](arena-corrupted-garden.png) · [BlueDemon](arena-bluedemon.png).

## 2. Giãn quái và check-in
Vị trí mới chọn bằng script Editor tạm thời (không commit): ray xuống mặt đất, không vướng collider trong bán kính 1 m, và giữ khoảng cách tối thiểu (check-in ↔ check-in ≥ 15 m, quái ↔ quái ≥ 10 m, quái ↔ check-in ≥ 8 m). Bản đồ: [trước](map-before.png) · [sau](map-after.png) (đỏ = quái, xanh = check-in).

| Đối tượng | Cũ (x, z) | Mới (x, z) |
|---|---|---|
| CHECKIN_SPOT_GATE | (0, -32) | (0, -41), sát cổng chính |
| CHECKIN_SPOT_FOUNTAIN | (0, -4) | (0, 1.5), sát đài phun nước |
| **CHECKIN_SPOT_CANTEEN** (mới) | — | (-13, -11), trước Canteen |
| CHECKIN_SPOT_FESTIVAL | (16, 8) | (17.3, -8.7), trước sân khấu |
| CORRUPTED_ENCOUNTER_BUILDING_E | (-6, 6) | (-12, 18) |
| CORRUPTED_ENCOUNTER_SPORTS | (20, -10) | (38, 8) |
| MONSTER_03_PHANTOM | (18, -6) | (37, -24) |
| MONSTER_02_ORC | (-18, -8) | (-38, -26) |
| CORRUPTED_ENCOUNTER_GARDEN | (-16, -14) | (-38, 10) |
| CORRUPTED_ENCOUNTER_CANTEEN | (-22, -43) | (-38, -2) |
| CORRUPTED_ENCOUNTER_FOUNTAIN | (4, -28) | (14, 16) |
| MONSTER_05_CORRUPTED_BACKPACK | (4, -28), trùng chỗ quái Fountain | (8, -18) |
| MONSTER_01_BLUEDEMON, MONSTER_04_DEMON_BOSS | giữ nguyên | |

Cặp gần nhất sau khi sửa: BlueDemon–Backpack 10.0 m; Canteen–Garden 12.0 m; Building E–Boss 12.6 m.

## 3. Một luồng check-in
- Cốt truyện có 4 điểm theo thứ tự Cổng → Đài phun nước → **Canteen** → Ngày hội (thêm 1 câu thoại Canteen).
- Trong Prologue, `IUHCheckInSpot.StoryControlled = true`: điểm check-in không tự kích. Khi cốt truyện xác nhận check-in (bán kính 4 m), nó gọi `IUHCheckInSpot.CompleteNow()`, nên thoại, chớp ảnh và cộng Vàng xảy ra cùng lúc, chỉ một lần.
- Ngoài cốt truyện, đứng lên điểm check-in vẫn check-in như cũ.
- Album hằng ngày có thêm `SPOT_CANTEEN` ("Canteen IUH", "Huy Hiệu: Bữa Trưa Sinh Viên").
- Bảng nhắc đổi thành "Đứng tại đây để Check-in (+Vàng)" (không còn vòng tròn).
- **Lưu ý:** số check-in đổi từ 3 thành 4, nên tiến trình cốt truyện đã lưu (định dạng `v1`) sẽ không còn hợp lệ và cốt truyện bắt đầu lại từ đầu. Dùng F10 để nhảy nhanh tới mốc cần demo.

## 4. Cột chỉ đường mờ, bỏ đĩa sáng
- `M_Story_Beacon`: chuyển từ Opaque sang Transparent, màu (0.55, 0.95, 1) với alpha 0.16.
- `IUHStoryBeacon`: đường kính 1.2 m → 0.45 m, tắt đổ bóng và nhận bóng.
- Tắt `HoloRing` (đĩa xanh) và `SpotLight` (quầng sáng dưới đất) ở cả 4 check-in.

## 5. Kiểm thử (số thật)
| Bộ test | Trước | Sau |
|---|---|---|
| EditMode (`-batchmode`) | 160/160 | **164/164**, `error CS` = 0 |
| PlayMode (`-batchmode`) | 75/76 | **79/80** |
| PlayMode `ActualPlayerStableGroundingPlayModeTests` (không batchmode) | 1/1 | **1/1** ⇒ PlayMode 80/80 |

Test fail duy nhất ở batchmode là lỗi đã biết `WaitForEndOfFrame` không chạy ở batchmode. Test mới:
- `StoryScriptSceneTests`: `StoryScript_FourCheckInsIncludingCanteen`, `StoryScript_CheckInsAndMonstersAreSpreadOut`, `CheckInSpots_HaveNoGroundRingOrGroundLight`, `StoryBeaconMaterial_IsFaintTransparent`.
- `ArenaFramingTests` (sinh viên 1.8 m, quái 2.3 m, camera không đổi): `FightersShareOneHeightAndCameraIgnoresBeam`, `CorruptedObjectFightsAsItsHiddenMonsterWithoutProps`.
- `StoryCheckInFlowTests`: `StoryControlledSpotWaitsForStoryThenCompletesOnce`, `FreeRoamSpotStillChecksInByStandingOnIt`.

## 6. Ghi chú & chưa kiểm
- Cánh/đinh ba của Boss khá sát mép phải màn hình (vẫn nằm trong khung).
- Chưa chơi thử từ đầu đến cuối trong Editor có người điều khiển, và chưa có ảnh cột chỉ đường mờ trong game. Cần người dùng chơi thử Prologue để xem 4 check-in và cột chỉ đường.
