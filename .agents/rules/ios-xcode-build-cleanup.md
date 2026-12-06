# Quy tắc Quản lý Bản Build iOS / Xcode (Xcode Build Cleanup)

Áp dụng cho toàn bộ quá trình export dự án Unity sang iOS / Xcode trong `IUH_Campus`.

## 1. Thư mục chuẩn duy nhất
- Chỉ xuất bản build Xcode mới nhất vào **`Builds/iOS/IUH_Campus/`** (`Builds/iOS/IUH_Campus/Unity-iPhone.xcodeproj`).
- Không tạo thêm các thư mục export song song như `Build_iOS/`, `Builds/iOS/Unity-iPhone.xcodeproj` (nằm trực tiếp dưới `Builds/iOS/`), hoặc các bản sao đánh số ngày/phiên bản.

## 2. Xóa các bản Xcode cũ ngay khi có bản mới
- **Bắt buộc:** Ngay sau khi export thành công bản Xcode mới nhất (0 lỗi), phải **xóa toàn bộ các bản Xcode cũ hơn** (bao gồm `Build_iOS/` và mọi file/thư mục build cũ như `Classes`, `Data`, `Frameworks`, `Il2CppOutputProject`, `Libraries`, `MainApp`, `Unity-iPhone`, `Unity-iPhone Tests`, `Unity-iPhone.xcodeproj`, `UnityFramework`, `Info.plist`, `LaunchScreen-*`, `*_BurstDebugInformation_DoNotShip` nằm ngoài thư mục bản mới nhất).
- Chỉ giữ lại **duy nhất 1 bản Xcode mới nhất** trên đĩa để tránh nhầm bản khi mở Xcode và tiết kiệm dung lượng.

## 3. Kiểm tra Git
- Không bao giờ stage hoặc commit `Builds/`, `Build_iOS/`, hoặc bất kỳ file build Xcode nào lên Git.
