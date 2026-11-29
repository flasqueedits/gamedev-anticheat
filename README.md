# GameDev Anti-Cheat + Cheat ID Watcher

Unity / BepInEx oyunları için **sıfır bağımlılıklı, tek dosyalık, buildsiz** anti-cheat
referans modülü ve hile ID takipçisi.

## Amaç

Oyununu BepInEx tabanlı hile paketleriyle oynayanları tespit edip **oyun geliştiricisini
korumak**. Hile yakalandığında Windows uyarı penceresi gösterilir ve oyun kapanır —
hileyi kaldırmadan oyuna girilemez.

## Dosyalar

| Dosya | Ne yapar |
|---|---|
| `GameDevAntiCheat.cs` | Hile tespiti (BepInEx GUID'leri, şüpheli DLL'ler, Harmony patch'leri, anormal oyun değerleri) → Windows uyarısı + oyunu kapatır |
| `CheatIdWatcher.cs` | Hile ID'lerini (`com.cheat.baldi` vb.) takip eder, `cheat_id_watchlist.txt`'e kaydeder, tekrar görülünce bildirir |
| `CheatIdFinder/` | **CLI uygulaması** — bir dosyanın/klasörün içinden hile ID'si (GUID) bulan araç |

## Cheat ID Finder (dosya içinden ID bulan uygulama)

DLL, EXE, ZIP veya herhangi bir dosyanın içinden BepInEx plugin ID'lerini çıkarır:

```powershell
dotnet build CheatIdFinder/CheatIdFinder.csproj -c Release
dotnet CheatIdFinder/bin/Release/net10.0/CheatIdFinder.dll InfiniteBsoda.dll
dotnet CheatIdFinder/bin/Release/net10.0/CheatIdFinder.dll C:\Oyun\BepInEx\plugins --all --json
```

**Yöntemler:** DLL ise `BepInPlugin` attribute'undan GUID okur; ayrıca tüm dosyada
ASCII + UTF-16LE string taraması yapıp `com.xxx.yyy` desenli ID'leri çeker.

### BAT ile kolay kullanım (çift tık / sürükle-bırak)

Derlemeye veya komut yazmaya gerek yok:

- **`SurukleBirak.bat`** → Bir dosyayı/klasörü **bat'in üzerine sürükle-bırak**,
  hile ID'si anında görünür (ilk açılışta otomatik derler).
- **`CheatIdFinder.bat`** → Çift tıkla, açılan pencereye dosya/klasör yolunu
  yaz, `q` ile çık.

**Çıkış kodları:** `0` = temiz, `1` = hata, `2` = bilinen hile ID'si bulundu (CI için).

Örnek çıktı:
```
=== CHEAT ID FINDER ===
1. [HİLE] com.mod.baldi.infinitebsoda   <- InfiniteBsoda.dll (ASCII)
Toplam 1 ID, 1 bilinen hile ID'si.
```

## Kurulum (build YOK)

İki `.cs` dosyasını da olduğu gibi kendi Unity projenin `Assets/` klasörüne at.
Unity otomatik derler. Başka hiçbir şey gerekmez:

- ❌ DLL build etmezsin
- ❌ BepInEx / Harmony referansı eklemezsin (hepsi reflection ile okunur)
- ❌ Sahneye component koymazsın (`RuntimeInitializeOnLoadMethod` otomatik oluşturur)

## Tespit edilen hile ID'leri

```
com.cheat.baldi
com.cheat.baldi.infinitebsoda
com.cheat.baldi.godmode
com.mod.baldi.infinitebsoda
com.mod.baldi.bsoda
com.baldi.cheat
com.baldicheat
```

Kendi listeni `GameDevAntiCheat.cs` içindeki `KnownCheatGuids` ve
`CheatIdWatcher.cs` içindeki `WatchedIds` dizilerine ekle.

## Koruma modu

Varsayılan: hile tespit edilirse **MessageBox + Application.Quit()** (oyun kapanır).
Sadece uyarı gösterip kapatmak istemezsen:

```csharp
GameDevAntiCheat.BlockAndQuit = false;
```

## ID takipçisi

`CheatIdWatcher`, yakalanan hile ID'lerini şu dosyaya yazar:

```
<oyun klasörü>/BepInEx/cheat_id_watchlist.txt
```

Aynı ID tekrar görülürse `OnRepeatOffender(id, count)` olayı tetiklenir:

```csharp
CheatIdWatcher.OnRepeatOffender += (id, count) =>
    Debug.LogWarning("[GÜVENLİK] " + id + " " + count + ". kez yakalandı!");
```

## Not

İstemci tarafı anti-cheat her zaman atlatılabilir. Ciddi rekabetçi oyunlarda
**sunucu tarafı doğrulama (authoritative server)** tek gerçek çözümdür.
Bu modül eğitim ve referans amaçlıdır; kendi oyununda kullanmakta özgürsün.
