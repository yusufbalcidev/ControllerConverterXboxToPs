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

## WSL2 uçtan uca test

- **Tarih:** 2026-12-05
- **Ortam:** Windows 11 (yönetici değil, Windows sürücüsü kurulmadı) + WSL 2.5.7.0, Ubuntu 26.04.1 LTS,
  çekirdek `6.6.87.1-microsoft-standard-WSL2` (`vhci_hcd` modül olarak yüklendi, `usbip` = linux-tools 7.0.0-44).
- **VIIPER:** `viiper-linux-amd64` v0.9.0 (ef817d5), SHA256 `9221f840…5f07` sürüm sayfasındaki SHA256SUMS ile eşleşti.
  WSL içinde root olarak `server` modunda çalıştı; otomatik yerel bağlama (`auto-attach`) açıktı.
- **Bağlantı:** WSL2 localhost yönlendirmesi yalnız IPv6 (`::1`) üzerinden çalıştı; `127.0.0.1:3242` bağlanamadı.
  Bu yüzden program `--viiper localhost:3242` ile çalıştırıldı.
- **Program çıktısı:** `VIIPER 0.9.0 bulundu.` ve `Sanal DualSense Edge takıldı (bus 1, cihaz 1).`
- **Linux'ta cihaz:** `Bus 001 Device 002: ID 054c:0df2 Sony Corp. DualSense Edge wireless controller (PS5)`,
  `/dev/hidraw0` oluştu.
- **Giriş raporları** (64 bayt, kimlik 0x01, hidraw'dan okundu; 12 sn'de 5239 rapor). Görülenler:
  Çarpı (`b8=28`), Daire (`b8=48`), Kare (`b8=18`), Üçgen (`b8=88`), hat=2 (`b8=02`),
  LX max (`b1=ff`), LY yukarı (`b2=00`), L2 (`b5=ff`, `b9=04`), PS (`b10=01`), Create (`b9=10`).
  Boşta `b8=08` (hat nötr), çubuklar `0x80`. View+Menu akoru tasarım gereği yalnız Create verir.
- **Titreşim:** hidraw'a 48 baytlık çıkış raporu (`02 03 00 40 80 …`) yazıldı; selftest çıktısında
  `Titreşim geri bildirimi: büyük=128, küçük=64` göründü. Sıfır raporu ile `büyük=0, küçük=0` geldi.
- **Sonuç:** TAMAM — program sanal DualSense Edge'i gerçek bir USB/IP ana makinesinde (Linux vhci) uçtan uca sürüyor;
  giriş ve titreşim yolları doğru.
- **Sınır:** Bu test PS Remote Play'in kolu kabul ettiğini KANITLAMAZ. Remote Play Windows'ta çalışır ve cihazın
  Windows'a (usbip-win2) takılmasını gerektirir; o deneme hâlâ yapılmadı.
- **Kalan iz:** WSL'de `Ubuntu` dağıtımı (~1,7 GB). Kaldırmak için: `wsl --unregister Ubuntu`.

## Gerçek Xbox koluyla WSL2 testi

- **Tarih:** 2026-12-05. Kurulum yukarıdakiyle aynı (VIIPER WSL'de, program Windows'ta `--viiper localhost:3242`).
- **Kol:** Xbox Series kolu, USB (`VID_045E&PID_0B12`), XInput yuva 0. Program `--selftest` olmadan çalıştı;
  .exe HEAD'den yeniden yayımlandı.
- **Okuma:** Program `Xbox kolu bağlandı.` yazdı. Linux'ta `054c:0df2 DualSense Edge` göründü, 5 sn'de 2156 rapor okundu.
  Kol boştaydı: rapor nötr (`LX=LY=RX=RY=80`, `b8=08`). Aynı anda okunan ham XInput değerleri (hepsi 0) bununla tutarlı.
- **Titreşim:** hidraw'a `02 03 00 40 80 …`, ardından sıfır raporu yazıldı. Gerçek kol modunda program titreşimi
  log'a yazmıyor (`XInputPad.SetRumble` doğrudan `XInputSetState` çağırıyor). Kolun fiziksel olarak titrediği buradan
  ölçülemedi.
- **Kopma:** VIIPER durdurulunca program `VIIPER bağlantısı koptu; yeniden bağlanılıyor...` yazdı, ardından 2 sn'de bir
  `VIIPER bağlantı hatası: … (VIIPER sunucusu çalışıyor mu?)` mesajıyla yeniden denedi. Program çökmedi.
- **Toparlanma:** VIIPER yeniden başlayınca program kendiliğinden bağlandı ve sanal kolu yeniden taktı (Linux'ta yeni
  cihaz numarası). Raporlar yeniden aktı.
- **Denenmeyenler:** Tuşa basarak gerçek giriş (kola kimse basmadı; eşleme selftest ve birim testleriyle doğrulandı),
  Ctrl+C ile düzgün kapanış (test süreci zorla kapatıldı) ve PS Remote Play kabulü.

## Windows uçtan uca test (sürücü kurulduktan sonra)

- **Tarih:** 2026-12-06. Kullanıcı VIIPER v0.9.0'ı `install --no-update` ile kurdu (usbip-win2 dahil).
- `python tools/viiper_probe.py ping` → `{'server': 'VIIPER', 'version': '0.9.0'}`.
- `publish\XboxToDualSense.exe --selftest` + `python tools/hid_check.py --seconds 8 --rumble`:
  Windows'ta `DualSense Edge (054C:0DF2)` HID cihazı açıldı, 8 sn'de 6295 rapor okundu. Çarpı, Daire, Kare, Üçgen,
  PS, Create, L2, hat=2, LX=0xFF, LY=0x00, L2=0xFF görüldü. Selftest çıktısında
  `Titreşim geri bildirimi: büyük=128, küçük=64` ve ardından `büyük=0, küçük=0`. **SONUÇ: TAMAM.**
- **Kalan:** PS Remote Play'in kolu kabul etmesi (kullanıcının konsolu ve PSN hesabıyla denenmeli).
