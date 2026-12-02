# GameDev Anti-Cheat + Cheat ID Watcher + Cheat ID Finder

Unity / BepInEx oyunları için **sıfır bağımlılıklı, tek dosyalık, buildsiz** anti-cheat
referans modülü, hile ID takipçisi ve dosya içinden ID bulan CLI araç.

## Amaç

Oyununu BepInEx tabanlı hile paketleriyle oynayanları tespit edip **oyun geliştiricisini
korumak**. Hile yakalandığında Windows uyarı penceresi gösterilir ve oyun kapanır —
hileyi kaldırmadan oyuna girilemez.

## Dosyalar

| Dosya | Ne yapar |
|---|---|
| `GameDevAntiCheat.cs` | Hile tespiti → Windows uyarısı + oyunu kapatır |
| `CheatIdWatcher.cs` | Hile ID'lerini takip eder, `cheat_id_watchlist.txt`'e kaydeder, tekrar görülünce bildirir |
| `CheatIdFinder/` | CLI uygulaması + BAT dosyaları — dosya içinden hile ID'si bulan araç |

## Kurulum (build YOK)

İki `.cs` dosyasını olduğu gibi kendi Unity projenin `Assets/` klasörüne at.
Unity otomatik derler. DLL build etmezsin, referans eklemezsin, sahneye component
koymazsın (`RuntimeInitializeOnLoadMethod` otomatik oluşturur).

## Tespit yöntemleri

| # | Yöntem | Ne arar |
|---|---|---|
| 0 | `ScanBepInExInstallation()` | **BepInEx'i görür görmez engeller** — `BepInEx/` klasörü, `core/BepInEx.dll`, `doorstop_config.ini`, `winhttp.dll` veya bellekteki Chainloader yeterli; diğer taramaya girmeden uyarı + kapat |
| 1 | `ScanPluginGuids()` | Yüklü BepInEx plugin GUID'lerini bilinen hile ID listesiyle karşılaştırır |
| 2 | `ScanPluginFiles()` | `BepInEx/plugins` altındaki şüpheli DLL adlarını tarar |
| 3 | `ScanHarmonyPatches()` | Oyun assembly'sine Harmony ile patch atılmış metodları bulur |
| 4 | `ScanSuspiciousGameValues()` | Anormal değerler: aşırı hız, godmode alanları, finaleMode, sıfırlanmış flag'ler |
| 5 | `ScanAssemblyCode()` | **Assembly-CSharp'a direkt yazılan hile kodları**: şüpheli tip/metot/alan adları, DLL string'leri, gömülü hile ID'leri |
| 6 | `TrustedAssemblyHashes` | Temiz DLL'in SHA256 hash'ini girersen en küçük değişiklik yakalanır |

### En katı mod: BepInEx'i görür görmez engelle

Varsayılan `BlockAnyBepInEx = true` — BepInEx kurulu olduğu anda (klasör/doorstop/
Chainloader) oyun açılmaz, Windows uyarısı gösterilir. Kendi oyununda BepInEx
kullanıyorsan kapat:

```csharp
GameDevAntiCheat.BlockAnyBepInEx = false;
```

### Assembly-CSharp'a direkt yazılan hileler

BepInEx plugin'i yerine oyunun `Assembly-CSharp.dll`'ini değiştirenler 3 yolla yakalanır:
1. Reflection ile şüpheli isimli tipler/metotlar/alanlar (Cheat, Godmode, NoClip...)
2. DLL ham byte'larında (ISO-8859-1 + UTF-16) şüpheli kelimeler ve hile ID'leri
3. `TrustedAssemblyHashes` — hash alma: `powershell "Get-FileHash Assembly-CSharp.dll -Algorithm SHA256"`

## Takip edilen hile ID'leri

```
com.cheat.baldi
com.cheat.baldi.infinitebsoda
com.cheat.baldi.godmode
com.mod.baldi.infinitebsoda
com.mod.baldi.bsoda
com.baldi.cheat
com.baldicheat
```

## Koruma modu

Varsayılan: tespit → MessageBox + `Application.Quit()`. Sadece uyarı istersen:
```csharp
GameDevAntiCheat.BlockAndQuit = false;
```

## Cheat ID Watchers (ID bakıcı)

`CheatIdWatcher`, yakalanan hile ID'lerini `<oyun>/BepInEx/cheat_id_watchlist.txt`'e
yazar; tekrar görülünce `OnRepeatOffender(id, count)` olayını tetikler.

## Cheat ID Finder (dosya içinden ID bulan uygulama)

```powershell
dotnet build CheatIdFinder/CheatIdFinder.csproj -c Release
dotnet CheatIdFinder/bin/Release/net10.0/CheatIdFinder.dll InfiniteBsoda.dll
```

### BAT ile kolay kullanım

- **`SurukleBirak.bat`** → Dosyayı bat'in üzerine sürükle-bırak, ID anında görünür
- **`CheatIdFinder.bat`** → Çift tıkla, dosya/klasör yolunu yaz, `q` ile çık

İkisi de ilk açılışta uygulamayı otomatik derler. Çıkış kodları: `0` temiz · `1` hata · `2` hile bulundu.

## Not

İstemci tarafı anti-cheat her zaman atlatılabilir. Ciddi rekabetçi oyunlarda
**sunucu tarafı doğrulama (authoritative server)** tek gerçek çözümdür.
Bu modül eğitim ve referans amaçlıdır.
