# Minigame ném bóng rổ — Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Một sân bóng rổ nhỏ 1 rổ ở campus; mỗi lượt 5 quả, mỗi quả canh HƯỚNG rồi LỰC (xanh = chuẩn), thưởng Vàng.

**Architecture:** Luật thuần (vùng màu, kết quả, độ khó, thưởng) trong asmdef `IUHCampus.Guardian.Basketball.Core` không phụ thuộc Unity, test EditMode. `IUHBasketballCourt` (Assembly-CSharp) chạy phiên chơi, khóa nhân vật, bay bóng theo quỹ đạo tính sẵn; `IUHBasketballHUD` dựng uGUI bằng code. Sân dựng bằng menu Editor.

**Tech Stack:** Unity 6000.5.8f1 URP, uGUI (legacy Text như `IUHSkyRaidHUD`), NUnit EditMode/PlayMode, Unity MCP để chạy test.

**Spec:** `Docs/superpowers/specs/2026-11-30-basketball-minigame-design.md`

## Global Constraints
- Chữ HUD tiếng Việt: "Bóng {n}/5 · Kỷ lục {b}/5", "HƯỚNG", "LỰC", "[Space / Click] Chốt", "[Esc] Thoát", gợi ý "[E] Ném bóng rổ".
- Thưởng: +5 Vàng mỗi quả vào; 5/5 thêm +10 Vàng; qua `IUHGuardianInventory.Instance.AddGold(int)`.
- Kỷ lục: PlayerPrefs key `IUH_BASKETBALL_BEST`.
- Thông số: xanh 0.20, −0.025 mỗi quả vào, tối thiểu 0.08; mỗi vùng cam 0.15; con trỏ 0.9 vòng/s, +0.15 mỗi quả vào; rổ 3.05 m; vạch ném cách rổ 4.5 m; sân tâm (47, 0, −30) (dời từ (34, 0, 26) theo yêu cầu 30/11).
- Không asset tải ngoài, không sửa Starter Assets, không bóng Rigidbody. Stage chọn lọc; không commit csproj/slnx/.mat tự ghi.

## Review Focus
1. Esc thoát minigame không được đồng thời mở khóa chuột của `IUHConceptPreviewController` (frame thoát vẫn phải chặn) → Task 3 test `Exit_BlocksExplorationInputOnTheExitFrame`.
2. Space/click chốt HƯỚNG không được chốt luôn LỰC trong cùng frame → Task 3 test `OneLockPerPress`.
3. Tập kích bắt đầu giữa lượt → tự thoát, nhân vật đi lại được → Task 3 test `RaidStarting_EndsTheSession`.
4. Bấm E khi đang match-3/tập kích không mở minigame → Task 3 test `CannotStart_DuringRaid`.
5. Chạy menu dựng sân hai lần không tạo sân trùng → Task 4 test `Apply_IsIdempotent`.

---

### Task 1: Luật chơi (Core asmdef)

**Files:**
- Create: `Assets/IUH_Campus/Scripts/Guardian/Basketball/Core/IUHCampus.Guardian.Basketball.Core.asmdef` (`noEngineReferences: true`)
- Create: `.../Basketball/Core/BasketballRules.cs`
- Test: `.../Basketball/Tests/Editor/IUHCampus.Guardian.Basketball.Tests.asmdef`, `BasketballRulesTests.cs`

**Interfaces — Produces:**
- `enum ShotZone { Green, Orange, Red }`, `enum ShotOutcome { Score, RimOut, MissLeft, MissRight, MissShort, MissLong }`
- `static class BasketballRules`: `const int BallsPerRound = 5, GoldPerBasket = 5, PerfectBonus = 10;` `float GreenWidth(int made)`, `const float OrangeWidth = .15f`, `float CursorSpeed(int made)` (vòng/giây), `float Cursor(float seconds, float speed)` → 0..1 tam giác (0→1→0, chu kỳ 1/speed), `ShotZone ZoneAt(float t, int made)` (đối xứng quanh 0.5), `ShotOutcome Resolve(float dirT, float powT, int made)`, `int Reward(int made)`.
- Resolve: hướng đỏ → MissLeft (t<.5)/MissRight; else lực đỏ → MissShort (t<.5)/MissLong; else cả hai xanh → Score; else RimOut.

- [ ] Step 1: tests — `ZoneAt(.5f,0)==Green`, `ZoneAt(.5f±.11f,0)==Orange`, `ZoneAt(.05f,0)==Red`; `GreenWidth(0)==.2f`, `GreenWidth(10)==.08f`; `CursorSpeed(2)==1.2f`; `Cursor(0,1)==0`, `Cursor(.5f,1)==1`, `Cursor(.25f,1)==.5f`; Resolve cases (`(.5,.5)→Score`, `(.38,.5)→RimOut`, `(.02,.5)→MissLeft`, `(.98,.02)→MissRight`, `(.5,.02)→MissShort`, `(.5,.98)→MissLong`); `Reward(0)==0`, `Reward(3)==15`, `Reward(5)==35`.
- [ ] Step 2: chạy (MCP `run_tests` EditMode, filter `BasketballRulesTests`) → FAIL (không biên dịch).
- [ ] Step 3: viết `BasketballRules.cs`.
- [ ] Step 4: chạy lại → PASS.
- [ ] Step 5: commit `feat(basketball): shot rules - zones, outcomes, difficulty, reward`.

### Task 2: HUD

**Files:** Create `Assets/IUH_Campus/Scripts/Guardian/Basketball/IUHBasketballHUD.cs` (Assembly-CSharp, namespace `IUHCampus.Guardian.Basketball`).

**Interfaces — Produces:** `static IUHBasketballHUD Create()`; `void SetPrompt(bool visible)`; `void ShowGame(bool visible)`; `void SetStatus(int ball, int made, int best)` (5 chấm bóng: vào = cam, chưa ném = xám, trượt = mờ); `void SetDirection(float cursor, float green, bool active)`; `void SetPower(float cursor, float green, bool active)`; `string StatusText` (đọc cho test).
- Bố cục theo ảnh demo: trái trên bóng + chữ; dưới giữa thanh HƯỚNG ngang 5 vùng + "[Space / Click] Chốt"; phải thanh LỰC dọc; phải trên "[Esc] Thoát"; gợi ý "[E] Ném bóng rổ" giữa dưới khi đứng ở vạch. Vùng tính lại theo `green` và `BasketballRules.OrangeWidth`.
- Kiểm chứng ở Task 3 (test PlayMode đọc `StatusText`) và ảnh chụp ở Task 5. Commit cùng Task 3.

### Task 3: Phiên chơi trên sân

**Files:**
- Create: `Assets/IUH_Campus/Scripts/Guardian/Basketball/IUHBasketballCourt.cs`
- Modify: `Assets/IUH_Campus/SharedCampusConcept/Scripts/IUHConceptPreviewController.cs` (`IsAnyUIOpen` thêm `IUHBasketballCourt.BlocksExplorationInput`)
- Test: `Assets/IUH_Campus/Scripts/Guardian/Basketball/Tests/PlayMode/` asmdef + `BasketballCourtTests.cs` (reflection như `SkyRaidDroneTests`)

**Interfaces — Consumes:** Task 1, Task 2. **Produces:**
- Fields: `[SerializeField] Transform m_ThrowSpot, m_Rim;` `float m_SpotRadius = 1.2f`.
- `static bool BlocksExplorationInput` (đang chơi hoặc vừa thoát frame này), `bool IsActive`, `enum Phase { Idle, Direction, Power, Flight }`, `Phase CurrentPhase`, `int Ball`, `int Made`.
- `bool TryStart(Transform player)` (false khi đang match-3 `BlocksExplorationInput`, `IUHSkyRaidDirector.AnyRunning`, hoặc player ngoài vòng); `void Lock()` (chốt bước hiện tại); `void Exit()`; `static ShotOutcome LastOutcome`.
- Input trong `Update`: E (gần vạch) → TryStart; Space/LMB → Lock (tối đa 1 lần mỗi frame); Esc → Exit. Input System + legacy như `ThirdPersonController`.
- Khi bắt đầu: `ThirdPersonController.ResetMotion()`, `enabled=false`, `SetCameraOrientation(rim − player)`, quay nhân vật về rổ. Exit: bật lại.
- Flight: bóng (sphere, vật liệu `M_Basketball`) từ ngực nhân vật bay parabol tới đích theo outcome (Score: tâm rổ rồi rơi xuống; RimOut: mép vành rồi bật ra; MissLeft/Right: lệch 1.5 m; Short: rơi trước rổ 1.5 m; Long: chạm bảng bật ngược), ~0.9 s, rồi quả tiếp. Hết 5 quả: thưởng `Reward(Made)`, cập nhật kỷ lục, nổi chữ `IUHCombatFloatingText`, `Exit()`.
- Tập kích bắt đầu (`AnyRunning`) khi đang chơi → `Exit()`.

- [ ] Step 1: tests — `GreenGreen_ScoresAndPaysGold` (đặt cursor bằng `SetCursorForTest(float dir, float pow)` internal-public, Lock×2, chờ bay → Made==1); `OneLockPerPress` (gọi Lock hai lần cùng frame → Phase==Power); `FiveBalls_PaysRewardAndEnds` (5 quả xanh → Gold +35, IsActive false, best=5); `Exit_RestoresMovement_AndBlocksExplorationInputOnTheExitFrame`; `CannotStart_DuringRaid` (set `AnyRunning` qua reflection); `RaidStarting_EndsTheSession`.
- [ ] Step 2: chạy → FAIL.
- [ ] Step 3: viết `IUHBasketballCourt` + `IUHBasketballHUD` + sửa `IsAnyUIOpen`.
- [ ] Step 4: chạy → PASS; Console 0 lỗi.
- [ ] Step 5: commit `feat(basketball): throw session, HUD and ball flight`.

### Task 4: Dựng sân trong scene

**Files:**
- Create: `Assets/IUH_Campus/Editor/IUHBasketballCourtBuilder.cs` (menu `IUH/Campus/Add Basketball Court`, `public static GameObject Apply(Scene)`)
- Create: `Assets/IUH_Campus/Materials/Basketball/M_Court_Blue.mat`, `M_Court_Orange.mat`, `M_Court_Line.mat`, `M_Hoop_Pole.mat`, `M_Backboard.mat`, `M_Rim.mat`, `M_Basketball.mat`, `M_ThrowSpot.mat` (URP Lit, tạo bằng builder)
- Modify: scene `IUH_SharedCampus_Concept.unity`
- Test: `Assets/IUH_Campus/Editor/Player/Tests/BasketballCourtSceneTests.cs`

**Sân (root `BASKETBALL_COURT`, tâm (47, 0, −30)):** nền xanh 8×10 m dày 0.02 (mặt 0.02, collider để đi được), vùng cấm cam 3.6×4.8, vạch trắng (biên, vạch ném, vòng cung) bằng hộp mỏng 0.06; rổ ở đầu +z: cột (collider), bảng 1.8×1.05 (đáy 2.9), vành = 16 hộp nhỏ bán kính 0.23 tâm cao 3.05 cách bảng 0.38, `Rim` transform tại tâm vành; `ThrowSpot` cách tâm vành 4.5 m theo −z, vòng sáng cyan (không collider). Gắn `IUHBasketballCourt` vào root, nối `m_ThrowSpot`, `m_Rim`.

- [ ] Step 1: tests — `Court_ExistsOnce_AtSportsCorner` (đúng 1 root, |tâm−(34,0,26)|<1); `Rim_IsRegulationHeight` (3.05±0.02); `ThrowSpot_IsFourAndAHalfMetresFromRim` (khoảng cách ngang 4.5±0.1); `Court_DoesNotOverlapOtherSolids` (OverlapBox vùng sân, bỏ con của court và mặt đất `Campus ground`); `Apply_IsIdempotent` (Apply lần 2 trả về root cũ, vẫn 1 root); `Court_HasPlayableComponent`.
- [ ] Step 2: chạy → FAIL.
- [ ] Step 3: viết builder, chạy menu, lưu scene (scene `isDirty=false` trước khi sửa).
- [ ] Step 4: chạy → PASS; Missing Script = 0; `CampusCollisionSceneTests` vẫn pass.
- [ ] Step 5: commit `feat(basketball): small one-hoop court in the sports corner` (scene + mat + meta + builder + test).

### Task 5: Chơi thật và bằng chứng

- [ ] Play mode: đi tới vạch, E, chụp HUD bước HƯỚNG và LỰC, ném 5 quả (có cả quả trượt), kiểm tra Vàng tăng đúng, Esc giữa lượt, chuột khóa lại bình thường.
- [ ] Toàn bộ EditMode + PlayMode (ghi rõ 6 test AR có sẵn trên main nếu vẫn fail).
- [ ] `Docs/Evidence/CampusGuardian/BASKETBALL-30-11/README.md` + ảnh; commit `docs(evidence): basketball minigame`.
