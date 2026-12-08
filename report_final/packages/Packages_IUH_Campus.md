# Danh sách Packages — Dự án IUH Campus Guardian

- **Đồ án:** IUH Campus Guardian — Hệ thống Trò chơi 3D Tương tác tích hợp AR, YOLOv8n ONNX & Giám sát IoT Cloud
- **Thành viên:** Lâm Gia Thịnh & Khưu Minh Nhật
- **Video Demo YouTube:** https://www.youtube.com/watch?v=4DP7F1ILD04

---

## 1. Unity Packages (`Packages/manifest.json` — Unity 6000.5.8f1)

### Packages chính & Git dependencies
| Package | Phiên bản / Nguồn | Vai trò |
|---|---|---|
| `com.unity.render-pipelines.universal` | `17.5.0` | Universal Render Pipeline (URP) đồ họa 3D |
| `com.unity.render-pipelines.core` | `17.5.0` | Lõi render pipeline |
| `com.unity.inputsystem` | `1.20.0` | Hệ thống điều khiển Desktop & Mobile Touch |
| `com.unity.cinemachine` | `3.1.7` | Điều khiển camera (Campus, Fishing, ClawMachine) |
| `com.unity.ai.navigation` | `2.0.14` | NavMesh & điều hướng nhân vật/quái |
| `com.unity.ugui` | `2.5.0` | Giao diện HUD, Match-3 RPG, Minigames |
| `com.unity.test-framework` | `1.7.0` | Kiểm thử tự động NUnit (EditMode & PlayMode) |
| `com.unity.cloud.gltfast` | `6.20.0` | Nạp model 3D GLTF/GLB |
| `com.vrmc.gltf` | `v0.131.4` (`UniVRM.git?path=/Packages/UniGLTF`) | Nhập/xử lý nhân vật VRoid/VRM |
| `com.vrmc.vrm` | `v0.131.4` (`UniVRM.git?path=/Packages/VRM10`) | Hệ thống nhân vật VRM10 & Tủ đồ |
| `com.coplaydev.unity-mcp` | `main` (`unity-mcp.git?path=/MCPForUnity`) | Tích hợp Unity MCP |
| `com.unity.timeline` | `1.8.12` | Cutscene / Cốt truyện |
| `com.unity.visualscripting` | `1.9.12` | Visual Scripting |
| `com.unity.multiplayer.center` | `1.0.1` | Multiplayer Center |
| `com.unity.collab-proxy` | `2.13.5` | Version Control integration |
| `com.unity.ide.rider` | `3.0.38` | Rider IDE support |
| `com.unity.ide.visualstudio` | `2.0.26` | Visual Studio / VS Code support |

*(Kèm file gốc `Packages_manifest.json` và `Packages_lock.json` trong cùng thư mục.)*

---

## 2. Python Backend Packages (`Server/requirements.txt`)
| Package | Phiên bản | Vai trò |
|---|---|---|
| `Flask` | `3.1.2` | Web API server (`/health`, `/predict`, `/events`) |
| `gunicorn` | `23.0.0` | WSGI HTTP Server (2 workers) |
| `onnxruntime` | `1.23.2` | Suy luận mô hình YOLOv8n ONNX trên CPU |
| `numpy` | `2.2.6` | Tiền xử lý/hậu xử lý tensor ảnh |
| `Pillow` | `11.3.0` | Đọc và resize ảnh JPEG 640×640 |
| `prometheus-flask-exporter` | `0.23.2` | Xuất metrics HTTP Flask |
| `prometheus-client` | `0.26.0` | Metrics tùy chỉnh (Inference p50/p95, Outbox, Sync) |
| `python-dotenv` | `1.1.1` | Nạp biến môi trường từ `Server/.env` |
| `requests` | `2.34.2` | Đồng bộ HTTPS lên Adafruit IO REST API v2 |

---

## 3. Docker Images (`Server/docker-compose.yml`)
- `nginx:1.28.0-alpine` (Reverse Proxy `:5001:80`, bảo vệ `/metrics`)
- `iuh-guardian-api` (Build từ `Server/Dockerfile`, Python 3.11 + ONNX Runtime)
- `iuh-guardian-sync` (Build từ `Server/Dockerfile`, Worker đồng bộ Adafruit IO)
- `prom/prometheus:v3.2.1` (Giám sát metrics `:19090:9090`)
- `grafana/grafana:11.6.0` (Dashboard trực quan `:13000:3000`)
