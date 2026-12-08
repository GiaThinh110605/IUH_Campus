"""Manage Adafruit IO feeds and dashboard layout for IUH Campus Guardian from source."""
import json
import sys
from pathlib import Path

from app.cloud_client import AdafruitClient, cloud_configured
from app.config import load_config
from app.event_store import FEEDS, TELEMETRY_FEEDS
from app.scan_store import MONSTER_FEED

DASHBOARD_KEY = "iuh-campus-guardian"

# Desired clean 3-row layout on a 12-column Adafruit IO grid:
# Row 1: 4 Gauges (Goals/Scans, AI Confidence %, AI FPS, AI Latency ms)
# Row 2: 2 Line Charts (AI Performance, Gameplay Progress)
# Row 3: 1 Full-width Live Stream Log
DASHBOARD_LAYOUT = [
    {"name": "🎯 Mục tiêu đã quét", "visual_type": "gauge", "feeds": ["lost-found-count"],
     "min": "0", "max": "100", "label": "Mục tiêu", "col": 0, "row": 0, "w": 3, "h": 4},
    {"name": "🧠 Độ chính xác AI (%)", "visual_type": "gauge", "feeds": ["ai-confidence-pct"],
     "min": "0", "max": "100", "label": "%", "col": 3, "row": 0, "w": 3, "h": 4},
    {"name": "⚡ Tốc độ AI (FPS)", "visual_type": "gauge", "feeds": ["ai-fps"],
     "min": "0", "max": "60", "label": "FPS", "col": 6, "row": 0, "w": 3, "h": 4},
    {"name": "⏱️ Độ trễ YOLOv8n (ms)", "visual_type": "gauge", "feeds": ["ai-latency-ms"],
     "min": "0", "max": "300", "label": "ms", "col": 9, "row": 0, "w": 3, "h": 4},
    {"name": "📈 Độ chính xác & Tốc độ AI", "visual_type": "line_chart",
     "feeds": ["ai-confidence-pct", "ai-fps"], "col": 0, "row": 4, "w": 6, "h": 4},
    {"name": "📊 Tiến độ Quét & Nhiệm vụ", "visual_type": "line_chart",
     "feeds": ["lost-found-count", "guardian-quests-completed"], "col": 6, "row": 4, "w": 6, "h": 4},
    {"name": "📋 Nhật Ký Sự Kiện Gameplay & AI Stream", "visual_type": "stream",
     "feeds": ["ai-stream-log", "lost-found-count"], "col": 0, "row": 8, "w": 12, "h": 4},
]


def _load_env_fallback(config):
    env_path = Path(__file__).resolve().parent / ".env"
    if not env_path.exists():
        return config
    for line in env_path.read_text(encoding="utf-8").splitlines():
        line = line.strip()
        if not line or line.startswith("#") or "=" not in line:
            continue
        k, v = line.split("=", 1)
        config.setdefault(k.strip(), v.strip())
    return config


def main():
    config = _load_env_fallback(load_config())
    if not cloud_configured(config):
        print(json.dumps({"cloud": "disabled"}))
        return 0

    client = AdafruitClient(config["ADAFRUIT_AIO_USERNAME"], config["ADAFRUIT_AIO_KEY"])
    desired_feeds = [*FEEDS, MONSTER_FEED, *TELEMETRY_FEEDS]
    feed_results = [client.ensure_feed(f) for f in desired_feeds]

    resp, err = client._request("GET", "/feeds")
    existing_keys = {f["key"]: f["id"] for f in resp.json()} if resp and resp.status_code == 200 else {}

    dash_resp, _ = client._request("GET", f"/dashboards/{DASHBOARD_KEY}")
    existing_blocks = dash_resp.json().get("blocks", []) if dash_resp and dash_resp.status_code == 200 else []
    existing_by_name = {b.get("name"): b for b in existing_blocks}

    apply_changes = "--apply" in sys.argv
    actions = []
    for spec in DASHBOARD_LAYOUT:
        available_ids = [existing_keys[k] for k in spec["feeds"] if k in existing_keys]
        if not available_ids:
            actions.append({"block": spec["name"], "status": "skipped_missing_feeds", "needed": spec["feeds"]})
            continue
        if spec["name"] in existing_by_name:
            actions.append({"block": spec["name"], "status": "exists"})
            continue
        if not apply_changes:
            actions.append({"block": spec["name"], "status": "would_create", "feeds": spec["feeds"]})
            continue

        payload = {
            "block": {
                "name": spec["name"],
                "visual_type": spec["visual_type"],
                "column": spec["col"],
                "row": spec["row"],
                "size_x": spec["w"],
                "size_y": spec["h"],
                "block_feeds": [{"feed_id": fid} for fid in available_ids],
                "properties": {
                    "minValue": spec.get("min", "0"),
                    "maxValue": spec.get("max", "100"),
                    "label": spec.get("label", ""),
                } if spec["visual_type"] == "gauge" else {},
            }
        }
        r, b_err = client._request("POST", f"/dashboards/{DASHBOARD_KEY}/blocks", json=payload)
        ok = r is not None and 200 <= r.status_code < 300
        actions.append({"block": spec["name"], "status": "created" if ok else f"failed_{b_err or r.status_code}"})

    layout_status = "dry_run"
    if apply_changes:
        refreshed, _ = client._request("GET", f"/dashboards/{DASHBOARD_KEY}")
        refreshed_blocks = refreshed.json().get("blocks", []) if refreshed and refreshed.status_code == 200 else []
        by_name = {b.get("name"): str(b.get("id")) for b in refreshed_blocks}
        grid = [
            {"x": s["col"], "y": s["row"], "w": s["w"], "h": s["h"], "i": by_name[s["name"]]}
            for s in DASHBOARD_LAYOUT if s["name"] in by_name
        ]
        if grid:
            layouts = {bp: grid for bp in ("xl", "lg", "md", "sm", "xs")}
            lr, lerr = client._request("POST", f"/dashboards/{DASHBOARD_KEY}/update_layouts", json={"layouts": layouts})
            layout_status = "updated" if lr is not None and 200 <= lr.status_code < 300 else f"failed_{lerr or lr.status_code}"

    print(json.dumps({
        "existing_feed_count": len(existing_keys),
        "feed_results": feed_results,
        "dashboard_actions": actions,
        "layout_status": layout_status,
    }, ensure_ascii=False, indent=2))
    return 0


if __name__ == "__main__":
    raise SystemExit(main())
