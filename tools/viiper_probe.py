"""VIIPER v0.9.0 doğrulama betiği (yalnız standart kütüphane).

Kullanım:
    python tools/viiper_probe.py ping
    python tools/viiper_probe.py edge        # sanal DualSense Edge takar
    python tools/viiper_probe.py dualsense   # sanal DualSense takar

edge/dualsense modunda D-pad Sağ her saniye basılır/bırakılır ve gelen
titreşim çerçeveleri yazdırılır. Ctrl+C ile çıkılır; cihaz kaldırılır.
"""

from __future__ import annotations

import json
import socket
import struct
import sys
import threading
import time

HOST = "127.0.0.1"
PORT = 3242
DPAD_RIGHT = 0x08


def _connect() -> socket.socket:
    s = socket.create_connection((HOST, PORT), timeout=5)
    s.setsockopt(socket.IPPROTO_TCP, socket.TCP_NODELAY, 1)
    return s


def request(path: str, payload: str | None = None) -> dict:
    line = path if payload is None else f"{path} {payload}"
    with _connect() as s:
        s.sendall(line.encode("utf-8") + b"\0")
        chunks = []
        while True:
            data = s.recv(4096)
            if not data:
                break
            chunks.append(data)
    text = b"".join(chunks).decode("utf-8").rstrip("\0").rstrip("\n")
    obj = json.loads(text)
    if isinstance(obj, dict) and "status" in obj:
        raise RuntimeError(obj.get("detail") or obj.get("title") or str(obj))
    return obj


def input_packet(dpad: int) -> bytes:
    pkt = struct.pack("<4bIBBB10x6x3h", 0, 0, 0, 0, 0, dpad, 0, 0, 0, 0, -8192)
    assert len(pkt) == 33
    return pkt


def _reader(sock: socket.socket, stop: threading.Event) -> None:
    buf = b""
    while not stop.is_set():
        try:
            data = sock.recv(64)
        except socket.timeout:
            continue
        except OSError:
            break
        if not data:
            print("Sunucu akışı kapattı.")
            stop.set()
            break
        buf += data
        while len(buf) >= 6:
            frame, buf = buf[:6], buf[6:]
            print(f"rumble small={frame[0]} large={frame[1]}")


def run_device(device_type: str) -> None:
    buses = request("bus/list").get("buses") or []
    bus = buses[0] if buses else request("bus/create")["busId"]
    added = request(f"bus/{bus}/add", json.dumps({"type": device_type}))
    dev = str(added["devId"])
    print(f"Cihaz eklendi: bus {bus}, cihaz {dev}, tip {device_type}")

    sock = _connect()
    sock.sendall(f"bus/{bus}/{dev}".encode("utf-8") + b"\0")
    sock.settimeout(0.5)
    stop = threading.Event()
    t = threading.Thread(target=_reader, args=(sock, stop), daemon=True)
    t.start()
    print("Akış açıldı. D-pad Sağ her saniye basılıp bırakılıyor. Çıkmak için Ctrl+C.")
    try:
        pressed = False
        while not stop.is_set():
            pressed = not pressed
            sock.sendall(input_packet(DPAD_RIGHT if pressed else 0))
            time.sleep(1)
    except KeyboardInterrupt:
        pass
    finally:
        stop.set()
        try:
            sock.close()
        except OSError:
            pass
        try:
            request(f"bus/{bus}/remove", dev)
            print("Cihaz kaldırıldı.")
        except Exception as ex:  # noqa: BLE001
            print(f"Cihaz kaldırılamadı: {ex}")


def main(argv: list[str]) -> int:
    if len(argv) != 1 or argv[0] not in ("ping", "edge", "dualsense"):
        print(__doc__)
        return 2
    cmd = argv[0]
    try:
        if cmd == "ping":
            print(request("ping"))
        else:
            run_device("dualsenseedge" if cmd == "edge" else "dualsense")
    except ConnectionRefusedError:
        print(f"VIIPER sunucusuna bağlanılamadı ({HOST}:{PORT}). VIIPER çalışıyor mu?")
        return 1
    except RuntimeError as ex:
        print(f"VIIPER hatası: {ex}")
        return 1
    return 0


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main(sys.argv[1:]))
