# Bằng Chứng Tích Hợp & Kiểm Thử Cuối Kỳ — IUH Campus Guardian

- **Ngày kiểm chứng:** 2026-11-30
- **Commit:** `12141a47` (kèm các bản sửa mobile, AR/YOLOv8n, Docker & Adafruit IO trước commit)
- **Môi trường:** macOS (Apple Silicon), Unity `6000.5.8f1` (URP), iPhone 12 (`com.lamgiathinh.iuhcampus`), Docker Desktop

---

## 1. Kiểm thử Backend & Mô hình ONNX (`pytest`)
Lệnh:
```bash
python3 -m pytest Server/tests -q
```
Kết quả:
- **134 passed in 2.50s** (0 failed), bao gồm `test_real_model.py`, `test_inference.py`, `test_api.py`, `test_gameplay.py`, `test_outbox.py`, `test_scan_pool.py`, `test_scan_sessions.py`.
- Ngưỡng chuẩn `CONFIDENCE_THRESHOLD=0.70` khớp [plan.txt](../../../plan.txt).

---

## 2. Kiểm thử Docker Compose (5 Services) & Hiệu năng YOLOv8n
- 5 containers chạy ổn định (`Up / Healthy`):
  - `server-iuh-guardian-api-1` (Flask/Gunicorn + ONNX Runtime `yolov8n.onnx` 640x640)
  - `server-iuh-guardian-sync-1` (Worker đồng bộ Adafruit IO qua SQLite Outbox)
  - `server-nginx-1` (`0.0.0.0:5001->80/tcp`)
  - `server-prometheus-1` (`127.0.0.1:19090->9090/tcp`)
  - `server-grafana-1` (`127.0.0.1:13000->3000/tcp`)
- Kết quả gọi `POST /predict` qua Docker Nginx (`laptop-stocksnap.jpg`, `target_class=laptop`):
  - `target_found`: `true`
  - `best_confidence`: `0.7349`
  - `inference_time_ms`: `72.36 ms`
  - `total_time_ms`: `101.99 ms` (đạt chuẩn $p50 \le 150\text{ ms}$)

---

## 3. Tích hợp Unity AR ↔ Docker ↔ Grafana ↔ Adafruit IO
- `IUHLiveARController.cs` gửi ảnh JPEG từ Camera iPhone lên `/predict` (`http://192.168.1.137:5001/predict`), hiển thị `(YOLOv8 • XX%)` khi detect thành công và gọi `SendScanConfirmedToCloud()` gửi `scan_confirmed` lên `/gameplay/events`.
- Đã kiểm chứng trên Grafana Dashboard (`Detections by label` ghi nhận các lượt detect thật từ iPhone) và Adafruit IO feed `lost-found-count` (`Thinh2005`).

---

## 4. Build Mobile iOS (Xcode)
- Unity iOS export (`build-549261a7d4`): **Succeeded (0 errors)** tại `Builds/iOS/IUH_Campus/Unity-iPhone.xcodeproj`.
- Đã bật `NSAllowsArbitraryLoads = true` cho phép iPhone kết nối HTTP LAN tới Docker Backend và gán `DEVELOPMENT_TEAM = DMJN2SVXJC`.
