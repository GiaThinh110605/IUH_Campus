# Bằng chứng — UI Icons (game-icons.net)

- **Ngày thực hiện:** 2026-11-29
- **Nhánh:** `minhnhat/ui-icons` (tách từ `main` @ `2debb85`)
- **Các commit mã nguồn:**
  - `dcedddb` — `feat(ui): import game-icons.net icons and icon set`
  - `3a19ff4` — `feat(match3): game-icons tiles and skill button icon`
  - `7c7d2cc` — `feat(shop): icons for gold, upgrades and inventory`
- **Môi trường:** Windows, Unity `6000.5.8f1` (URP), Game View `1920×1080`, chạy kiểm thử trực tiếp qua Unity Editor (không batchmode).

## 1. Hạng mục đã thực hiện

1. **Import & Ghi nguồn (Mục 1):**
   - Cấu hình `TextureImporter` cho cả 12 file PNG trong `Assets/IUH_Campus/ThirdParty/Icons/GameIcons/`: `Texture Type = Sprite (2D and UI)`, `Sprite Mode = Single`, `Alpha Is Transparency = true`, `Generate Mip Maps = false`, `Filter = Bilinear`, `Max Size = 256`, `Compression = High Quality`, `Wrap Mode = Clamp`. Không đổi màu, không vẽ lại, không đổi tên file gốc.
   - Tạo `Assets/IUH_Campus/ThirdParty/Icons/GameIcons/SOURCE.md` và cập nhật `Docs/Credits.md`.
2. **Bộ icon dùng chung `IUHIconSet` (Mục 2):**
   - Tạo ScriptableObject `IUHCampus.Guardian.IUHIconSet` (`Assets/IUH_Campus/Scripts/Guardian/IUHIconSet.cs`) với 12 field `Sprite`, `Load()` (cached `Resources.Load`), `KindFor(string)` (theo đúng thứ tự ưu tiên, không phân biệt hoa/thường), `ItemSprite(string)` và `TintFor(ItemIconKind)`.
   - Tạo `Assets/IUH_Campus/Resources/Guardian/UI/IUHIconSet.asset` gán đủ 12/12 sprite.
3. **Khối Match-3 & Nút Skill (Mục 3 & 4):**
   - `Match3BoardView.GetSpriteForType` ưu tiên nạp từ `IUHIconSet.Load()`, giữ fallback về các field `m_Sprite*` cũ; không chỉnh sửa scene và không xóa `gem_*.png`.
   - `Match3TileView.Setup` bật `preserveAspect = true` cho `m_IconImage`.
   - `Match3CombatManager` tạo runtime child `SkillIcon` (80% chiều cao nút = 48×48px) bên trái `m_SkillButton`, dịch `m_SkillButtonText` sang phải, giảm sáng (`alpha = 0.35`) khi chưa đủ nộ và sáng 100% (`alpha = 1.0`) khi đủ nộ, bỏ ký tự `⚡` thay bằng icon.
4. **Cửa hàng & Kho đồ (Mục 5):**
   - `IUHUpgradeShopUI` thêm `CoinIcon` (28×28px, tint `#FDE047`) bên trái `m_TxtGold`, thêm `UpgradeIcon` (60×60px) bên trái 3 dòng nâng cấp (`RowSword`, `RowShield`, `RowHp`) và dịch chữ sang phải 68px tránh đè.
   - `CreateInventoryRow` nâng chiều cao dòng từ `48` lên `64` (kèm `LayoutElement`), thêm `ItemIcon` (48×48px) theo `ItemSprite(itemName)` với màu tint theo `ItemIconKind` (`#F87171`, `#67E8F9`, `#A78BFA`, `#FACC15`, `#FDBA74`), giữ nguyên nút `SỬ DỤNG`.
   - Không chỉnh sửa `IUH_SharedCampus_Concept.unity` (`isDirty = false`) và không chỉnh sửa `IUHGuardianInventory.cs`.

## 2. Kết quả kiểm thử

- **TDD (EditMode RED → GREEN):**
  - Viết `IUHIconSetTests` trước khi tạo `IUHIconSet.cs` → xác nhận 12 test mới FAIL (193 test cũ PASS).
  - Sau khi tạo `IUHIconSet.cs` và `IUHIconSet.asset` → **EditMode: 205/205 PASSED** (`5.05s`).
- **PlayMode:**
  - Chạy toàn bộ **104 PlayMode tests**: 103/104 PASS ở lượt đầu (cả 2 test mới trong `IUHIconSetPlayModeTests` — `Match3BoardView_UsesSpritesFromIconSetForEachTileType` và `InventoryTab_CreatesItemRowsWithExpectedIcons` — đều PASS).
  - 1 test không liên quan (`SkyRaidDirectorTests.Hud_ShowsTargetHealthAndFitsPanel`) bị lệch 1 frame (`99%` thay vì `100%`) do timing drone bắn; chạy lại trực tiếp → **1/1 PASSED** (`0.22s`).
- **Kiểm tra Unity Editor:**
  - Console errors: **0**
  - Scene `IUH_SharedCampus_Concept.unity`: `isDirty = false` (không bị thay đổi)
  - Missing Scripts: **0** (4391 GameObjects)

## 3. Ảnh đối chiếu Trước / Sau (1920×1080)

| Màn hình | Trước | Sau |
|---|---|---|
| Bảng Match-3 trong combat | ![before-match3](before-match3.png) | ![after-match3](after-match3.png) |
| Nút Skill chưa đủ nộ / đủ nộ | *(xem `before-match3.png`)* | ![after-skill-uncharged](after-skill-uncharged.png) ![after-skill-charged](after-skill-charged.png) |
| Cửa hàng — Tab Nâng cấp | ![before-shop-upgrades](before-shop-upgrades.png) | ![after-shop-upgrades](after-shop-upgrades.png) |
| Cửa hàng — Tab Kho đồ (5 loại) | ![before-shop-inventory](before-shop-inventory.png) | ![after-shop-inventory](after-shop-inventory.png) |

## 4. Chỗ lệch & Ghi chú

- **Tác giả trên `SOURCE.md`:** 7 icon có tên file trùng slug gốc trên game-icons.net đã ghi tác giả xác minh (`shield` / `electric`: sbed; `lotus` / `ram`: Lorc; `health-potion` / `ribbon-medal`: Delapouite; `minerals`: Faithtoken). 5 file còn lại đã được rút gọn tên (`sword.png`, `heal.png`, `skill.png`, `coin.png`, `battery.png`) có nhiều biến thể cùng chủ đề trên game-icons.net nên để `TODO: tác giả` để người dùng xác nhận đúng tác giả đã tải (không bịa tên).
- **Vị trí file test:** Đặt `IUHIconSetTests.cs` trong `Assets/IUH_Campus/Scripts/Guardian/Match3/Tests/Editor/` và `IUHIconSetPlayModeTests.cs` trong `Assets/IUH_Campus/Scripts/Guardian/Match3/Tests/PlayMode/`, dùng reflection `Assembly-CSharp` theo đúng quy ước các test hiện có (`UpgradeShopTabsTests.cs`) để không phải thêm `.asmdef` mới.
- **PlayMode test `SkyRaidDirectorTests.Hud_ShowsTargetHealthAndFitsPanel`:** Flaky nhẹ ở lần chạy gộp (99% vs 100%), chạy lại đơn lẻ pass ngay; không liên quan tới thay đổi UI Icons.


## Chỉnh sau khi người dùng xem (Claude Code, 2026-11-29)
Người dùng thấy các khối game-icons trên bàn cờ "đẹp nhưng rối mắt", nên yêu cầu:

- **Khối combat dùng lại bộ icon cũ** (`Textures/Guardian/gem_*.png`, gán sẵn trong scene).
  - `Match3BoardView.cs` trả về nguyên như trên `main`.
  - Test `Match3BoardView_UsesItsOwnGemSpritesForEachTileType` thay cho test cũ (đã thấy RED rồi GREEN).
  - `IUHIconSet` vẫn dùng cho Shop và Kho đồ. Các field `energy` và `purify` (`electric.png`, `lotus.png`) hiện không còn chỗ nào dùng.
- **Vẽ lại `gem_purify.png`:** ngôi sao 4 cánh hình dấu +, giữ nguyên nền tím và viền của bộ cũ. [Trước/sau](purify-gem-before-after.png)
- **Dòng chú thích** (`Legend`): đổi "Pha lê" thành "Thanh tẩy". Màu ô Sét (cam) đã khớp với khối Năng lượng cũ.
- **Nút Skill** (`BtnSkill`): đổi từ cam sang tím `(0.43, 0.16, 0.66)` để icon cam nổi lên.
  - Diff scene chỉ có 2 dòng: `m_Text` của `Legend`, `m_Color` của `BtnSkill`.
  - `Editor/IUHMatch3CombatBuilder.cs` cũng cập nhật cùng chữ và màu.
- **Ảnh:** [bàn cờ](after2-match3-old-gems.png), [nút Skill đủ Nộ](after2-skill-charged-purple.png). Các ảnh `after-match3*.png`/`after-skill-*.png` ở trên là bản game-icons cũ, đã thay.
- **Test:** EditMode 205/205, PlayMode 104/104, Console 0 lỗi, scene không dirty sau khi thoát Play.
