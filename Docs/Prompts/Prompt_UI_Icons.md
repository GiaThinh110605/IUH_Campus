# Prompt — Icon game-icons.net cho khối combat, nút Skill, Shop và Kho đồ

Bạn là agent lập trình làm việc trực tiếp trong repo Unity **IUH Campus Guardian** (thư mục gốc `D:\IUH\CongNgheMoi\CK\IUH_Campus`). Trả lời và ghi tài liệu bằng **tiếng Việt**.

## 0. Đọc trước khi làm (bắt buộc)
- `AGENTS.md`, `.agents/rules/coding-standards.md`, `.agents/rules/unity-standards.md`, `.agents/rules/match3-combat.md`, `.agents/skills/free-asset-sourcing/SKILL.md`. Luật dự án luôn ưu tiên hơn thói quen của bạn.
- `Docs/BAN_GIAO_CLAUDE_CODE.md` mục 4 (commit scene an toàn) và mục 5 (Unity MCP).
- Code liên quan:
  - `Assets/IUH_Campus/Scripts/Guardian/Match3/Match3BoardView.cs`: các field `m_SpriteSword/Shield/Energy/Heal/Purify`, hàm `GetSpriteForType`.
  - `Assets/IUH_Campus/Scripts/Guardian/Match3/Match3TileView.cs`: mỗi ô chỉ là một `Image` hiển thị sprite icon.
  - `Assets/IUH_Campus/Scripts/Guardian/Match3/Match3CombatManager.cs`: `m_SkillButton`, `m_SkillButtonText`, đoạn cập nhật nút ở khoảng dòng 674–681.
  - `Assets/IUH_Campus/Scripts/Guardian/IUHUpgradeShopUI.cs`:
    - `RefreshAllUI` (nhãn Vàng `m_TxtGold`);
    - `RefreshUpgradeRow` (3 dòng nâng cấp Kiếm/Khiên/Sinh lực);
    - `RefreshInventoryTab`, `CreateInventoryRow`, `CreateUseButton` (dòng kho đồ dựng bằng code).

## 1. Bối cảnh
Shop/kho đồ (phím B) hiện chỉ có chữ. Khối match-3 đang dùng hình tự vẽ `Assets/IUH_Campus/Textures/Guardian/gem_*.png`. Người dùng đã tải 12 icon PNG 512×512 nền trong suốt từ **game-icons.net** (license **CC BY 3.0**) vào:

`Assets/IUH_Campus/ThirdParty/Icons/GameIcons/`

| File | Dùng cho | Ghi chú |
|---|---|---|
| `sword.png` | Khối **Kiếm** (`TileType.Sword`) + icon dòng nâng cấp Kiếm | có sẵn nền đỏ bo góc |
| `shield.png` | Khối **Khiên** (`TileType.Shield`) + icon dòng nâng cấp Khiên | nền xanh dương |
| `electric.png` | Khối **Năng lượng** (`TileType.Energy`) | nền vàng |
| `heal.png` | Khối **Hồi máu** (`TileType.Heal`) + icon dòng nâng cấp Sinh lực | nền xanh lá |
| `lotus.png` | Khối **Thanh tẩy** (`TileType.Purify`) | nền tím |
| `skill.png` | Icon nút **Skill** trong combat (`BtnSkill`) | nền vàng |
| `coin.png` | Icon cạnh số **Vàng** trong shop | trắng, không nền |
| `health-potion.png` | Vật phẩm hồi máu (tên chứa "Bình", "Dược", "HP)") | trắng, không nền |
| `minerals.png` | Tinh thể (tên chứa "Tinh Thể", "Mảnh") + icon mặc định | trắng, không nền |
| `ram.png` | Lõi dữ liệu (tên chứa "Lõi Dữ Liệu") | trắng, không nền |
| `battery.png` | Lõi năng lượng (tên chứa "Năng Lượng") | trắng, không nền |
| `ribbon-medal.png` | Huy hiệu (tên chứa "Huy Hiệu") | trắng, không nền |

**Không đổi màu, không vẽ lại, không đổi tên các file PNG.** Người dùng đã chọn màu.

## 2. Phạm vi — chỉ làm các mục sau

### Mục 1 — Import và ghi nguồn
- Import settings cho cả 12 file:
  - Texture Type = Sprite (2D and UI), Sprite Mode = Single, Alpha Is Transparency = bật;
  - Generate Mip Maps = tắt, Filter = Bilinear, Max Size = 256, Compression = High Quality;
  - Wrap Mode = Clamp.
- Tạo `Assets/IUH_Campus/ThirdParty/Icons/GameIcons/SOURCE.md`: bảng `file | tên icon trên game-icons.net | link | tác giả | license CC BY 3.0`.
  - Tên file là tên icon trên trang (ví dụ `https://game-icons.net/...` tìm theo tên).
  - Nếu bạn không truy cập được web để tra tác giả, ghi `TODO: tác giả` và **liệt kê trong báo cáo cuối** để người dùng điền. Không bịa tên tác giả.
- Thêm mục "game-icons.net" vào `Docs/Credits.md`, đúng format các mục đang có.

### Mục 2 — Bộ icon dùng chung (không sửa scene)
- Tạo ScriptableObject `IUHIconSet` (file `Assets/IUH_Campus/Scripts/Guardian/IUHIconSet.cs`, namespace `IUHCampus.Guardian`). Field Sprite:
  - `sword`, `shield`, `energy`, `heal`, `purify`, `skill`;
  - `coin`, `potion`, `crystal`, `dataCore`, `energyCore`, `badge`.
- Tạo asset `Assets/IUH_Campus/Resources/Guardian/UI/IUHIconSet.asset`, gán đủ 12 sprite.
- Thêm `public static IUHIconSet Load()`, nạp bằng `Resources.Load<IUHIconSet>("Guardian/UI/IUHIconSet")` và cache lại.
- Thêm hàm thuần `public static ItemIconKind KindFor(string itemName)` với `enum ItemIconKind { Potion, Crystal, DataCore, EnergyCore, Badge }`.
  - So khớp không phân biệt hoa/thường, theo thứ tự ưu tiên:
    1. "Huy Hiệu" → Badge
    2. "Lõi Dữ Liệu" → DataCore
    3. "Năng Lượng" → EnergyCore
    4. "Bình" hoặc "Dược" hoặc "HP)" → Potion
    5. "Tinh Thể" hoặc "Mảnh" → Crystal
    6. còn lại → Crystal
  - Ví dụ: "Lõi Dữ Liệu Hoàng Kim Tối Thượng (+100 HP)" là **DataCore** (quy tắc 2 đứng trước quy tắc 4).
- Thêm `public Sprite ItemSprite(string itemName)` trả sprite theo `KindFor`.

Dùng Resources để **không phải sửa scene** cho shop và nút skill.

### Mục 3 — Khối combat
- `Match3BoardView.GetSpriteForType`: nếu `IUHIconSet.Load()` có sprite cho loại đó thì dùng sprite đó, không thì dùng field cũ trong scene.
  - **Không sửa các field trong scene** và **không xóa** `gem_*.png` (vẫn là dự phòng).
- Kiểm tra trên màn combat thật:
  - viền chọn `SelectionHighlight` (sprite `tile_selected`) vẫn nhìn thấy rõ quanh ô màu;
  - khoảng cách giữa các ô hợp lý;
  - icon không bị méo (`preserveAspect = true` trên `Image` của ô nếu cần).
- Mega Bomb và hiệu ứng nổ hiện có phải giữ nguyên hành vi.

### Mục 4 — Nút Skill
- Thêm vào `BtnSkill` một con `Image` tên "SkillIcon" bằng code lúc khởi tạo (không sửa scene).
  - Sprite `skill`, kích thước khoảng 80% chiều cao nút, đặt bên trái.
  - Chữ của nút dời sang phải, không đè lên icon.
- Khi **chưa đủ Nộ** (nút `interactable = false`): icon mờ (alpha khoảng 0,35). Khi tung được: icon sáng rõ.
- Giữ nguyên chữ hiện có (`⚡ TUNG SKILL (… DMG)` / `Nộ x/y`). Nếu font không hiển thị được ký tự `⚡`, bỏ `⚡` vì đã có icon.

### Mục 5 — Shop và Kho đồ
- **Nhãn Vàng:** thêm icon `coin` (khoảng 28 px) ngay bên trái chữ "… Vàng". Icon tô màu vàng `#FDE047` bằng `Image.color`; hình gốc trắng nên tô màu được.
- **3 dòng nâng cấp:** thêm icon 56–64 px ở mép trái mỗi dòng: Kiếm → `sword`, Khiên → `shield`, Sinh lực → `heal`.
  - Dời tên và mô tả sang phải cho khỏi đè.
  - Icon đặt bằng code lúc mở shop nếu các dòng nằm trong scene; không kéo thả trong scene.
- **Dòng kho đồ** (`CreateInventoryRow`):
  - tăng chiều cao dòng từ 48 lên khoảng 64;
  - thêm icon 48 px bên trái theo `ItemSprite(item.name)`, tô màu theo loại:
    - Potion `#F87171`
    - Crystal `#67E8F9`
    - DataCore `#A78BFA`
    - EnergyCore `#FACC15`
    - Badge `#FDBA74`
  - dời chữ sang phải; nút "SỬ DỤNG" giữ nguyên chức năng.
- Không đổi logic mua, dùng đồ, lưu Vàng. `IUHGuardianInventory` là của Thịnh: **không sửa file đó**.

## 3. Không làm
- Không sửa scene `IUH_SharedCampus_Concept.unity`. Nếu bắt buộc phải sửa, dừng lại và hỏi người dùng.
- Không đổi màu hay vẽ lại icon, không tải thêm asset khác.
- Không sửa `IUHGuardianInventory.cs`, luật match-3 (`Core/`), backend.
- Không chạy builder cũ (`IUH_LEGACY_TOOLS`).
- Không stage `*.csproj`, `*.slnx`, `ProjectSettings/`, `Logs/`, `Assets/Screenshots/`, `.vsconfig`, các `.mat` Unity tự ghi (CombatArena, `Festival LED`, `M_IUH_Sign_Dark`, `M_Mascot_GradCap`…), ảnh/tsv untracked cũ trong `Docs/Evidence`.
- Không `git add -A` hoặc `git add .`; không commit vào `main`; không push.

## 4. Kiểm thử (viết test trước khi sửa code, xem test fail rồi mới pass)
- EditMode (thêm vào thư mục test phù hợp, gọi qua reflection nếu class nằm trong Assembly-CSharp như các test hiện có):
  - `KindFor` đúng với ít nhất 8 tên thật trong game:
    - "Bình Dược Liệu Nano (+50 HP)"
    - "Mảnh Tinh Thể Dữ Liệu Lam"
    - "Huy Hiệu: Khởi Đầu Tương Lai"
    - "Lõi Năng Lượng Bay"
    - "Tinh Thể Dữ Liệu"
    - "Lõi Dữ Liệu Tinh Khiết"
    - "Lõi Dữ Liệu Hoàng Kim Tối Thượng (+100 HP)"
    - một tên lạ bất kỳ → Crystal
  - Asset `IUHIconSet` nạp được và cả 12 sprite khác null.
- PlayMode:
  - Bàn cờ match-3 tạo ra có sprite ô = sprite trong `IUHIconSet` cho mỗi `TileType`.
  - Mở tab Kho đồ với vài món: mỗi `ItemRow` có một `Image` icon đúng sprite.
- Chạy **toàn bộ** EditMode và PlayMode. Ghi số pass/tổng. Console 0 error. Missing Script = 0 (lưu ý: 4 Missing Script trên `SKY_DRONE_PREDATOR_1/3/Realtime_Hp_Bar` là lỗi có sẵn trên `main`, không phải do bạn; ghi rõ nếu thấy).
- Test PlayMode `ActualPlayerStableGroundingPlayModeTests` có thể fail riêng khi chạy `-batchmode` (lỗi `WaitForEndOfFrame` đã biết). Chạy lại nó không có `-batchmode` để xác nhận.

## 5. Bằng chứng
`Docs/Evidence/CampusGuardian/UI-ICONS/README.md` gồm: ngày, nhánh, commit, môi trường, việc đã làm, kết quả test, "Chỗ lệch".

Ảnh chụp ở Game view 1920×1080, mỗi cảnh một ảnh **trước** (chụp trước khi sửa) và một ảnh **sau**:
1. bàn cờ match-3 trong một trận;
2. nút Skill khi chưa đủ Nộ và khi đã đủ Nộ (chỉ ảnh sau);
3. tab Nâng cấp;
4. tab Kho đồ có ít nhất 5 loại vật phẩm khác nhau.

Muốn vào trận nhanh: dùng `IUHMonsterEncounter.TriggerCombat()` trên một quái, thoát bằng `Match3CombatManager.Flee()`. Muốn có nhiều vật phẩm: gọi `IUHGuardianInventory.Instance.AddItem("<tên>", n)` trong Play mode. Chỉ làm trong Play mode, không lưu PlayerPrefs của người dùng sau khi chụp; nếu đã thay đổi thì ghi lại và khôi phục.

## 6. Git
- Nhánh mới `minhnhat/ui-icons` từ `main` mới nhất.
- Đóng Unity trước khi `git switch`, hoặc kiểm tra không sinh `.meta` thừa.
- Commit tách nhỏ, ví dụ:
  - `feat(ui): import game-icons.net icons and icon set`
  - `feat(match3): game-icons tiles and skill button icon`
  - `feat(shop): icons for gold, upgrades and inventory`
  - `docs(evidence): UI-ICONS`
- Asset luôn kèm `.meta`. Kết thúc commit message bằng `Co-Authored-By: Antigravity <noreply@google.com>`.
- **Không push.** Báo cáo cuối liệt kê: commit, file đã sửa, kết quả test, ảnh, việc chưa làm được, mọi chỗ bạn tự quyết khác prompt.
