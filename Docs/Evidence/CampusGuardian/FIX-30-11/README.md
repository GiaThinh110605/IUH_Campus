# Bằng chứng — Sửa 3 lỗi tồn đọng (30/11/2026)

- **Nhánh:** `minhnhat/fix-billboard-raid-nginx` (tách từ `main` `51cf28d`)
- **Môi trường:** Windows 11, Unity 6000.5.8f1 chạy batchmode (Unity Editor đóng), Docker Desktop, backend Docker Compose.

## 1. Component dùng code Editor trong scene (Missing Script)
- **Nguyên nhân:**
  - Hai class `IUHCampusBillboard` (trong `Editor/IUHFlyingMonsterSetup.cs`) và `BillboardFaceCamera` (trong `Editor/IUHActivitiesSceneSetup.cs`) là MonoBehaviour nằm trong file Editor.
  - Scene nhúng 3 MonoScript (`!u!115`) trỏ tới `Assembly-CSharp-Editor`. **12 component** dùng chúng:
    - 6 thanh máu `Realtime_Hp_Bar` của `SKY_DRONE_PREDATOR_1/2/3`;
    - 6 `Billboard_Prompt` của `IUH_MASCOT_ROBOT`, `IUH_MYSTERY_GIFT`, `MASCOT_QUEST_ITEM_1/2/3`, `IUH_LUCKY_STAR`.
  - Trong Editor thấy 4 component "Missing". Trong bản build thì cả 12 không chạy: các bảng gợi ý không xoay về phía người chơi.
- **Cách sửa:**
  - Thêm `Scripts/Combat/IUHCampusBillboard.cs` (chạy được trong game) và bỏ 2 class trong file Editor. Hai builder Editor giờ gắn class mới.
  - Trong file scene: 12 component trỏ sang GUID script mới, xóa 3 MonoScript nhúng. Diff: +24/−69 dòng, không đổi gì khác.
  - `scene_refcheck.py`: 0 fileID trùng, 0 tham chiếu treo.
- **Test mới** (EditMode, trong `SkyRaidSceneTests`), đã thấy RED trước khi sửa:
  - `Scene_HasNoMissingScripts`: trước khi sửa phát hiện 4 thanh máu bị lỗi;
  - `Scene_HasNoEditorOnlyComponents`.

## 2. Tập kích bầu trời — 3 lỗi nhỏ
| Lỗi | Sửa | Test (RED → GREEN) |
|---|---|---|
| Đang tập kích mà vào trận match-3 thì địa điểm vẫn mất máu | `IUHSkyRaidDirector.AnyPaused`: khi match-3 đang chặn điều khiển, drone ngừng bắn (lính, loạt đạn trùm, drone bảo vệ). Thoát trận thì bắn lại | `Raid_PausesWhileMatch3Blocks` |
| Lái drone (U) thì chuột trái kích hoạt cả súng đi bộ | `IUHCampusCombatManager.IsOnFootCombatBlocked`: tắt súng đi bộ (và tên lửa, kỹ năng) khi đang trong match-3 **hoặc đang lái drone** | `OnFootCombat_BlockedWhileFlyingTheDrone` |
| Hủy tập kích giữa chừng thì lịch không chạy lại | `AbortRaid()` gọi `m_Schedule.Complete()` | `Abort_LetsTheScheduleRunAgain` |

## 3. nginx 502 sau khi build lại `api`
- **Nguyên nhân:** `upstream guardian { server iuh-guardian-api:5001; }` chỉ phân giải tên lúc nginx khởi động, nên giữ mãi IP cũ của container.
- **Sửa:** `resolver 127.0.0.11 valid=10s` (DNS của Docker) và `proxy_pass` qua biến `$guardian_api`. nginx tra lại tên tối đa 10 s một lần.
- **Test:** `test_nginx_re_resolves_api_after_rebuild` (RED → GREEN). `pytest Server/tests`: **140/140**.
- **Chạy thật:**
  1. Tạo lại nginx với cấu hình mới.
  2. Dùng một container tạm giữ IP cũ, rồi tạo lại `api`: IP đổi `172.21.0.6` → `172.21.0.7`.
  3. `/health` qua nginx vẫn trả **200**, nginx không khởi động lại.
  4. Xóa container tạm.

## Kiểm thử Unity (batchmode)
- **EditMode:** 207/207.
- **PlayMode:** 106/107. Test fail còn lại là `ActualPlayerStableGroundingPlayModeTests`, lỗi đã biết `WaitForEndOfFrame` chỉ xảy ra ở batchmode.
- `CameraGroundGuardTests.LookingUp_UnderLowAwning_UsesFloorNotAwning` (test của PR #59) fail ở batchmode, pass trong Editor.
  - Nguyên nhân: batchmode chạy khung hình nhanh hơn bước vật lý, nên collider vừa tạo chưa được đồng bộ.
  - Đã thêm `Physics.SyncTransforms()` trong phần dựng cảnh của test. Chạy riêng: 4/4.

## Chưa kiểm
- Chưa chơi tay: vào trận match-3 trong lúc tập kích, lái drone và bắn.
- Chưa build để xem các bảng gợi ý xoay theo camera trong bản build.

## Playtest 30/11 (đợt 2): tập kích + match-3, đi xuyên vật thể, camera

Môi trường: Unity 6000.5.8f1 Editor qua MCP, Windows 11. Commit `958a153`..`907073f`.

| Lỗi | Nguyên nhân | Sửa | Test (RED → GREEN) |
|---|---|---|---|
| Tập kích và match-3 cùng lúc | Quái tự kéo vào match-3 sau 2 giây đứng gần, kể cả khi đang tập kích | `IUHMonsterEncounter`: không vào trận khi `IUHSkyRaidDirector.AnyRunning`, hiện "Đang bị tập kích: hạ drone trước!" | `SkyRaidDirectorTests.Raid_MonsterDoesNotStartMatch3` |
| Đi xuyên canteen, thư viện, bàn ghế, chậu hoa | Mỗi tòa nhà chỉ có 1 hộp "Building shell" nhỏ hơn mesh; hiên canteen, sảnh cổng, gian hàng lễ hội, chậu hoa không có collider | `IUH/Campus/Add Missing Colliders`: thêm 52 MeshCollider + 10 hộp chậu hoa. Lá cây, cỏ, phản chiếu kính vẫn đi xuyên | `CampusCollisionSceneTests` (3 test) |
| Camera sát nhân vật, không thấy toàn thân | Khoảng cách cố định 3.6 m | `IUHCameraZoom`: mặc định 6 m, lăn chuột 2.5–10 m (lưu PlayerPrefs), bật tránh tường | `CameraZoomTests` (4 test) |
| Camera bị kéo sát 2 m khi bật tránh tường | Collider trang trí của drone Guardian bay sau lưng | Collider drone chuyển sang layer Ignore Raycast (tia ngắm súng cũng không còn trúng drone) | `CameraZoomTests.GuardianDrone_DoesNotPullCameraIn` |

Collider mới làm 3 điểm tập kích chạm công trình (`Targets_ClearOfBuildingsAndSpreadOut`), đã dời: sân khấu +1.6 m, đài phun nước (0,2) → (3,−1.5), thư viện 1.6 m ra phía sân.

Kết quả chạy trong Editor: EditMode **210/210**, PlayMode **112/112**, Console 0 lỗi. 26 điểm (người chơi, quái, NPC, vật phẩm) không bị kẹt trong collider mới.

Ảnh: `camera-before-drone-blocks.png` (drone kéo camera sát lưng), `camera-after-whole-body.png` (6 m, thấy toàn thân), `camera-after-wall.png` (đứng sát tường canteen, camera dừng trước tường).

Chưa kiểm tra tay: cảm giác camera khi chạy qua cây/cột (có thể giật nhẹ khi vật đi ngang camera).

## Bàn ghế dù hiên canteen (Poly Pizza)

- Bỏ mặt bàn tròn 2.6 m lơ lửng, 12 tấm ghế không chân, 3 cột đồng (mesh `Teak timber`, `Dark bronze`) và cắt 3 tán dù phẳng khỏi mesh `Canteen awning` (264 → 120 đỉnh; mái hiên sọc của tòa nhà giữ nguyên).
- Đặt 3 bộ `PF_Campus_WoodTable` + 6 `PF_Campus_WoodStool` + `PF_Campus_PatioUmbrella` tại x = −44, −33, −22 trên mặt lát gạch (y 0.24), tránh rương, 2 NPC, quái Orc và tường bồn cỏ (kiểm tra OverlapBox: 0 chồng lấn).
- Nguồn và license: `Assets/IUH_Campus/ThirdParty/PolyPizza/CampusSeating/SOURCE.md`, `Docs/Credits.md`.
- Test: `CampusCollisionSceneTests.CanteenTerrace_UsesPolyPizzaSeating` (RED → GREEN). EditMode 211/211.
- Ảnh: `canteen-seating-overview.png`, `canteen-seating-ingame.png`.

## Playtest 30/11 (đợt 3): chân lún dưới đất, quái combat còn nhỏ

- **Chân lún:** quét lưới 1 m toàn khuôn viên so bề mặt nhìn thấy với bề mặt va chạm. Tìm ra 4 mặt sàn không có collider: đá vườn 0.32 m (1175 điểm), lát hiên canteen 0.24 m (297), đá vườn đài phun nước cong 0.25 m (92), lát quanh đài phun nước 0.12 m (84). `IUHCampusColliderPass` hạ ngưỡng từ 0.35 m xuống 0.1 m (vẫn dưới bậc leo 0.35 m của nhân vật).
- **Sảnh cổng:** 3 bậc lên 0.6 m rồi rơi về mặt đất trước tòa nhà, nên đứng trên đó trông như lún. Thêm `Portico landing` (mặt sàn 0.6 m từ bậc trên cùng tới bệ tòa nhà). Ảnh `portico-landing-after.png`.
- Mô phỏng `CharacterController.Move`: lên hiên canteen đứng ở y 0.23 (sàn 0.24), lên sảnh đứng ở y 0.59 (sàn 0.6).
- Nâng 10 vật đứng trên các mặt sàn đó lên đúng mặt sàn: quái Orc, phục kích canteen, 1 quái phục kích vườn, 3 rương, điểm check-in đài phun nước, 3 NPC.
- Đi thử vào kính cửa sổ của mọi tòa nhà: không lọt (ảnh 1 trong playtest là bước lên bệ cửa sổ thấp hơn 0.35 m).
- **Quái combat:** `Match3BattleStage` cao quái 2.3 → 3.0 m, phần màn hình cho vật cao nhất 0.6 → 0.78, chân 0.1 → 0.04. Sinh viên giữ 47% chiều cao màn hình; quái 78% (trước 60%), đầu dưới thanh HP. Ảnh `combat-monster-bigger.png`.
- Test: `CampusCollisionSceneTests` (MinHeight 0.1, `PorticoSteps_LeadToALanding`), `BattleStageFramingTests` (RED → GREEN); `ArenaFramingTests` đổi kỳ vọng 2.3 → 3. EditMode **213/213**, PlayMode **112/112**.

## Playtest 30/11 (đợt 4): chân vẫn lún ở canteen và sân khấu

Nguyên nhân không phải collider (sân khấu: va chạm 0.70 m = mặt nhìn thấy 0.70 m) mà ở `IUHVisualFeetGrounder` (dịch model cho chân chạm mặt sàn nhìn thấy):

1. `ThirdPersonController` (Starter Assets, đã chỉnh từ trước, không sửa theo AGENTS.md) coi là chạm đất khi gốc lơ lửng tới 0.45 m. Lúc xuất hiện gốc lơ lửng ~0.4 m.
2. Grounder hiệu chỉnh 1 lần lúc đó (offset −0.4 m) và chỉ cho lệch ±0.15 m → khi gốc đứng đúng sàn (canteen, sân khấu) model vẫn bị hạ ≥0.25 m: **lún −0.248 m** (đo trong test).
3. Lần đo đế giày đầu tiên còn là tư thế rơi (chân thấp hơn 0.11 m) → sau khi sửa (1)(2) chân lại **nổi 0.11–0.14 m**.

Sửa: mốc hiệu chỉnh theo đế giày so với gốc (không phụ thuộc lơ lửng), biên độ ±0.45 m, đo lại đế giày mỗi khi đứng yên trên đất.

Đo trong game (Body mesh bake, đế giày − mặt sàn khi đứng yên): xuất hiện 0.032, sân khấu 0.032, canteen 0.032, quảng trường khi gốc lơ lửng 0.45 m: 0.032 (khe 0.03 = độ cao mặt lát nhìn thấy so với mặt va chạm). Ảnh `stage-feet-after.png`.

Test: `ActualPlayerStableGroundingPlayModeTests.CalibratedWhileHovering_SoleStillMeetsFloorOnceRootLands` (RED −0.248 → RED +0.114 → GREEN). EditMode **213/213**, PlayMode **113/113**, Console 0 lỗi.

## Playtest 30/11 (đợt 5): đi trên không, nhảy lơ lửng lâu

Ghi vị trí gốc nhân vật từng frame trong play mode (đứng yên giữa quảng trường, sàn y = 0):

1. **Đi trên không:** `IUHConceptPreviewController.Update` có đoạn "giải cứu lọt đất" chạy khi `y < 0.05`. Nhưng gốc nhân vật đứng đúng trên sàn y = 0 nằm ở khoảng −0.01 đến 0.03, nên mỗi lần chạm sàn lại bị dịch lên **0.250 m**. Controller vẫn tính là chạm đất (dải 0.45 m), nên nhân vật treo ở đó. Log: 0.027 → 0.250 → 0.229 … 0.020 → 0.250, lặp mãi. Sửa: chỉ giải cứu khi `y < −0.5` (`IsBelowWorld`).
2. **Treo sau khi rơi:** trong dải 0.45 m, controller tắt trọng lực, và khi đứng yên vận tốc rơi = 0. Thêm `IUHPlayerGroundSnap`: chạy sau controller, kéo gốc xuống sàn khi cách 0.03–0.6 m và không đang đi lên, không chạy khi bay drone (`LockMovementAndGravity`).
3. **Nhảy lâu:** đỉnh 1.76 m, bay **1.08 s**. Có hai nguyên nhân: đi lên qua 0.45 m đầu không có trọng lực, và ở đỉnh bộ đếm "giữ chạm đất 0.25 s" làm treo. Người dùng đồng ý sửa ngoại lệ trong `ThirdPersonController.GroundedCheck` (đoạn hysteresis do nhóm tự thêm): khi đang bay lên thì không tính là chạm đất, và sau khi đã nhảy thì không giữ chạm đất ở đỉnh. Scene: JumpHeight 1.4 → 1.0, Gravity −15 → −22.

Đo trong game sau khi sửa:
- Đứng nhảy 4 lần: đỉnh 1.02–1.03 m, bay **0.62–0.63 s**; vừa chạy vừa nhảy 0.60 s.
- Gốc khi đứng: −0.01 trên sàn 0, 0.11 trên lát 0.12, 0.23 trên hiên canteen 0.24, 0.30–0.31 trên đá 0.32.
- Đế giày − sàn: khi đứng yên −0.01–0.03 m, khi đi −0.03–0.11 m theo nhịp bước.

Test:
- `PlayerGroundSnapPlayModeTests`: 3 test (lơ lửng 0.3 m thì hạ xuống, đang nhảy lên thì không kéo xuống, cao 2 m thì để controller rơi), RED → GREEN.
- `PlayerJumpSceneTests`: thời gian bay ≤ 0.7 s, cao ≥ 1 m, có snap; RED → GREEN.
- `FallThroughRescueTests`: RED → GREEN.
- EditMode **217/217**, PlayMode **116/116**, Console 0 lỗi.

## Playtest 30/11 (đợt 6): bậc thang vô hình gần sân khấu

- Mô phỏng `CharacterController.Move` theo 4 hướng, mỗi hướng đi các đường cách nhau 1.5 m, phủ vùng x −5..55, z −35..5. Tìm điểm gốc nhân vật cao hơn mặt sàn dưới tâm hơn 0.1 m và ghi vật đang đỡ. `Combat_Basket/Basket_Floor` có 453 điểm, xa nhất tới (1.3, −17), trong khi giỏ khinh khí cầu ở (6, −10).
- Nguyên nhân: `IUHAerialCombatSceneSetup` đặt BoxCollider 3.8 × 0.4 × 3.8 theo đơn vị cục bộ trên khối trụ scale 3.6 × 0.15 × 3.6, thành hộp **13.7 × 13.7 m** cao 0.3 m quanh giỏ rộng 3.6 m.
- Sửa scene và script: hộp 1 × 2 × 1 cục bộ = 3.6 × 0.3 × 3.6 m, mặt trên 0.45 m, khớp sàn giỏ nhìn thấy. Quét lại không còn điểm nào; các điểm còn lại là mép thật (bậc sân khấu, viền lát đài phun nước, ghế băng).
- Test `CampusCollisionSceneTests.BoxColliders_DoNotStickOutOfTheirOwnMesh` (mọi BoxCollider không rộng hơn mesh của chính nó quá 1 m): RED (chỉ Basket_Floor) → GREEN. EditMode **218/218**, PlayMode **116/116**, Console 0 lỗi.
