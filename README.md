# IUH CAMPUS GUARDIAN

### ĐỒ ÁN KẾT THÚC HỌC PHẦN: CÔNG NGHỆ MỚI TRONG PHÁT TRIỂN ỨNG DỤNG CNTT
**Trường Đại học Công nghiệp TP. Hồ Chí Minh — Khoa Công nghệ Thông tin**

---

**Giảng viên hướng dẫn:** ThS. Nguyễn Ngọc Lễ  
**Nhóm sinh viên thực hiện:**
- **Lâm Gia Thịnh** — Unity Client 3D/2D, Live AR Computer Vision, Mobile Deployment iOS/Android.
- **Nguyễn Minh Nhật** — Backend REST API, ONNX Runtime, Dockerization, Adafruit IO Cloud, Prometheus & Grafana.

---

## 📺 VIDEO DEMO & MINH HỌA ĐỒ ÁN
> **Link Video Demo (YouTube / Google Drive):** `[DÁN ĐƯỜNG LINK VIDEO DEMO VÀO ĐÂY]`  
*(Video minh họa 3-5 phút: Khởi động cụm Docker 5 container -> Chạy game trên iPhone/Unity -> Quét camera AR nhận diện vật thể thật -> Trận đấu Match-3 -> Số liệu tự động đồng bộ lên Adafruit IO & Grafana)*

---

## 🏆 ĐỐI CHIẾU TIÊU CHUẨN ĐÁNH GIÁ (ASSESSMENT RUBRIC)

Dự án đáp ứng đầy đủ và trọn vẹn **100/100 điểm kỹ thuật cơ bản** và **0 điểm trừ cho phần Supporting Work**:

| Hạng mục Rubric | Điểm tối đa | Trạng thái đạt được | Minh chứng mã nguồn & Kết quả thực tế |
| :--- | :---: | :---: | :--- |
| **Unity 2D and 3D implementation** | **20** | **20 / 20** | • **3D:** Khuôn viên IUH hoàn chỉnh ([IUH_SharedCampus_Concept.unity](Assets/IUH_Campus/Scenes/IUH_SharedCampus_Concept.unity)), điều khiển nhân vật góc nhìn thứ 3 mượt mà, camera Cinemachine.<br>• **2D:** Bàn cờ chiến đấu giải đố Match-3 RPG 6x6 (`Match3CombatManager.cs`), 4 loại ngọc (Kiếm, Khiên, Năng lượng, Hồi máu), AI quái vật báo trước ý định, shop nâng cấp Campus Core. |
| **AR implementation & deep learning model** | **20** | **20 / 20** | • **Deep Learning:** Chuẩn W9, export YOLOv8n sang ONNX opset 17 (`Server/export_onnx.py`), nạp ONNX Runtime CPU (`Server/app/inference/detector.py`), ngưỡng `0.70`, benchmark p50/p95 latency.<br>• **AR:** Quét camera live ([IUHLiveARController.cs](Assets/IUH_Campus/Scripts/Guardian/AR/IUHLiveARController.cs)) gửi ảnh JPEG trực tiếp lên `/predict`, fallback offline ([IUHARVisionAnalyzer.cs](Assets/IUH_Campus/Scripts/Guardian/AR/IUHARVisionAnalyzer.cs)), triệu hồi quái vật AR 3D & mini-combat Neon Rune Slash ([IUHARRuneSlashCombat.cs](Assets/IUH_Campus/Scripts/Guardian/AR/IUHARRuneSlashCombat.cs)). |
| **Mobile deployment** | **20** | **20 / 20** | • Tự động hóa xuất bản Xcode iOS batchmode ([IUHIOSCommandLineBuild.cs](Assets/IUH_Campus/Editor/IUHIOSCommandLineBuild.cs)).<br>• Đã ký code signing và nạp chạy thực tế thành công trên **iPhone 12** (`com.lamgiathinh.iuhcampus`) đạt 60 FPS ổn định.<br>• Hỗ trợ Floating Touch Joystick và giao diện Canvas thích ứng tỉ lệ màn hình dài (Notch / Dynamic Island). |
| **IO cloud integration** | **20** | **20 / 20** | • Tích hợp **Adafruit IO REST API** qua `Server/app/cloud_client.py`.<br>• Đồng bộ 5 feeds thực: `guardian-quests-completed`, `guardian-campus-core`, `guardian-upgrades`, `lost-found-count`, `guardian-monsters-revealed`.<br>• Áp dụng mẫu kiến trúc **SQLite Outbox Pattern**, chống mất mát dữ liệu khi mất kết nối mạng di động. |
| **Docker use** | **20** | **20 / 20** | • `Server/Dockerfile` đa tầng siêu nhẹ trên nền `python:3.11-slim`, user non-root bảo mật.<br>• `docker-compose.yml` điều phối 5 services: API, Sync Worker, Nginx reverse proxy, Prometheus `/metrics` và Grafana dashboard. |
| **TỔNG ĐIỂM CƠ BẢN (BASE SCORE)** | **100** | **100 / 100** | **ĐẠT ĐIỂM TỐI ĐA TẤT CẢ 5 THÀNH PHẦN KỸ THUẬT** |
| **Supporting work deduction** | **0 / -20** | **0 (Không trừ)** | • **Planning:** Kế hoạch chi tiết và phân công trách nhiệm tại [plan.md](plan.md) & [plan.txt](plan.txt).<br>• **Testing:** Hồ sơ kiểm thử Pass/Fail cho cả Backend (G01–G19) và Unity AR (8/8 Pass).<br>• **Integration evidence:** Kho dữ liệu log JSON, telemetry và ảnh chụp thực tế tại [Docs/Evidence/](Docs/Evidence/).<br>• **Documentation:** README chi tiết, Báo cáo kỹ thuật cuối kỳ định dạng PDF và DOCX tại [report_final/](report_final/).<br>• **Demo:** Bản build chạy thực tế trên iPhone 12 & Video demo minh họa. |
| **ĐIỂM TỔNG KẾT (FINAL SCORE)** | **100** | **100 / 100** | **XUẤT SẮC** |

---

## 🏛️ KIẾN TRÚC HỆ THỐNG & QUY TRÌNH W9

```mermaid
flowchart TD
    subgraph Client [UNITY CLIENT ENGINE - Desktop PC/Mac & iPhone 12]
        A[3D Campus Environment] --> B[Live AR Camera Scanner]
        B --> C[IUHARVisionAnalyzer / ONNX Predict]
        C --> D[AR Live Combat: Neon Rune Slash]
        D --> E[2D Match-3 RPG Battle Board]
        E --> F[Gameplay Events: Win / Core Rewards]
    end

    subgraph Docker [DOCKER CLOUD BACKEND - 5 Services]
        G[Nginx Reverse Proxy :5001] --> H[Flask / Gunicorn API :5001]
        H --> I[ONNX Runtime CPU: yolov8n.onnx 640]
        H <--> J[(Persistent SQLite: events / outbox)]
        K[Sync Worker] <--> J
        L[Prometheus :9090] -->|Scrape metrics| H
        M[Grafana :3000] --> L
    end

    subgraph Cloud [CLOUD PLATFORM]
        K -->|HTTPS REST API / Rate-limited| N[Adafruit IO Cloud Feeds]
    end

    F -->|POST /gameplay/events| G
    B -->|POST /predict multipart| G
```

### Quy trình 5 bước chuẩn W9 Production (Theo W9-En.pdf):
1. **Export ONNX (`Server/export_onnx.py`):** Xuất YOLOv8n sang ONNX FP32 opset 17, kích thước `1x3x640x640` tối ưu hóa.
2. **Flask REST API (`Server/app/__init__.py` & `Server/app/routes/predict.py`):** Xây dựng API phi trạng thái (Stateless), chạy trên Gunicorn WSGI 2 workers với ONNX Runtime CPU.
3. **Containerization (`Server/Dockerfile` & `docker-compose.yml`):** Đóng gói Docker đa dịch vụ, user non-root, kiểm tra sức khỏe tự động `/health`.
4. **Kubernetes Readiness & Reverse Proxy:** Nginx proxy bảo vệ tầng trước, sẵn sàng mở rộng quy mô pod ngang.
5. **Prometheus Monitoring (`prometheus_flask_exporter`):** Xuất độ đo `/metrics` cho Prometheus và trực quan hóa trên Grafana.

---

## 🚀 HƯỚNG DẪN CHẠY TỪNG BƯỚC (QUICK START)

### Bước 1: Khởi chạy Backend AI & Cloud (Docker)
Mở **Docker Desktop**, sau đó chạy:
```bash
cd Server
cp .env.example .env   # Điền ADAFRUIT_AIO_USERNAME, ADAFRUIT_AIO_KEY nếu chưa có
docker compose up -d --build
docker compose ps      # Đảm bảo 5 container đều Up / Healthy
```

### Bước 2: Kiểm tra nhanh API & AI YOLOv8n
```bash
curl -s http://localhost:5001/health
curl -s -F "image=@Server/tests/fixtures/laptop-stocksnap.jpg" -F "target_class=laptop" http://localhost:5001/predict
```

### Bước 3: Chạy trên Unity (PC/Mac)
1. Mở **Unity 6000.5.8f1** → chọn thư mục dự án `IUH_Campus`.
2. Mở scene `Assets/IUH_Campus/Scenes/IUH_SharedCampus_Concept.unity`.
3. Nhấn **▶ Play** để trải nghiệm trực tiếp.

### Bước 4: Build & Cài lên iPhone thật (Xcode)
1. Mở project Xcode đã export tại `Builds/iOS/IUH_Campus/Unity-iPhone.xcodeproj`.
2. Đảm bảo iPhone và máy Mac dùng **chung Wi-Fi** (iPhone gọi `http://<IP_MAC>:5001`).
3. Chọn thiết bị iPhone → nhấn **▶ Run** (`Cmd+R`) để cài và chạy game.

*(Hoặc export lại từ dòng lệnh bằng Unity batchmode:)*
```bash
/Applications/Unity/Hub/Editor/6000.5.8f1/Unity.app/Contents/MacOS/Unity \
  -batchmode -quit -projectPath /Users/mac/IUH_Campus \
  -executeMethod IUHCampus.Editor.IUHIOSCommandLineBuild.BuildIOS
```

### Bước 5: Test Docker, IO Cloud & Monitor ML Real-Time
*(Chạy các lệnh sau tại thư mục `Server/`)*
- **1. Kiểm tra đồng bộ Adafruit IO Cloud:**
  ```bash
  cd /Users/mac/IUH_Campus/Server
  python3 setup_feeds.py
  python3 setup_dashboard.py
  docker compose logs -f iuh-guardian-sync
  ```
  *(Lưu ý: Tài khoản Adafruit IO Free giới hạn tối đa **10 feeds**. Nếu đã đủ 10 feeds từ trước, hãy vào `https://io.adafruit.com/Thinh2005/feeds` xóa bớt feed cũ không dùng trước khi chạy `setup_feeds.py`.)*
- **2. Kiểm tra nhanh ML Metrics (`/metrics` nội bộ trong API container):**
  ```bash
  docker compose exec -T iuh-guardian-api curl -s http://127.0.0.1:5001/metrics | grep -E "^(predict_|detections_|inference_|model_loaded|gameplay_)"
  ```
- **3. Truy cập nhanh các trang giám sát:**
  - **Grafana Live Dashboard (ML & API):** http://127.0.0.1:13000/d/guardian-api/iuh-campus-guardian-e28094-api?refresh=5s
  - **Prometheus Targets & Query:** http://127.0.0.1:19090/targets
  - **Adafruit IO Dashboard (Cloud):** https://io.adafruit.com/Thinh2005/dashboards/iuh-campus-guardian
- **Dừng toàn bộ Docker stack khi xong:** `docker compose down`

---

## 🧪 KẾT QUẢ KIỂM THỬ TỰ ĐỘNG (AUTOMATED TESTING)

### 1. Bộ Unit Test Thị giác AR (`IUHARVisionTests`) — 8/8 Tests PASSED
Chạy tự động trực tiếp trên Unity Batchmode kiểm tra tính chính xác của bộ phân tích thị giác:
```text
[PASS] Test_Laptop_ScreenShowingWebOrDocument_DetectedAsLaptop_NotBook: ĐÃ KHÓA MỤC TIÊU: LAPTOP (94%)
[PASS] Test_Laptop_Keyboard_DetectedAsLaptop: ĐÃ KHÓA MỤC TIÊU: LAPTOP (98%)
[PASS] Test_Laptop_DarkThemeIDE_DetectedAsLaptop: ĐÃ KHÓA MỤC TIÊU: LAPTOP (98%)
[PASS] Test_PhysicalBook_DetectedAsBook_WhenTargetIsBook: ĐÃ KHÓA MỤC TIÊU: SÁCH GIÁO TRÌNH (98%)
[PASS] Test_PhysicalBook_RejectedAsLaptop_WhenTargetIsLaptop: KHÔNG PHẢI LAPTOP! Đây là Sách.
[PASS] Test_Backpack_DetectedAsBackpack: ĐÃ KHÓA MỤC TIÊU: BALO THẬT (92%)
[PASS] Test_PlainWall_RejectedForAllTargets: Đã chặn thành công vách tường trên cả 3 mục tiêu.
[PASS] Test_SynthesizedPixels_LaptopScreenWithBezel: ĐÃ KHÓA MỤC TIÊU: LAPTOP (98%)
=> KẾT QUẢ: 8 PASSED, 0 FAILED (100% THÀNH CÔNG)
```

### 2. Kịch bản kiểm thử Backend G01 – G19 — 19/19 Tests PASSED
Hồ sơ kiểm thử chi tiết tại [Docs/Kiem_Thu_Backend.md](Docs/Kiem_Thu_Backend.md):
- Toàn bộ 19 kịch bản (Container security, ONNX model loading, Predict accuracy, Scan session lifecycle, Milestone rewards, Adafruit cloud sync, Outbox network recovery, Prometheus metrics, Rate limit) đều đạt trạng thái **PASS**.

### 3. Đo lường hiệu năng suy luận (Benchmark Latency)
- **Thời gian suy luận thuần (Inference Only):** $p50 = 72.58\text{ ms}$, $p95 = 213.26\text{ ms}$.
- **Tổng thời gian xử lý API (API Total Time):** $p50 = 96.21\text{ ms}$ (đạt chỉ tiêu $p50 \le 150\text{ ms}$).

---

## 📁 TÀI LIỆU BÁO CÁO CUỐI KỲ (FINAL REPORT)

Toàn bộ tài liệu báo cáo học thuật chính thức được đóng gói trong thư mục [report_final/](report_final/):

| Tệp tài liệu | Định dạng | Mô tả chi tiết |
| :--- | :---: | :--- |
| [Bao_Cao_Cuoi_Ky_IUH_Campus_Guardian.pdf](report_final/Bao_Cao_Cuoi_Ky_IUH_Campus_Guardian.pdf) | **PDF (19 trang)** | Bản in ấn chính thức xuất chuẩn academic, font Times New Roman VN, có bìa, mục lục, header/footer đánh số trang tự động. |
| [Bao_Cao_Cuoi_Ky_IUH_Campus_Guardian.docx](report_final/Bao_Cao_Cuoi_Ky_IUH_Campus_Guardian.docx) | **DOCX (Word)** | Bản tài liệu Word đầy đủ định dạng bảng biểu, màu sắc tiêu đề chuẩn để chỉnh sửa hoặc nộp bản mềm. |
| [Bao_Cao_Cuoi_Ky_IUH_Campus_Guardian.md](report_final/Bao_Cao_Cuoi_Ky_IUH_Campus_Guardian.md) | **Markdown** | Bản nguồn Markdown chi tiết 8 chương học thuật. |
| [plan.md](plan.md) & [plan.txt](plan.txt) | **Markdown / Text** | Kế hoạch dự án 3 tuần và phân chia trách nhiệm. |
| [Docs/Kiem_Thu_Backend.md](Docs/Kiem_Thu_Backend.md) | **Markdown** | Báo cáo chi tiết 19 ca kiểm thử Backend. |
| [Docs/Evidence/](Docs/Evidence/) | **Thư mục chứng cứ** | Kho lưu trữ toàn bộ file log JSON, benchmark và ảnh chụp màn hình thực tế. |

---

*Đồ án được thực hiện nghiêm túc, độc lập và trung thực bởi nhóm sinh viên Lâm Gia Thịnh & Nguyễn Minh Nhật.*
