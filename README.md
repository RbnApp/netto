<p align="center">
  <img src="brand/netto-logo-256.png" width="96" alt="Netto">
</p>

<h1 align="center">Netto</h1>

<p align="center">
  <b>3D baskı dükkânları için gelir-gider, pazaryeri satışı ve filament stoku — tek defterde.</b><br>
  Komisyon, kargo ve maliyet düşülmüş net kâr; kayıtlarınız yalnız kendi bilgisayarınızda.
</p>

<p align="center">
  <a href="https://github.com/RbnApp/netto/releases/latest"><img alt="Son sürüm" src="https://img.shields.io/github/v/release/RbnApp/netto?style=for-the-badge&amp;label=SON%20S%C3%9CR%C3%9CM"></a>
  <a href="#-gereksinimler"><img alt="Windows 10 ve 11" src="https://img.shields.io/badge/Windows-10%20%7C%2011-0078D6?style=for-the-badge&amp;logo=windows"></a>
  <a href="LICENSE"><img alt="MIT lisansı" src="https://img.shields.io/github/license/RbnApp/netto?style=for-the-badge"></a>
  <a href="https://github.com/RbnApp/netto/issues/new"><img alt="Geri bildirim" src="https://img.shields.io/badge/GER%C4%B0%20B%C4%B0LD%C4%B0R%C4%B0M-issues-2ea44f?style=for-the-badge&amp;logo=github"></a>
  <a href="https://dotnet.microsoft.com/"><img alt=".NET WPF" src="https://img.shields.io/badge/.NET-WPF-512BD4?style=for-the-badge&amp;logo=dotnet&amp;logoColor=white"></a>
</p>

---

## 🧭 Nedir?

Netto, 3D baskı dükkânının parasını tek yerde tutan küçük bir defterdir. Pazaryeri satışlarını, dükkân
giderlerini ve filament alımlarını girersiniz; ay sonunda gerçekten ne kaldığını görürsünüz. Kayıtlar
bilgisayarınızda tek bir dosyada durur; hesap açmak gerekmez. Program internete yalnız yeni sürüm denetimi ve
indirmesi için çıkar.

## ✨ Özellikler

### 📊 Özet ve kâr
- Seçtiğiniz ayın kasa geliri, gideri, kasa farkı, satış adedi, cirosu ve kârı; gider dağılımı, pazaryerine göre
  satış ve son 6 ay.
- **Net kâr**, satışlardan komisyon, kargo, diğer kesinti ve ürün maliyeti çıktıktan sonra kalan paradır.
- **Dükkân kârı**, net kâra diğer gelirleri ekleyip o aya düşen dükkân giderlerini çıkarır.
- Vergiler iki kâra da dahil değildir.

### 🛒 Pazaryeri satışları
- Satışta adet, fiyat, komisyon, kargo, diğer kesinti ve ürün maliyeti girilir; iade ayrıca işaretlenir.
- Satış kasaya kendiliğinden eklenir: aynı parayı ayrıca gelir, satışta girdiğiniz kargo ve komisyonu ayrıca gider yazmayın.
- Komisyon oranları 0 gelir; kendi oranınızı **Ayarlar → Pazaryerleri** ekranına girin.

### 🧵 Filament alımı ve stok
- **Filament al**: tarih, adet (makara), makara ağırlığı (varsayılan 1 kg), ödenen toplam (kargo ve KDV dahil) ve
  isteğe bağlı not. Gideri kendiliğinden yazılır; ayrıca gider yazmayın.
- Parayı daha önce gider olarak yazdıysanız **Bu alım giderlerde zaten var** kutusunu işaretleyip o kaydı seçin.
- **Ortalama 1 kg fiyatı** = bütün alımlara ödenen toplam ÷ alınan toplam kg.
- Biten makara için **1 makara bitti**, sayım tutmuyorsa **Sayım düzelt**. İkisi de kasayı, giderleri ve kârı
  değiştirmez; **Stok hareketleri** sekmesinden geri alınır.

### 📆 Peşin ödenen gider
- Yıllık kira gibi ödemeleri tek kayıt girip **Aylara yay** ile aylara bölersiniz.
- Örnek: 120.000 ₺ yıllık kira, kasada ödendiği ayda 120.000 ₺; Dükkân kârında 12 ayın her birinde 10.000 ₺ görünür.

### 💾 Yedek ve Excel
- **Ayarlar → Yedek ve veri**: yedek alma ve yedekten geri yükleme.
- Seçili ay ya da bütün kayıtlar Excel'e aktarılır.

### 🔄 Uygulama içi güncelleme
- Açılışta yeni sürüm denetlenir; varsa pencerenin üstünde sürüm numarası ve **Güncelle** çıkar. İnternet yoksa sessizce geçer.
- İnen dosyanın boyutu ve SHA-256 özeti yayındakiyle karşılaştırılır; uymayan dosya çalıştırılmaz, silinir.
- Kurulumdan önce defter `backups` klasörüne yedeklenir; program kapanır, güncellenir ve yeniden açılır.
- Açık bir kayıt formu varken kurulum başlamaz. Kurulum yarıda kalırsa eski sürüm geri gelir.
- Elle denetim, sürüm notları ve son sonuç: **Ayarlar → Güncelleme**.

## 🏷️ Gider kategorileri

| Kategori | Ne girer |
|---|---|
| Filament / Reçine | Baskıda harcanan filament ve reçine |
| Paketleme | Kutu, poşet, bant, dolgu |
| Kargo (satış dışı) | Bir satışa bağlı olmayan gönderiler |
| Kira | Dükkân kirası |
| Fatura (elektrik, su, internet) | Aylık faturalar |
| Yedek parça / Bakım | Yazıcının nozulu, tablası, kayışı; bakım ve onarım |
| Reklam | Reklam ve tanıtım |
| Demirbaş | Dükkânda kalıcı kullanılan eşya: masa, raf, sandalye, monitör, router, yazıcı |
| Tadilat / Kurulum | Elektrik ve internet tesisatı, kablo, boya, montaj işçiliği |
| Ürün malzemesi | Baskıya girip ürünle satılan parça: çakmak, anahtarlık zinciri, LED, mıknatıs |
| Diğer gider | Hiçbirine uymayanlar |

- **Filament / Reçine** ve **Ürün malzemesi** satışta ürün maliyetine yazılır; aynı para iki kez düşülmesin diye
  Dükkân kârına girmez. Hangi kategorinin gireceği **Ayarlar → Kategoriler → Düzenle** ile değişir.
- Büyük bir demirbaş alımı Dükkân kârını tek ayda düşürmesin isterseniz **Aylara yay** ile bölebilirsiniz.

## 🚀 Kurulum

1. [Releases](https://github.com/RbnApp/netto/releases/latest) sayfasından `Netto-Setup-<sürüm>.exe` dosyasını indirin.
2. Kurulumu çalıştırın. Kullanıcı hesabına kurulur, yönetici hakkı gerekmez; Başlat menüsüne **Netto** kısayolu eklenir.
3. Kaldırmak için: Windows Ayarları → Uygulamalar → Netto. Defteriniz silinmez.

Kurulum dosyası **imzasızdır**; Windows SmartScreen uyarı verirse **Ek bilgi → Yine de çalıştır** deyin.
Sonraki sürümler programın içinden gelir.

## 💻 Başka bilgisayara taşıma

1. Eski bilgisayarda **Ayarlar → Yedek ve veri → Yedek al** deyip dosyayı USB belleğe kaydedin.
2. Yeni bilgisayara Netto'yu kurun.
3. Yeni bilgisayarda **Yedekten geri yükle** ile o dosyayı seçin.

İki bilgisayarın defteri **ayrıdır, eşitlenmez**. Taşıdıktan sonra kayıtları tek bilgisayara girin; sonradan birleştirilemez.

## 🗂️ Verileriniz

- Defter: `%APPDATA%\Netto\netto.db` (**Ayarlar → Veri klasörünü aç**).
- Programı güncellemek ya da kaldırmak defteri silmez.
- Düzenli olarak USB belleğe ya da buluta yedek alın.
- Günlükler aynı klasörde: `logs\error.log`, `logs\update-setup.log`.

## 📋 Gereksinimler

| Gereksinim | Neden |
|---|---|
| Windows 10 veya Windows 11, x64 | Program ve kurulum paketi 64 bit üretilir. |
| .NET Framework 4.8 | Program bununla çalışır; güncel Windows'ta hazır gelir. |
| İnternet (isteğe bağlı) | Yalnız yeni sürüm denetimi ve indirmesi için. |

## 💬 Geri bildirim

[RbnApp/netto · Issues](https://github.com/RbnApp/netto/issues/new) sayfasından yazabilirsiniz. Issues herkese açıktır: defterinizi, yedeğinizi
ya da müşteri bilgisi içeren ekran görüntüsü eklemeyin.

## 🔢 Sürüm

Biçim **ANA.ARA.YAMA**'dır. Tek kaynak `Directory.Build.props`; sürüm notları [CHANGELOG.md](CHANGELOG.md) içinde tutulur.

## 📄 Lisans

MIT — ayrıntılar için [LICENSE](LICENSE). Telif: © 2026 rbnbilisim.

## 🛠️ Geliştirme

.NET SDK ve Inno Setup 6 gerekir. Test, derleme ve kurulum dosyası tek komut:

```powershell
powershell -ExecutionPolicy Bypass -File installer\build.ps1
```

| Yol | İçerik |
|---|---|
| `app/Core/` | İş ve veri kodu: hesap, defter, yedek, Excel, güncelleme |
| `app/Views/` | Ekranlar ve formlar |
| `tests/` | Testler |
| `installer/` | Kurulum betiği ve derleme komutu |
| `brand/` | Logo ve simge |

Kurallar, yeni ekran ve tablo ekleme, yeni sürüm yayınlama: [CLAUDE.md](CLAUDE.md).

---

<p align="center"><sub>© 2026 rbnbilisim · Netto · info@rbnbilisim.com.tr</sub></p>
