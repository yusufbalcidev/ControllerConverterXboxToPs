"""Sanal DualSense (Edge) HID doğrulama betiği.

VIIPER'ın taktığı sanal kolu Windows HID katmanından okur ve gelen giriş raporlarını çözer.
`XboxToDualSense.exe --selftest` ile birlikte kullanılır:

    Terminal 1: publish\\XboxToDualSense.exe --selftest
    Terminal 2: python tools/hid_check.py --seconds 8 --rumble

Gereken paket: hidapi  (yüklemek için: python -m pip install --user hidapi)
"""

from __future__ import annotations

import argparse
import sys
import time

VID_SONY = 0x054C
PID_EDGE = 0x0DF2
PID_DUALSENSE = 0x0CE6

FACE_BITS = [(0x10, "Kare"), (0x20, "Çarpı"), (0x40, "Daire"), (0x80, "Üçgen")]
B9_BITS = [(0x01, "L1"), (0x02, "R1"), (0x04, "L2"), (0x08, "R2"),
           (0x10, "Create"), (0x20, "Options"), (0x40, "L3"), (0x80, "R3")]
B10_BITS = [(0x01, "PS"), (0x02, "Touchpad")]
HAT_NAMES = ["Yukarı", "Sağ-Yukarı", "Sağ", "Sağ-Aşağı", "Aşağı", "Sol-Aşağı", "Sol", "Sol-Yukarı", "Bırakıldı"]

# --selftest dizisinin üretmesi gereken tuşlar.
EXPECTED_BUTTONS = ["Çarpı", "Daire", "Kare", "Üçgen", "L2", "PS", "Create"]

OUTPUT_REPORT_MIN = 48
SMALL_MOTOR = 0x40
LARGE_MOTOR = 0x80


def import_hid():
    try:
        import hid  # type: ignore[import-not-found]
    except ImportError:
        print("hidapi paketi bulunamadı. Yüklemek için: python -m pip install --user hidapi")
        sys.exit(3)
    return hid


def decode(b: list[int]) -> dict:
    """0x01 giriş raporunu (USB, rapor kimliği dahil) çözer."""
    buttons = []
    for mask, name in FACE_BITS:
        if b[8] & mask:
            buttons.append(name)
    for mask, name in B9_BITS:
        if b[9] & mask:
            buttons.append(name)
    for mask, name in B10_BITS:
        if b[10] & mask:
            buttons.append(name)
    return {
        "LX": b[1], "LY": b[2], "RX": b[3], "RY": b[4],
        "L2": b[5], "R2": b[6],
        "hat": b[8] & 0x0F,
        "tuşlar": tuple(buttons),
    }


def format_field(key: str, value) -> str:
    if key == "hat":
        name = HAT_NAMES[value] if 0 <= value < len(HAT_NAMES) else "?"
        return f"hat={value} ({name})"
    if key == "tuşlar":
        return "tuşlar=[" + ", ".join(value) + "]"
    return f"{key}=0x{value:02X}"


def find_device(hid) -> tuple[dict | None, str]:
    for pid, label in ((PID_EDGE, "DualSense Edge"), (PID_DUALSENSE, "DualSense")):
        devices = hid.enumerate(VID_SONY, pid)
        if devices:
            return devices[0], f"{label} ({VID_SONY:04X}:{pid:04X})"
    return None, ""


def open_device(hid, info: dict):
    dev = hid.device()
    dev.open_path(info["path"])
    return dev


def send_rumble(dev) -> bool:
    """0x02 çıkış raporu yazar: out[3] küçük motor, out[4] büyük motor."""
    for length in (OUTPUT_REPORT_MIN, 64, 78):
        out = [0] * length
        out[0] = 0x02
        out[1] = 0x03          # valid_flag0: uyumlu titreşim + haptik seçimi (gerçek kol için)
        out[2] = 0x00          # valid_flag1: LED/oyuncu ışıkları değiştirilmiyor
        out[3] = SMALL_MOTOR
        out[4] = LARGE_MOTOR
        try:
            written = dev.write(out)
        except (OSError, ValueError) as ex:
            print(f"Çıkış raporu ({length} bayt) yazılamadı: {ex}")
            continue
        if written and written > 0:
            print(f"Titreşim raporu gönderildi ({length} bayt): küçük={SMALL_MOTOR}, büyük={LARGE_MOTOR}")
            return True
        print(f"Çıkış raporu ({length} bayt) reddedildi, başka uzunluk deneniyor...")
    return False


def main(argv: list[str]) -> int:
    parser = argparse.ArgumentParser(
        description="Sanal DualSense (Edge) kolunun HID giriş raporlarını okur ve çözer.")
    parser.add_argument("--seconds", type=float, default=8.0, help="okuma süresi (saniye, varsayılan 8)")
    parser.add_argument("--rumble", action="store_true",
                        help="titreşim çıkış raporu gönder (küçük=64, büyük=128)")
    args = parser.parse_args(argv)

    hid = import_hid()
    info, label = find_device(hid)
    if info is None:
        print("Sanal DualSense bulunamadı (054C:0DF2 ya da 054C:0CE6). "
              "VIIPER çalışıyor ve XboxToDualSense.exe açık mı?")
        print("SONUÇ: EKSİK")
        return 1

    print(f"Cihaz açılıyor: {label} — {info.get('product_string') or ''}")
    dev = open_device(hid, info)
    rumble_ok = None
    try:
        if args.rumble:
            rumble_ok = send_rumble(dev)

        seen: set[str] = set()
        hats: set[int] = set()
        min_ly, max_lx, max_l2 = 0xFF, 0x00, 0x00
        reports = 0
        last: dict | None = None
        deadline = time.monotonic() + args.seconds
        while time.monotonic() < deadline:
            data = dev.read(128, 100)
            if not data or data[0] != 0x01 or len(data) < 11:
                continue
            reports += 1
            cur = decode(data)
            seen.update(cur["tuşlar"])
            hats.add(cur["hat"])
            min_ly = min(min_ly, cur["LY"])
            max_lx = max(max_lx, cur["LX"])
            max_l2 = max(max_l2, cur["L2"])
            if last is None:
                print("İlk rapor: " + ", ".join(format_field(k, v) for k, v in cur.items()))
            else:
                changed = [format_field(k, v) for k, v in cur.items() if last[k] != v]
                if changed:
                    print("Değişti: " + ", ".join(changed))
            last = cur
    finally:
        dev.close()

    print()
    print(f"Okunan rapor sayısı: {reports}")
    print("Görülen tuşlar: " + (", ".join(sorted(seen)) or "(yok)"))
    print("Görülen hat değerleri: " + ", ".join(f"{h} ({HAT_NAMES[h] if h < len(HAT_NAMES) else '?'})" for h in sorted(hats)))
    print(f"En büyük LX=0x{max_lx:02X}, en küçük LY=0x{min_ly:02X} (yukarı ≈ 0x00), en büyük L2=0x{max_l2:02X}")

    missing = [b for b in EXPECTED_BUTTONS if b not in seen]
    problems = []
    if reports == 0:
        problems.append("hiç giriş raporu gelmedi")
    if missing:
        problems.append("eksik tuşlar: " + ", ".join(missing))
    if 2 not in hats:
        problems.append("D-pad Sağ (hat=2) görülmedi")
    if max_lx < 0xF0:
        problems.append("sol çubuk sağa tam gitmedi")
    if min_ly > 0x10:
        problems.append("sol çubuk yukarı (LY≈0x00) görülmedi")
    if rumble_ok is False:
        problems.append("titreşim raporu gönderilemedi")

    if problems:
        print("SONUÇ: EKSİK — " + "; ".join(problems))
        return 1
    if args.rumble:
        print("Not: selftest penceresinde 'Titreşim geri bildirimi: büyük=128, küçük=64' satırını kontrol et.")
    print("SONUÇ: TAMAM")
    return 0


if __name__ == "__main__":
    if hasattr(sys.stdout, "reconfigure"):
        sys.stdout.reconfigure(encoding="utf-8")
    sys.exit(main(sys.argv[1:]))
