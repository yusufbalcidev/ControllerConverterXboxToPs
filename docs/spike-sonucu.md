# Doğrulama Kapısı Sonucu (Görev 1)

Tarih: 2026-12-05

**Durum: BEKLİYOR — VIIPER kurulumu kullanıcıya bırakıldı**

Uygulama, kullanıcının "planı baştan sona uygula" isteği üzerine kapı canlı olarak sınanmadan tamamlandı.
Varsayılan sanal kimlik `dualsenseedge` olarak kaldı (PadBridge'in PSRP 9.5 testine göre Edge kabul ediliyor).

| Öğe | Değer |
|---|---|
| PS Remote Play sürümü | 8.5.0.08070 (güncelleme kullanıcıya bırakıldı) |
| VIIPER sürümü | v0.9.0 (indirildi, imza geçerli; **kurulmadı**) |
| usbip-win2 | kurulu değil |
| `dualsenseedge` | DENENMEDİ |
| `dualsense` | DENENMEDİ |
| Xbox Game Bar kısayolu | `HKCU\Software\Microsoft\GameBar\UseNexusForGameBarEnabled = 0` yazıldı |

## Kullanıcının yapacakları

1. PS Remote Play'i açıp güncelle (öneri: 9.x).
2. VIIPER v0.9.0'ı kur (https://github.com/Alia5/VIIPER/releases/tag/v0.9.0 → `viiper-windows-amd64.exe`).
   İndirilenler klasöründe PowerShell aç:
   ```powershell
   .\viiper-windows-amd64.exe install --no-update
   ```
   Sihirbazda USBIP (usbip-win2) kurulumu, oturum açılışında başlatma ve sunucuyu şimdi başlatma açık olsun.
   Yönetici onayını ver; usbip-win2 isterse bilgisayarı yeniden başlat.
3. Sunucuyu doğrula:
   ```bash
   python tools/viiper_probe.py ping
   ```
   Beklenen: `{'server': 'VIIPER', 'version': '0.9.0'}`

## Otomatik uçtan uca kontrol (VIIPER kurulduktan sonra)

İki terminal aç (proje klasöründe):

- Terminal 1: `publish\XboxToDualSense.exe --selftest`
- Terminal 2: `python tools/hid_check.py --seconds 8 --rumble`

Beklenen:
- `hid_check` tuşları görür (Çarpı, Daire, Kare, Üçgen, PS, Create, Touchpad ...) ve sonunda `TAMAM` yazar.
- LY = yukarı adımında `b[2]` 0x00'a yakın olur.
- selftest penceresinde `Titreşim geri bildirimi: büyük=128, küçük=64` görünür.

`hid_check.py` için gerekirse: `python -m pip install --user hidapi`

## PS Remote Play denemesi

1. `python tools/viiper_probe.py edge` çalışırken `joy.cpl`'de yeni bir PlayStation kolu görünmeli.
2. PS Remote Play'i açıp konsola bağlan: "kol bağlı değil" uyarısı çıkmamalı, ana ekranda seçim 2 sn'de bir sağa kaymalı.
3. Edge reddedilirse `python tools/viiper_probe.py dualsense` ile tekrarla. Yalnız bu kabul edilirse programı
   `XboxToDualSense.exe --device dualsense` ile çalıştır.
4. İkisi de reddedilirse: chiaki-ng ya da DS4 kimliği için yeni bir plan gerekir.

Sonucu bu dosyaya KABUL/RED olarak işle.
