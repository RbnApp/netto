# Netto — geliştirme kuralları

WPF, C#, .NET Framework 4.8 (x64), SQLite. Arayüz Türkçe; kod, dosya adları ve kod yorumları İngilizce.

## Kesin kurallar

- **Sürüm, sahibi açıkça söylemeden yükseltilmez.**
- **Push ve etiket yalnız sahibi isteyince.** Depo herkese açık (`RbnApp/netto`): gerçek kayıt, kişisel yol ve sır commit edilmez; testlerde tutar ve açıklama uydurmadır.
- Deneme ve testte programı her zaman `--data <geçici klasör>` ile aç; gerçek deftere dokunma.
- Kaydedilmiş veri korunur: güncelleme ve kaldırma kullanıcı verisini silmez.

## Tek yer kuralları

| Ne | Nerede |
|---|---|
| Ad, alt başlık, sürüm | `Directory.Build.props` |
| Ekranda görünen bütün metinler | `app\Core\Strings.cs` |
| Renk, yazı tipi, boşluk, ölçü, stil | `app\Theme.xaml` (görünümlerde sabit renk ve ölçü yok) |
| Kâr ve kasa hesabı | `app\Core\Calculator.cs` |
| Para ve tarih okuma-yazma | `app\Core\Format.cs` |
| SQL | `app\Core\Database.cs` |
| Şema değişikliği | `app\Core\Migrations.cs` |
| Menü / ekran listesi | `app\MainWindow.xaml.cs` içindeki `Screens` |
| Pencere boyutu ve konumu | `app\WindowPlacement.cs` (veri klasöründe `window.txt`; yedeğe girmez) |
| Güncelleme: denetim, indirme, doğrulama | `app\Core\Update.cs`; akış ve kurulumu başlatma `app\Updater.cs`; kurulum tarafı `installer\Netto.iss` |
| Mesaj ve onay pencereleri | `app\Messages.cs`; hata günlüğü `app\Log.cs` |

## Klasör düzeni

`app\` (`Core\`: WPF'siz iş ve veri kodu, `Views\`: ekranlar ve formlar), `tests\`, `installer\`, `brand\`, `dist\` (git'e girmez).
Yeni klasör açmadan önce mevcut yere bak. Derinlik en çok 2. Gereksiz soyutlama, DI çatısı ve yeni paket ekleme.

## Yeni ekran

`app\Views\` içine görünümü ekle, `Screens` listesine bir satır yaz, metinlerini `Strings.cs` içine koy.

## Yeni tablo ya da kolon

`Migrations.cs` içindeki `Steps` listesinin **sonuna** yeni adım ekle; yayınlanmış adımı değiştirme. Sorguları `Database.cs` içine yaz, test ekle. Program güncellemeden önce defteri kendiliğinden yedekler.

## Derleme

```
powershell -ExecutionPolicy Bypass -File installer\build.ps1
```

Test kırmızıysa kurulum dosyası üretilmez. Logo değişirse: `powershell -ExecutionPolicy Bypass -File brand\make-icons.ps1`.

## Yeni sürüm yayınlama (yalnız sahibi isteyince)

1. Sahibinin söylediği sürümü `Directory.Build.props` içine yaz.
2. `CHANGELOG.md` içine `## <sürüm>` bölümü ekle (sürüm notu olarak programda görünür).
3. `installer\build.ps1` yeşil olsun, commit et.
4. `git push`, sonra `git tag v<sürüm>` ve `git push origin v<sürüm>`.
5. `.github\workflows\release.yml` testleri koşar, kurulum dosyasını Release'e ekler. Kurulu programlar bunu kendisi görür.

Yayınlanmış bir sürümün dosyası değiştirilmez; düzeltme yeni sürümdür. Program yalnız taslak ve ön sürüm olmayan son Release'e bakar.

### Güncellemeyi yerelde denemek

`-p:UpdateTest=true` ile derlenen deneme kopyası `NETTO_UPDATE_SOURCE` adresine bakar (ör. `http://127.0.0.1:8765/`; orada `latest` adlı GitHub yanıtı ve dosya durur). Yayın derlemesinde bu anahtar yoktur.
Deneme kurulumu gerçek kurulumu ezmesin diye ISCC'ye ayrı `/DAppName`, `/DTestAppId` (ve `/DSourceDir`, `/DOutputDir`) ver.
