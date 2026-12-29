# Netto — Dükkân Defteri

3D baskı dükkânı için küçük gelir-gider ve pazaryeri satış defteri. Kayıt tutmak için internet gerekmez: kayıtlar bu bilgisayarda tek bir dosyada durur. Program internete yalnız yeni sürüm denetimi ve indirmesi için çıkar.

**Net kâr**, satışlardan komisyon, kargo, diğer kesinti ve ürün maliyeti çıktıktan sonra kalan paradır (vergiler dahil değildir).

**Dükkân kârı**, net kâra diğer gelirleri ekleyip o aya düşen dükkân giderlerini çıkarır (vergiler dahil değildir).

## Peşin ödenen gider (ör. yıllık kira)

Kira için yılda bir kez 120.000 ₺ ödediyseniz tek gider kaydı girin, **Aylara yay** kutusunu işaretleyin, başlangıç ayını ve ay sayısını (12) seçin.

- **Kasa** paranın çıktığı ayda 120.000 ₺ gösterir.
- **Dükkân kârı** seçtiğiniz 12 ayın her birinden 10.000 ₺ düşer.

**Filament / Reçine** ve **Ürün malzemesi** satışta ürün maliyetine yazılır; aynı para iki kez düşülmesin diye Dükkân kârına girmez. Hangi kategorinin gireceğini **Ayarlar → Kategoriler → Düzenle** ile değiştirirsiniz.

## Filament alımı ve stok

**Filament → Filament al** ile tarihi, adedi (makara), makara ağırlığını (varsayılan 1 kg), ödediğiniz toplamı (kargo ve KDV dahil) ve isterseniz bir not girin. Gideri Gelir-Gider'e kendiliğinden yazılır; ayrıca gider yazmayın.

- Parayı daha önce gider olarak yazdıysanız formda **Bu alım giderlerde zaten var** kutusunu işaretleyip o kaydı seçin: yeni gider açılmaz.
- **Ortalama 1 kg fiyatı** = bütün alımlara ödenen toplam ÷ alınan toplam kg.
- Biten makara için **1 makara bitti** deyin; sayım tutmuyorsa **Sayım düzelt**. İkisi de kasayı, giderleri ve kârı değiştirmez; **Stok hareketleri** sekmesinden geri alınır.

## Gider kategorileri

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

- **Ürün malzemesi** de filament gibi: satışı girerken parçanın tutarını ürün maliyetine yazın. Bu yüzden Dükkân kârına katılmaz.
- Büyük bir demirbaş alımı Dükkân kârını tek ayda eksiye düşürmesin isterseniz **Aylara yay** ile aylara bölebilirsiniz.

## Kurulum

1. `Netto-Setup-0.1.0.exe` dosyasına çift tıklayın (yönetici parolası istemez).
2. Windows "bilgisayarınızı korudu" (SmartScreen) derse **Ek bilgi → Yine de çalıştır** deyin. Bu uyarı, kurulum dosyası dijital imzalı olmadığı için çıkar. Dosyayı yalnız kendi kopyanızdan çalıştırın.
3. Program Başlat menüsünde **Netto** adıyla bulunur.

Windows 10 veya 11 (64 bit) ve .NET Framework 4.8 gerekir; güncel Windows'ta hazır gelir.

## İlk kullanım

- **Ayarlar → Pazaryerleri**: komisyon oranları 0 gelir. Kendi oranınızı satıcı panelinizden bakıp girin.
- Pazaryeri satışlarını **Satışlar** ekranına girin. Kasaya kendiliğinden eklenir; aynı parayı ayrıca gelir yazmayın, satışta girdiğiniz kargo ve komisyonu ayrıca gider yazmayın.
- Filament alımlarını **Filament** ekranına; ürün malzemesi, demirbaş, kira, fatura gibi harcamaları **Gelir-Gider** ekranına girin.

## Güncelleme

Program açılırken arka planda yeni sürüm var mı diye bakar (GitHub: `RbnApp/netto`). İnternet yoksa sessizce geçer.

- Yeni sürüm varsa pencerenin üstünde bir satır belirir: sürüm numarası ve **Güncelle**.
- **Ayarlar → Güncelleme**: kurulu sürüm, son denetimin sonucu, sürüm notları ve **Güncellemeleri denetle**.
- **Güncelle**: kurulum dosyası iner (vazgeçilebilir), yayındaki dosyayla boyutu ve SHA-256 özeti karşılaştırılır, defter `backups` klasörüne yedeklenir, program kapanır, kurulur ve yeniden açılır.
- Uyuşmayan ya da doğrulama bilgisi olmayan dosya çalıştırılmaz, silinir.
- Açık bir kayıt formu varken kurulum başlamaz.
- Kurulum yarıda kalırsa eski sürüm açılır ve "Güncelleme tamamlanamadı" der. Ayrıntı: `logs\update-setup.log`.

## Ofisteki bilgisayara taşıma

1. Eski bilgisayarda: **Ayarlar → Yedek ve veri → Yedek al**. Dosyayı USB belleğe kaydedin.
2. Yeni bilgisayara programı bir kez kurun: GitHub'daki `RbnApp/netto` deposunun **Releases** sayfasından en son `Netto-Setup-<sürüm>.exe` dosyasını indirip çalıştırın. Sonraki sürümler programın içinden gelir.
3. Yeni bilgisayarda: **Ayarlar → Yedek ve veri → Yedekten geri yükle** ile o dosyayı seçin.

İki bilgisayarın defteri **ayrıdır, eşitlenmez**. Taşıdıktan sonra kayıtları tek bilgisayara girin; yoksa sonradan birleştirilemez.

## Verileriniz

- Defter: `%APPDATA%\Netto\netto.db` (**Ayarlar → Veri klasörünü aç**).
- Programı güncellemek ya da kaldırmak defteri silmez.
- Düzenli olarak USB belleğe ya da buluta yedek alın.
- Bir sorun olursa aynı klasördeki `logs\error.log` dosyasını geliştiriciye gönderin.

## Geliştirici

.NET SDK ve Inno Setup 6 gerekir. Test, derleme ve kurulum dosyası tek komut:

```
powershell -ExecutionPolicy Bypass -File installer\build.ps1
```

Kurallar, klasör düzeni, yeni ekran ve tablo ekleme, yeni sürüm yayınlama: [CLAUDE.md](CLAUDE.md).
