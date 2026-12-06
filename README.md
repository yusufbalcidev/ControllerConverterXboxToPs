<div align="center">

<img src="src/XboxToDualSense/app.ico" width="96" alt="simge">

# Xbox → PS Kolu

**Xbox kolunu PS Remote Play'e gerçek bir PlayStation 5 kolu (DualSense Edge) gibi gösteren küçük, ücretsiz Windows uygulaması.**

![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D6?logo=windows)
![.NET](https://img.shields.io/badge/.NET-10-512BD4?logo=dotnet)
![Ücretsiz](https://img.shields.io/badge/fiyat-ücretsiz-2ECC71)

[Ne işe yarar](#ne-işe-yarar) · [Kurulum](#kurulum) · [Kullanım](#kullanım) · [Tuş eşlemesi](#tuş-eşlemesi) · [Sorun giderme](#sorun-giderme) · [English](#english)

</div>

---

## Ne işe yarar

Sony'nin PC'deki **PS Remote Play** uygulaması yalnızca PlayStation kollarını kabul eder. Elinde Xbox kolu varsa ya
ücretli bir program (reWASD vb.) almak ya da bir PS kolu edinmek gerekir.

Bu uygulama Xbox kolunu okur ve Windows'a **sanal bir DualSense Edge** takar. PS Remote Play bu kolu gerçek bir
PlayStation kolu gibi görür. Oyundaki **titreşim** de Xbox koluna geri aktarılır.

- 🎮 Tüm tuşlar, iki çubuk, analog tetikler, D-pad, PS tuşu, Touchpad tıklaması, Options ve Create
- 📳 Titreşim Xbox kolunda hissedilir
- 🟢 Saatin yanında durum simgesi; tek tıkla **aç / kapat**
- 🔌 Kol ya da sürücü bağlantısı koparsa kendiliğinden toparlanır
- 🆓 Ücretsiz, yönetici izni istemez, kendi sürücüsü yoktur

## Nasıl çalışır

```
 Xbox kolu ──XInput──▶  Xbox → PS Kolu  ──USB/IP──▶  VIIPER + usbip-win2  ──▶  Windows: "DualSense Edge"  ──▶  PS Remote Play
     ▲                        │
     └──── titreşim ◀─────────┘
```

Sanal USB kolu [VIIPER](https://github.com/Alia5/VIIPER) ve imzalı
[usbip-win2](https://github.com/vadimgrn/usbip-win2) sürücüsü sağlar. Bu uygulama yalnızca Xbox → DualSense
çevirisini ve titreşim aktarımını yapar.

## Gereksinimler

| | |
|---|---|
| İşletim sistemi | Windows 10 / 11 (x64) |
| Çalışma zamanı | [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0) |
| Kol | XInput ile görünen herhangi bir Xbox kolu (kablolu, kablosuz adaptör ya da Bluetooth) |
| Sanal kol sürücüsü | [VIIPER **v0.9.0**](https://github.com/Alia5/VIIPER/releases/tag/v0.9.0) + usbip-win2 (bir kerelik kurulum) |
| PS Remote Play | Güncel sürüm önerilir |

## Kurulum

**1. VIIPER'ı kur (bir kerelik).** [VIIPER v0.9.0](https://github.com/Alia5/VIIPER/releases/tag/v0.9.0) sayfasından
`viiper-windows-amd64.exe` dosyasını indir. İndirilenler klasöründe PowerShell aç ve şunu çalıştır:

```powershell
.\viiper-windows-amd64.exe install --no-update
```

Kurulum ekranında şu üç seçenek açık olsun: **Autostart**, **Install USBIP**, **Start the server now**.
Windows izin isterse **Evet** de; yeniden başlatma isterse bilgisayarı yeniden başlat.

> `--no-update` önemlidir: VIIPER'ın sonraki sürümlerinde veri biçimi değişti; uygulama 0.9.x ile test edildi.

**2. Xbox Game Bar kısayolunu kapat.** Ayarlar → Oyun → Xbox Game Bar → *"Kumandadaki bu düğmeyle Xbox Game Bar'ı
aç"* seçeneğini kapat. Kapatmazsan Xbox (PS) tuşu Game Bar'ı açar.

**3. Uygulamayı derle** ([Kaynaktan derleme](#kaynaktan-derleme)) ya da [Releases](../../releases) sayfasında hazır
`XboxToDualSense.exe` varsa onu indir.

## Kullanım

1. `XboxToDualSense.exe` dosyasına çift tıkla. Pencere açılmaz; saatin yanında (gerekirse **^** gizli simgeler
   okunun içinde) bir oyun kolu simgesi belirir.
2. Simgedeki nokta yeşile dönünce **PS Remote Play'i aç** ve konsoluna bağlan.

| Simge | Durum |
|---|---|
| 🟢 Yeşil | **Hazır**: Xbox kolu PlayStation kolu olarak görünüyor |
| 🟡 Sarı | **Bekliyor**: VIIPER ya da Xbox kolu bekleniyor (fareyi üstüne getirince hangisi olduğu yazar) |
| ⚪ Gri | **Kapalı**: Kol normal Xbox kolu olarak çalışıyor |

Simgeye tıklayınca açılan menü:

| Menü | Ne yapar |
|---|---|
| **PS kolu modu: AÇIK / KAPALI** | Sanal PS kolunu takar ya da söker. Seçim hatırlanır. |
| **Kol tipi** | DualSense Edge (önerilen) ya da normal DualSense |
| **Windows açılışında başlat** | Bilgisayar açılınca uygulama kendiliğinden tepside başlar |
| **Günlüğü aç** | Ne olup bittiğini gösteren kayıt dosyası |
| **Çıkış** | Sanal kolu söker, titreşimi durdurur ve kapanır |

Ayarlar `%APPDATA%\XboxToDualSense\ayarlar.json`, günlük `%LOCALAPPDATA%\XboxToDualSense\gunluk.txt` dosyasında tutulur.

## Tuş eşlemesi

| Xbox | PlayStation |
|---|---|
| A / B / X / Y | ✕ Çarpı / ◯ Daire / ▢ Kare / △ Üçgen |
| LB / RB | L1 / R1 |
| LT / RT | L2 / R2 (analog; hafif basınca dijital tuş da basılır) |
| Sol / sağ çubuk tıklaması | L3 / R3 |
| D-pad | D-pad |
| Xbox (Guide) | PS |
| View | Touchpad tıklaması |
| Menu | Options |
| **View + Menu birlikte** | **Create** |

View ve Menu tek başına basılınca en fazla 50 ms bekletilir; böylece Create kombinasyonu sırasında araya yanlışlıkla
Touchpad / Options basımı girmez.

## Sorun giderme

| Belirti | Çözüm |
|---|---|
| Simge sarı, "VIIPER bekleniyor" | VIIPER çalışmıyor. Başlat menüsünden VIIPER'ı aç; uygulama 2 sn'de bir yeniden dener ve kendiliğinden bağlanır. |
| Simge sarı, "Xbox kolu bekleniyor" | Kolu tak ya da aç. Bağlantı kopup duruyorsa Bluetooth'u kapatıp kabloyla dene. |
| PS Remote Play kolu görmüyor | Menüden **Kol tipi → DualSense**'i seç. |
| Günlükte "409" / "usbip-win2 kurulu mu?" | VIIPER kurulumunu **Install USBIP** açık olarak tekrarla ve bilgisayarı yeniden başlat. |
| Xbox tuşu Game Bar'ı açıyor | Ayarlar → Oyun → Xbox Game Bar → kumanda düğmesi seçeneğini kapat. |
| Titreşim yok | Oyunun ve konsolun titreşim ayarlarının açık olduğunu kontrol et. |
| "Program zaten çalışıyor" | Uygulama zaten tepside açık; saatin yanındaki simgeyi kullan. |

## Sınırlamalar

- Hareket sensörü (gyro), touchpad kaydırma, adaptif tetikler ve DualSense haptiği yok.
- Tek kol desteklenir (ilk bağlı Xbox kolu).
- Sony bir güncellemeyle bu yolu kapatabilir. O durumda Xbox kolunu doğrudan tanıyan açık kaynak
  [chiaki-ng](https://github.com/streetpea/chiaki-ng) iyi bir alternatiftir.

## Kaynaktan derleme

[.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) gerekir.

```bash
dotnet test
dotnet publish src/XboxToDualSense -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

Çıktı: `publish/XboxToDualSense.exe`

### Geliştirici seçenekleri

```
XboxToDualSense.exe [--device dualsenseedge|dualsense] [--viiper host:port] [--selftest] [--console]
  --device    PS Remote Play'e gösterilecek kol (varsayılan: dualsenseedge)
  --viiper    VIIPER adresi (varsayılan: 127.0.0.1:3242)
  --selftest  Xbox kolu yerine hazır tuş dizisi gönderir (doğrulama için; konsolda çalışır)
  --console   Sistem tepsisi yerine konsol penceresinde çalışır
```

**Kola elle basmadan uçtan uca doğrulama** (VIIPER kurulu olmalı; gerekirse `python -m pip install --user hidapi`):

```bash
publish\XboxToDualSense.exe --selftest          # 1. terminal
python tools/hid_check.py --seconds 8 --rumble  # 2. terminal → "SONUÇ: TAMAM"
```

### Proje yapısı

```
src/XboxToDualSense/
  Xbox/        XInput ile Xbox kolunu okuma ve titreşim
  Mapping/     Xbox → DualSense tuş eşlemesi (View+Menu akoru dahil)
  DualSense/   DualSense giriş/geri bildirim veri biçimi
  Viiper/      VIIPER istemcisi (sanal kolu takma, cihaz akışı)
  Bridge/      Oku → eşle → gönder döngüsü, yeniden bağlanma
  Tray/        Sistem tepsisi arayüzü
  App/         Ayarlar, günlük, açılışta başlatma, komut satırı
tests/         xUnit testleri
tools/         VIIPER ve HID doğrulama betikleri (Python)
```

## Teşekkürler

- [VIIPER](https://github.com/Alia5/VIIPER): USB/IP üzerinden sanal kol
- [usbip-win2](https://github.com/vadimgrn/usbip-win2): imzalı Windows USB/IP sürücüsü

> Bu proje Sony Interactive Entertainment ya da Microsoft ile bağlantılı değildir. PlayStation, DualSense ve
> PS Remote Play Sony'nin; Xbox Microsoft'un ticari markalarıdır.

---

## English

**Xbox → PS Controller** is a small, free Windows tray app that makes an Xbox controller appear to **PS Remote Play**
as a real **DualSense Edge** (PS5 controller), including rumble feedback.

1. Install [VIIPER v0.9.0](https://github.com/Alia5/VIIPER/releases/tag/v0.9.0) once:
   `viiper-windows-amd64.exe install --no-update` (enable *Autostart*, *Install USBIP*, *Start the server now*).
2. Run `XboxToDualSense.exe`. A gamepad icon appears in the system tray; green means ready.
3. Open PS Remote Play and connect to your console.

Click the tray icon to toggle PS controller mode, switch between DualSense Edge / DualSense, enable start with
Windows, or open the log. Requires Windows 10/11 x64 and the .NET 10 Desktop Runtime.
