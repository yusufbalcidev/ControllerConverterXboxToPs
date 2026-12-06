# XboxToDualSense

## Ne işe yarar

PC'de PS Remote Play ile PS5/PS4 oynarken Xbox kolunu kullanmanı sağlar. Program Xbox kolunu XInput ile okur ve
[VIIPER](https://github.com/Alia5/VIIPER) üzerinden Windows'a sanal bir **DualSense Edge** (PS5 kolu) takar.
PS Remote Play bu sanal kolu gerçek bir PlayStation kolu gibi görür. Oyundaki titreşim Xbox koluna aktarılır.
Ücretsizdir, kendi sürücüsü yoktur ve yönetici izni istemez.

## Gereksinimler

- Windows 10/11 x64
- .NET 10 Desktop çalışma zamanı (Windows Desktop Runtime)
- Xbox kolu (kablolu, kablosuz adaptör ya da Bluetooth; XInput ile görünen herhangi bir kol)
- PS Remote Play (güncel sürüm önerilir)
- VIIPER **v0.9.0** + usbip-win2 (aşağıdaki bir kerelik kurulum)

## Bir kerelik kurulum

1. **PS Remote Play'i güncelle:** Uygulamayı aç, güncelleme isterse kabul et.
2. **Xbox Game Bar kısayolunu kapat:** Ayarlar → Oyun → Xbox Game Bar → "Kumandadaki bu düğmeyle Xbox Game Bar'ı aç"
   seçeneğini kapat. Kapatmazsan Xbox tuşu (PS tuşu) Game Bar'ı açar.
3. **VIIPER v0.9.0'ı kur:** https://github.com/Alia5/VIIPER/releases/tag/v0.9.0 adresinden
   `viiper-windows-amd64.exe` dosyasını indir. İndirilenler klasöründe PowerShell aç:
   ```powershell
   .\viiper-windows-amd64.exe install --no-update
   ```
   Sihirbazda şunlar açık olsun: USBIP (usbip-win2) kurulumu, oturum açılışında başlatma, sunucuyu şimdi başlatma.
   Yönetici onayını ver; usbip-win2 isterse bilgisayarı yeniden başlat.
   `--no-update` önemlidir: VIIPER'ın sonraki sürümlerinde veri biçimi değişti.
4. **Doğrula:**
   ```bash
   python tools/viiper_probe.py ping
   ```
   Beklenen: `{'server': 'VIIPER', 'version': '0.9.0'}`

## Kullanım

1. `publish\XboxToDualSense.exe` dosyasına çift tıkla. Pencere açılmaz; saatin yanında (gerekirse ^ gizli simgeler
   okunun içinde) bir **oyun kolu simgesi** belirir ve kısa bir bildirim çıkar.
2. Simgedeki renkli nokta durumu gösterir:
   - **Yeşil — Hazır:** Xbox kolu PS Remote Play'e PlayStation kolu olarak görünüyor.
   - **Sarı — Bekliyor:** VIIPER ya da Xbox kolu bekleniyor (fareyi üstüne getirince hangisi olduğu yazar).
   - **Gri — Kapalı:** PS kolu modu kapalı; kol normal Xbox kolu olarak çalışıyor.
3. PS Remote Play'i aç ve konsola bağlan.

Simgeye tıklayınca menü açılır:

| Menü | Ne yapar |
|---|---|
| **PS kolu modu: AÇIK / KAPALI** | Sanal PS kolunu takar ya da söker. Kapalıyken Xbox kolun eskisi gibi Xbox kolu olarak çalışır. Seçim hatırlanır. |
| **Kol tipi** | DualSense Edge (önerilen) ya da normal DualSense. PS Remote Play Edge'i tanımazsa DualSense'i dene. |
| **Windows açılışında başlat** | Bilgisayar açılınca program kendiliğinden tepside başlar. |
| **Günlüğü aç** | Ne olup bittiğini gösteren metin dosyası (`%LOCALAPPDATA%\XboxToDualSense\gunluk.txt`). |
| **Çıkış** | Sanal kolu söker, titreşimi durdurur ve programı kapatır. |

Ayarlar `%APPDATA%\XboxToDualSenseyarlar.json` dosyasında tutulur.

Komut satırı seçenekleri (geliştirme ve sorun giderme için):

```
XboxToDualSense.exe [--device dualsenseedge|dualsense] [--viiper host:port] [--selftest] [--console]
  --device    PS Remote Play'e gösterilecek kol (varsayılan: dualsenseedge)
  --viiper    VIIPER adresi (varsayılan: 127.0.0.1:3242)
  --selftest  Xbox kolu yerine hazır tuş dizisi gönderir (doğrulama için; konsol modunda çalışır)
  --console   Sistem tepsisi yerine konsol penceresinde çalışır (Ctrl+C ile çıkılır)
```

## Kurulumdan sonra otomatik doğrulama

VIIPER kurulduktan sonra sanal kolun Windows'a doğru takıldığını elle tuşa basmadan sınamak için proje klasöründe
iki terminal aç:

- Terminal 1: `publish\XboxToDualSense.exe --selftest`
- Terminal 2: `python tools/hid_check.py --seconds 8 --rumble`

`--selftest` Xbox kolu yerine her 500 ms'de bir sıradaki tuşu gönderir (A, B, X, Y, D-pad sağ, sol çubuk sağ/yukarı,
LT, Xbox, View+Menu). `hid_check.py` sanal kolu HID üzerinden okur (gerekirse önce `python -m pip install --user hidapi`).

Beklenen:
- `hid_check` Çarpı, Daire, Kare, Üçgen, L2, PS ve Create tuşlarını görür ve sonunda `SONUÇ: TAMAM` yazar.
- Sol çubuk yukarı adımında `LY` (`b[2]`) 0x00'a yakın olur.
- selftest penceresinde `Titreşim geri bildirimi: büyük=128, küçük=64` görünür.

Kaynak koddan derlemek için:

```bash
dotnet test
dotnet publish src/XboxToDualSense -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
```

## Tuş eşlemesi

| Xbox | PlayStation |
|---|---|
| A / B / X / Y | Çarpı / Daire / Kare / Üçgen |
| LB / RB | L1 / R1 |
| LT / RT | L2 / R2 (analog; değer ≥ 30 olunca dijital bit de basılır) |
| Sol/sağ çubuk tıklaması, D-pad | L3 / R3, D-pad |
| Xbox (Guide) | PS |
| View | Touchpad tıklaması |
| Menu | Options |
| View + Menu (50 ms içinde birlikte) | Create |

View ve Menu tek başına basılınca en fazla 50 ms bekletilir; böylece Create akoru sırasında araya yanlışlıkla
Touchpad/Options basımı girmez.

## Sorun giderme

- **PS Remote Play kolu görmüyor:** Simge menüsünden Kol tipi → DualSense'i seç.
- **"VIIPER bağlantı hatası ... (VIIPER sunucusu çalışıyor mu?)":** VIIPER'ı Başlat menüsünden aç. Program 2 sn'de bir
  yeniden dener ve VIIPER açılınca kendiliğinden bağlanır.
- **409 hatası / "usbip-win2 kurulu mu?":** usbip-win2 kurulu değil ya da kurulumdan sonra yeniden başlatılmadı.
  VIIPER kurulumunu USBIP seçeneği açık olarak tekrarla ve bilgisayarı yeniden başlat.
- **Xbox tuşu Game Bar'ı açıyor:** Ayarlar → Oyun → Xbox Game Bar → kumanda düğmesi seçeneğini kapat.
- **Titreşim yok:** Oyunun ve konsolun titreşim ayarının açık olduğunu kontrol et.
- **"Program zaten çalışıyor.":** Program zaten tepside açık; saatin yanındaki simgeyi kullan.
- **Simge sarı kalıyor:** Fareyi simgenin üstüne getir; "VIIPER bekleniyor" ya da "Xbox kolu bekleniyor" yazar. Ayrıntı için menüden Günlüğü aç.

## Sınırlamalar

- Hareket sensörü (gyro), touchpad kaydırma, adaptif tetikler ve DualSense haptiği yok.
- Yalnız tek kol desteklenir (ilk bağlı Xbox kolu).
- VIIPER'ı 0.9.x dışına güncelleme; veri biçimi farklı olabilir (program uyarı yazar).
- Sony bir güncellemeyle bu yolu kapatabilir. O durumda Xbox kolunu doğrudan tanıyan açık kaynak
  [chiaki-ng](https://github.com/streetpea/chiaki-ng) önerilir.

## Bağlantılar

- Tasarım: [docs/superpowers/specs/2026-12-05-xbox-dualsense-kopru-design.md](docs/superpowers/specs/2026-12-05-xbox-dualsense-kopru-design.md)
- Uygulama planı: [docs/superpowers/plans/2026-12-05-xbox-dualsense-kopru.md](docs/superpowers/plans/2026-12-05-xbox-dualsense-kopru.md)
- Doğrulama kapısı sonucu: [docs/spike-sonucu.md](docs/spike-sonucu.md)
