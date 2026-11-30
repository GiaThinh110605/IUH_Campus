from app import create_app


def test_one_trusted_proxy(tmp_path):
    app = create_app({"TESTING": True, "MODEL_PATH": str(tmp_path / "missing.onnx")})
    @app.get("/proxy-test")
    def proxy_test():
        from flask import request
        return {"ip": request.remote_addr, "scheme": request.scheme}
    response = app.test_client().get("/proxy-test", headers={
        "X-Forwarded-For": "192.0.2.99, 192.0.2.10", "X-Forwarded-Proto": "https"})
    assert response.json == {"ip": "192.0.2.10", "scheme": "https"}


def test_metrics_stays_available_for_internal_scraper(tmp_path):
    app = create_app({"TESTING": True, "MODEL_PATH": str(tmp_path / "missing.onnx")})
    assert app.test_client().get("/metrics").status_code == 200


def test_nginx_re_resolves_api_after_rebuild():
    """29/11: after `up -d --build` the api container got a new IP but nginx kept the old one (502).
    A variable proxy_pass with Docker's DNS resolver makes nginx look the name up again."""
    from pathlib import Path
    import re
    conf = (Path(__file__).resolve().parents[1] / "deploy" / "nginx" / "nginx.conf").read_text(encoding="utf-8")
    assert re.search(r"resolver\s+127\.0\.0\.11\b[^;]*valid=\d+s", conf)
    assert re.search(r"set\s+\$\w+\s+http://iuh-guardian-api:5001\s*;", conf)
    assert re.search(r"proxy_pass\s+\$\w+\s*;", conf)
    assert "upstream guardian" not in conf
