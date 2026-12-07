import json, pathlib, urllib.error, urllib.request

BASE = "http://localhost:5137"
OUT = pathlib.Path(__file__).resolve().parent.parent / "evidence" / "hasil-uji.json"
urllib.request.install_opener(urllib.request.build_opener(urllib.request.ProxyHandler({})))
records = []


def call(method, path, body=None, raw=None):
    data = raw.encode() if raw is not None else (json.dumps(body).encode() if body is not None else None)
    headers = {"Content-Type": "application/json"} if data is not None else {}
    req = urllib.request.Request(BASE + path, data=data, method=method, headers=headers)
    try:
        with urllib.request.urlopen(req, timeout=10) as r:
            status, hdrs, text = r.status, dict(r.headers), r.read().decode()
    except urllib.error.HTTPError as e:
        status, hdrs, text = e.code, dict(e.headers), e.read().decode()
    try:
        parsed = json.loads(text) if text else None
    except json.JSONDecodeError:
        parsed = text
    return status, hdrs, parsed


def test(no, name, method, path, expected, body=None, raw=None, check=None):
    status, hdrs, resp = call(method, path, body, raw)
    ok = status == expected and (check is None or check(hdrs, resp))
    records.append({"no": no, "name": name, "method": method, "path": path,
                    "request": body if raw is None else raw, "expected": expected, "status": status,
                    "location": hdrs.get("Location"), "response": resp, "pass": ok})
    print(f"[{'PASS' if ok else 'FAIL'}] {no:>2}. {method:6} {path:24} -> {status} (harap {expected})  {name}")
    return resp


keyboard = {"code": "PRD-001", "name": "Keyboard Mechanical", "price": 750000, "stock": 12, "isActive": True}
mouse = {"code": "PRD-002", "name": "Mouse Wireless", "price": 185000, "stock": 30, "isActive": True}
monitor = {"code": "PRD-003", "name": "Monitor 24 inch", "price": 1650000, "stock": 5, "isActive": True}

test(1, "Create produk (data uji soal)", "POST", "/api/products", 201, keyboard,
     check=lambda h, r: h.get("Location", "").lower().endswith("/api/products/1") and r["id"] == 1)
test(2, "Create produk kedua", "POST", "/api/products", 201, mouse)
test(3, "Create produk ketiga", "POST", "/api/products", 201, monitor)
test(4, "Get semua produk", "GET", "/api/products", 200, check=lambda h, r: len(r) == 3)
test(5, "Get produk id 1", "GET", "/api/products/1", 200, check=lambda h, r: r["code"] == "PRD-001")
test(6, "Get produk id tidak ada", "GET", "/api/products/999", 404, check=lambda h, r: r["status"] == 404)
test(7, "Update produk id 1", "PUT", "/api/products/1", 204,
     {"code": "PRD-001", "name": "Keyboard Mechanical RGB", "price": 800000, "stock": 10, "isActive": True})
test(8, "Cek hasil update", "GET", "/api/products/1", 200,
     check=lambda h, r: r["name"] == "Keyboard Mechanical RGB" and r["price"] == 800000 and r["stock"] == 10)
test(9, "Update produk id tidak ada", "PUT", "/api/products/999", 404, mouse)
test(10, "Delete produk id 3", "DELETE", "/api/products/3", 204)
test(11, "Delete id 3 lagi (sudah terhapus)", "DELETE", "/api/products/3", 404)
test(12, "Cek list setelah delete", "GET", "/api/products", 200, check=lambda h, r: [p["id"] for p in r] == [1, 2])
test(13, "Validasi: semua field invalid", "POST", "/api/products", 400,
     {"code": "", "name": "", "price": 0, "stock": -1, "isActive": True},
     check=lambda h, r: set(r["errors"]) >= {"Code", "Name", "Price", "Stock"})
test(14, "Validasi: Code > 20 karakter", "POST", "/api/products", 400,
     {**mouse, "code": "PRD-" + "X" * 17}, check=lambda h, r: "Code" in r["errors"])
test(15, "Validasi: Name > 100 karakter", "POST", "/api/products", 400,
     {**mouse, "code": "PRD-009", "name": "N" * 101}, check=lambda h, r: "Name" in r["errors"])
test(16, "Validasi: Price negatif", "POST", "/api/products", 400,
     {**mouse, "code": "PRD-009", "price": -5}, check=lambda h, r: "Price" in r["errors"])
test(17, "Code duplikat saat create", "POST", "/api/products", 409, keyboard)
test(18, "Code duplikat saat update", "PUT", "/api/products/2", 409, {**mouse, "code": "PRD-001"})
test(19, "Body JSON rusak", "POST", "/api/products", 400, raw='{"code": "PRD-010", "price": ',
     check=lambda h, r: "Path:" not in json.dumps(r) and "LineNumber" not in json.dumps(r))
test(20, "Exception internal tak terduga", "GET", "/api/dev/error", 500,
     check=lambda h, r: "Rahasia" not in json.dumps(r) and "traceId" in r and "   at " not in json.dumps(r))

OUT.parent.mkdir(parents=True, exist_ok=True)
OUT.write_text(json.dumps(records, indent=2, ensure_ascii=False), encoding="utf-8")
passed = sum(r["pass"] for r in records)
print(f"\n{passed}/{len(records)} skenario lulus. Detail: {OUT}")
raise SystemExit(0 if passed == len(records) else 1)
