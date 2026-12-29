namespace Netto.Core
{
    /// <summary>Every text the user sees (Turkish) is defined here and nowhere else.</summary>
    public static class Strings
    {
        // Navigation and screen titles
        public const string Overview = "Özet";
        public const string Entries = "Gelir-Gider";
        public const string Sales = "Satışlar";
        public const string Filament = "Filament";
        public const string Settings = "Ayarlar";
        public const string VersionFormat = "Sürüm {0}";

        // Common buttons
        public const string Ok = "Tamam";
        public const string Cancel = "Vazgeç";
        public const string Save = "Kaydet";
        public const string Edit = "Düzenle";
        public const string Delete = "Sil";
        public const string SearchLabel = "Ara:";
        public const string AllMonths = "Tüm aylar";
        public const string PreviousMonth = "Önceki ay";
        public const string NextMonth = "Sonraki ay";

        // Columns and fields
        public const string Date = "Tarih";
        public const string Kind = "Tür";
        public const string Category = "Kategori";
        public const string Description = "Açıklama";
        public const string Amount = "Tutar";
        public const string Marketplace = "Pazaryeri";
        public const string ProductColumn = "Ürün";
        public const string ProductName = "Ürün adı";
        public const string OrderNo = "Sipariş No";
        public const string Quantity = "Adet";
        public const string UnitPrice = "Birim Fiyat";
        public const string Revenue = "Ciro";
        public const string CommissionPercent = "Komisyon %";
        public const string Commission = "Komisyon";
        public const string Shipping = "Kargo";
        public const string OtherDeduction = "Diğer Kesinti";
        public const string Payout = "Hesaba Geçecek";
        public const string UnitCost = "Birim Maliyet";
        public const string NetProfit = "Net kâr";
        public const string Status = "Durum";
        public const string Active = "Etkin";
        public const string Name = "Ad";

        public const string Income = "Gelir";
        public const string Expense = "Gider";
        public const string Completed = "Tamamlandı";
        public const string Returned = "İade";

        // Overview
        public const string CashIncome = "Kasa geliri";
        public const string CashBalance = "Kasa farkı";
        public const string CashBalanceHint = "Kasa geliri − gider";
        public const string ExpenseHint = "Girdiğin gider kayıtları";
        public const string SalesCount = "Satış adedi";
        public const string RevenueHint = "Tamamlanan satışlar";
        public const string NetProfitHint = "Satışlardan kalan net kâr (vergiler dahil değildir)";
        public const string IncomeBreakdownFormat = "Satışlardan {0}\nDiğer gelir {1}";
        public const string NoReturns = "İade yok";
        public const string ReturnsFormat = "Ayrıca {0} adet iade";
        public const string OverviewNote = "Satışlar kasaya kendiliğinden eklenir; pazaryeri ödemesini ayrıca gelir yazmayın. " +
            "Ürün maliyeti yalnız net kârda düşülür (filament alımını zaten gider olarak giriyorsunuz). Vergiler dahil değildir.";
        public const string ExpenseBreakdown = "Gider dağılımı";
        public const string SalesByMarketplace = "Pazaryerine göre satış";
        public const string LastSixMonths = "Son 6 ay";
        public const string NoExpenseThisMonth = "Bu ay gider kaydı yok.";
        public const string NoSaleThisMonth = "Bu ay satış yok.";
        public const string ScopeMonth = "Excel: seçili ay";
        public const string ScopeYear = "Excel: seçili yıl";
        public const string ScopeAll = "Tüm kayıtlar";
        public const string ScopeAllChoice = "Excel: tüm kayıtlar";
        public const string YearFormat = "{0} yılı";
        public const string ExportExcel = "Excel'e aktar";
        public const string ExcelFilter = "Excel dosyası (*.xlsx)|*.xlsx";
        public const string ExcelSavedFormat = "Excel dosyası kaydedildi:\n{0}";

        // Entries
        public const string NewIncome = "Yeni gelir";
        public const string NewExpense = "Yeni gider";
        public const string IncomeAndExpense = "Gelir ve gider";
        public const string OnlyIncome = "Yalnız gelir";
        public const string OnlyExpense = "Yalnız gider";
        public const string AllCategories = "Tüm kategoriler";
        public const string IncomeSuffix = " (gelir)";
        public const string EntriesNote = "Satış gelirleri burada görünmez: Satışlar ekranından kasaya kendiliğinden eklenir.";
        public const string EntriesTotalFormat = "{0} kayıt   ·   Gelir {1}   ·   Gider {2}   ·   Fark {3}";
        public const string NoEntries = "Bu seçimde kayıt yok.\nYeni gider ya da gelir eklemek için yukarıdaki düğmeleri kullanın.";
        public const string ConfirmDeleteEntryFormat = "{0} · {1} · {2}\n\nBu kayıt silinsin mi? Geri alınamaz.";
        public const string NewExpenseTitle = "Yeni gider";
        public const string NewIncomeTitle = "Yeni gelir";
        public const string EditExpenseTitle = "Gideri düzenle";
        public const string EditIncomeTitle = "Geliri düzenle";
        public const string AmountLira = "T_utar (₺)";
        public const string DateAccess = "_Tarih";
        public const string CategoryAccess = "_Kategori";
        public const string DescriptionAccess = "_Açıklama";
        public const string IncomeFormHint = "Pazaryeri satışlarını buraya yazmayın; Satışlar ekranından girin.";
        public const string ExpenseFormHint = "Satışta girdiğiniz kargo ve komisyonu burada tekrar gider yazmayın.";
        public const string ExpenseFilamentHint = "Filament alımını Filament ekranından girin: stok tutulur, gideri kendiliğinden yazılır.";
        public const string ChooseCategory = "Kategori seçin.";
        public const string AmountAboveZero = "Tutar sıfırdan büyük olmalı.";

        // Sales
        public const string NewSale = "Yeni satış";
        public const string EditSaleTitle = "Satışı düzenle";
        public const string AllMarketplaces = "Tüm pazaryerleri";
        public const string SalesSearchHint = "Ürün adı ya da sipariş no";
        public const string SalesTotalFormat = "{0} satış   ·   Ciro {1}   ·   Hesaba geçecek {2}   ·   Net kâr {3}";
        public const string NoSales = "Bu seçimde satış yok.\nİlk satışınızı \"Yeni satış\" düğmesiyle ekleyin.";
        public const string ConfirmDeleteSaleFormat = "{0} · {1} · {2}\n\nBu satış silinsin mi? Geri alınamaz.";
        public const string MarketplaceAccess = "_Pazaryeri";
        public const string StatusAccess = "D_urum";
        public const string ProductNameAccess = "_Ürün adı";
        public const string OrderNoAccess = "_Sipariş no (isteğe bağlı)";
        public const string QuantityAccess = "A_det";
        public const string UnitPriceAccess = "_Birim satış fiyatı (₺)";
        public const string CommissionAccess = "_Komisyon (%)";
        public const string ShippingAccess = "K_argo (₺)";
        public const string OtherDeductionAccess = "Diğer k_esinti (₺)";
        public const string UnitCostAccess = "Birim ürün _maliyeti (₺)";
        public const string Calculation = "Hesap";
        public const string PayoutLabel = "Hesaba geçecek";
        public const string Margin = "Kâr oranı (ciroya göre)";
        public const string CalculationHint = "Net kâr = hesaba geçecek − ürün maliyeti. Vergiler dahil değildir.\n" +
            "İadede ciro, komisyon ve maliyet sayılmaz; kargo ve kesinti zarar kalır.";
        public const string NoRateHint = "Oran girilmemiş. Kendi oranını gir (Ayarlar > Pazaryerleri).";
        public const string ChooseMarketplace = "Pazaryeri seçin.";
        public const string EnterProductName = "Ürün adı yazın.";
        public const string QuantityRange = "Adet 1 ile 100.000 arasında tam sayı olmalı.";

        // Settings
        public const string Categories = "Kategoriler";
        public const string Marketplaces = "Pazaryerleri";
        public const string BackupAndData = "Yedek ve veri";
        public const string AddCategory = "Kategori ekle";
        public const string Rename = "Düzenle";
        public const string ToggleActive = "Pasife al / etkinleştir";
        public const string AddMarketplace = "Pazaryeri ekle";
        public const string EditMarketplace = "Ad / oran değiştir";
        public const string RatesNote = "Komisyon oranları 0 gelir. Kendi oranını gir: oran, pazaryeri satıcı panelinde ya da " +
            "sözleşmende yazar ve ürün kategorisine göre değişebilir. Satış girerken oran değiştirilebilir.";
        public const string SelectRowFirst = "Önce listeden bir satır seçin.";
        public const string ConfirmDeleteCategoryFormat = "\"{0}\" kategorisi silinsin mi?";
        public const string ConfirmDeleteMarketplaceFormat = "\"{0}\" pazaryeri silinsin mi?";
        public const string NewCategoryTitle = "Yeni kategori";
        public const string EditCategoryTitle = "Kategoriyi düzenle";
        public const string NewMarketplaceTitle = "Yeni pazaryeri";
        public const string EditMarketplaceTitle = "Pazaryerini düzenle";
        public const string NameAccess = "_Ad";
        public const string KindAccess = "_Tür";
        public const string ExpenseCategory = "Gider kategorisi";
        public const string IncomeCategory = "Gelir kategorisi";
        public const string RateHint = "Kendi oranını gir (satıcı paneli / sözleşme). Oran değişikliği eski satışları etkilemez.";
        public const string BackupTitle = "Yedek al";
        public const string BackupHint = "Defterin tamamını tek dosyaya kaydeder. Düzenli olarak USB belleğe ya da buluta yedek alın.";
        public const string BackupButton = "Yedek al…";
        public const string RestoreTitle = "Yedekten geri yükle";
        public const string RestoreHint = "Seçtiğiniz yedek mevcut defterin yerini alır. Öncesinde mevcut defter otomatik olarak yedekler klasörüne kopyalanır.";
        public const string RestoreButton = "Yedekten geri yükle…";
        public const string RestoreConfirmButton = "Geri yükle";
        public const string DataFolder = "Veri klasörü";
        public const string OpenDataFolder = "Veri klasörünü aç";
        public const string BackupFilterFormat = "{0} yedeği (*.db)|*.db";
        public const string AllFilesFilter = "|Tüm dosyalar (*.*)|*.*";
        public const string BackupFileWord = "yedek";
        public const string BackupDoneFormat = "Yedek alındı:\n{0}";
        public const string ConfirmRestoreFormat = "Mevcut defterdeki kayıtların yerine bu yedek gelecek:\n{0}\n\n" +
            "Mevcut defter önce otomatik olarak yedeklenir. Devam edilsin mi?";
        public const string RestoreDoneFormat = "Yedek geri yüklendi.\n\nÖnceki defterin kopyası:\n{0}";

        // Updates
        public const string UpdateTab = "Güncelleme";
        public const string CheckUpdates = "Güncellemeleri denetle";
        public const string UpdateButton = "Güncelle";
        public const string InstalledVersionFormat = "Kurulu sürüm: {0}";
        public const string UpdateNotChecked = "Henüz denetlenmedi.";
        public const string UpdateCheckedFormat = "Son denetim {0}: {1}";
        public const string UpToDate = "Program güncel.";
        public const string UpdateFoundFormat = "Yeni sürüm var: {0}";
        public const string UpdateDownloadingFormat = "{0} indiriliyor…  %{1}";
        public const string ReleaseNotesFormat = "{0} sürümünde neler var";
        public const string UpdateHint = "Güncellemeden önce defter kendiliğinden yedeklenir; program kapanır, kurulur ve yeniden açılır. " +
            "Kayıtlarınız değişmez.";
        public const string UpdateNoRelease = "Henüz yayınlanmış bir sürüm bulunamadı.";
        public const string UpdateOffline = "İnternete ulaşılamadı. Bağlantınızı kontrol edip yeniden deneyin.";
        public const string UpdateServerFormat = "Güncelleme sunucusu şu an yanıt veremiyor (kod {0}). Daha sonra yeniden deneyin.";
        public const string UpdateBadAnswer = "Güncelleme bilgisi anlaşılamadı. Daha sonra yeniden deneyin.";
        public const string UpdateNoSetupFormat = "Bu sürümde kurulum dosyası ({0}) yok. Daha sonra yeniden deneyin.";
        public const string UpdateBadAddress = "İndirme adresi beklenen yer değil. Güncelleme yapılmadı.";
        public const string UpdateNoDigest = "Bu sürümün doğrulama bilgisi yok. Güvenlik için dosya indirilmedi ve kurulmadı.";
        public const string UpdateMismatch = "İndirilen dosya yayınlanan dosyayla uyuşmuyor. Dosya silindi, kurulmadı.";
        public const string UpdateWriteFormat = "İndirilen dosya kaydedilemedi. {0}";
        public const string UpdateNotInstalled = "Bu kopya kurulum dosyasıyla kurulmamış, kendini güncelleyemez. " +
            "Kurulum dosyasıyla bir kez kurun.";
        public const string UpdateCloseForms = "Açık pencere varken kurulum başlamaz. Pencereyi kaydedip ya da kapatıp \"Güncelle\"ye yeniden basın.";
        public const string UpdateBackupFailedFormat = "Defter yedeklenemedi, güncelleme durduruldu. {0}";
        public const string UpdateUnfinishedFormat = "Güncelleme tamamlanamadı ({0}). Program {1} sürümüyle açıldı; defteriniz duruyor. " +
            "Yeniden denemek için \"Güncelle\"ye basın.";

        // Input messages
        public const string EnterAmount = "Tutar girin.";
        public const string NegativeAmount = "Tutar eksi olamaz.";
        public const string BadAmount = "Tutar anlaşılamadı. Örnek: 1.234,56";
        public const string AmountTooLarge = "Tutar çok büyük.";
        public const string BadRate = "Oran anlaşılamadı. Örnek: 12,5";
        public const string RateRange = "Komisyon oranı 0 ile 100 arasında olmalı.";
        public const string BadDateFormat = "Tarih anlaşılamadı. Örnek: {0}";
        public const string DateRevertedFormat = "\"{0}\" anlaşılamadı; gg.aa.yyyy yazın. Önceki tarih duruyor.";

        // Errors
        public const string OperationFailed = "İşlem tamamlanamadı.";
        public const string DataArgumentNeedsFolder = "--data parametresinden sonra klasör yazılmalı.";
        public const string CannotOpenFormat = "Defter dosyası açılamadı: {0}\n{1}";
        public const string NewerSchemaFormat = "Bu defter, programın daha yeni bir sürümüyle oluşturulmuş. Lütfen {0} programını güncelleyin. (Defter şeması {1}, bu program {2})";
        public const string CategoryInUse = "Bu kategoride kayıt var, silinemez. Pasife alabilirsiniz.";
        public const string MarketplaceInUse = "Bu pazaryerinde satış var, silinemez. Pasife alabilirsiniz.";
        public const string NameRequired = "Ad boş olamaz.";
        public const string NameExists = "Bu ad zaten var.";
        public const string CategoryKindMismatch = "Türe uygun bir kategori seçin.";
        public const string ProductNameRequired = "Ürün adı boş olamaz.";
        public const string NegativeValues = "Tutarlar eksi olamaz.";
        public const string BackupOverLiveFile = "Yedek, defter dosyasının üzerine yazılamaz. Başka bir ad seçin.";
        public const string BackupNotFound = "Yedek dosyası bulunamadı.";
        public const string BackupIsLiveFile = "Seçtiğiniz dosya zaten kullanılan defter.";
        public const string NotABackupFormat = "Bu dosya bir {0} yedeği değil ya da bozuk.";
        public const string BackupCorrupt = "Yedek dosyası bozuk (bütünlük denetimi başarısız).";
        public const string BackupNewerFormat = "Bu yedek programın daha yeni bir sürümüyle alınmış. Önce {0} programını güncelleyin.";
        public const string RestoreFailedFormat = "Geri yükleme başarısız oldu, eski defter korundu. {0}";

        // Excel
        public const string Period = "Dönem";
        public const string SalesPayout = "Satışlardan hesaba geçecek";
        public const string OtherIncome = "Diğer gelirler";
        public const string ReturnCount = "İade adedi";
        public const string NoTaxes = "Vergiler dahil değildir.";

        // Filament screen
        public const string BuyFilament = "Filament al";
        public const string AverageKgCost = "Ortalama 1 kg fiyatı";
        public const string LastKgCost = "Son alımın 1 kg fiyatı";
        public const string Stock = "Stok";
        public const string AverageKgCostNote = "Ödenen toplam ÷ alınan toplam kg";
        public const string LastKgCostNoteFormat = "{0} alımı";
        public const string SpoolsFormat = "{0} adet";
        public const string NoFilament = "Henüz filament alımı yok: ilk alımınızı \"Filament al\" düğmesiyle girin.";
        public const string Purchases = "Alımlar";
        public const string Moves = "Stok hareketleri";
        public const string Spools = "Adet";
        public const string Kg = "kg";
        public const string KgCostColumn = "1 kg fiyatı";
        public const string Note = "Not";
        public const string Move = "Hareket";
        public const string MoveUsed = "Makara bitti";
        public const string MoveCount = "Sayım düzeltme";
        public const string UseSpool = "1 makara bitti";
        public const string CountStock = "Sayım düzelt";
        public const string UndoMove = "Geri al";
        public const string NoMoves = "Henüz stok hareketi yok.";
        public const string ConfirmDeletePurchaseFormat = "{0} · {1} · {2}\n\nBu alım silinsin mi? Gelir-Gider'deki gideri de silinir. Geri alınamaz.";
        public const string ConfirmDeleteLinkedPurchaseFormat = "{0} · {1} · {2}\n\nBu alım silinsin mi? Gideriniz Gelir-Gider'de kalır, yalnız bağlantı kalkar.";
        public const string ConfirmUndoMoveFormat = "{0} · {1}\n\nBu stok hareketi geri alınsın mı?";

        // Filament purchase form
        public const string NewPurchaseTitle = "Filament al";
        public const string EditPurchaseTitle = "Filament alımını düzenle";
        public const string LinkExpense = "Bu alım g_iderlerde zaten var";
        public const string LinkExpenseNone = "Bağlanmamış filament gideri yok";
        public const string ExpenseToLink = "Gi_der kaydı";
        public const string ExpenseChoiceFormat = "{0}  ·  {1}  ·  {2}";
        public const string SpoolsAccess = "Ade_t (makara)";
        public const string SpoolKgAccess = "_Makara ağırlığı (kg)";
        public const string TotalPaid = "Ödenen _toplam (₺, kargo ve KDV dahil)";
        public const string NoteAccess = "_Not (isteğe bağlı)";
        public const string LinkedPurchaseHint = "Tarih ve tutar bağlı giderden gelir; yeni gider yazılmaz.";
        public const string PurchaseExpenseHint = "Kaydedince Gelir-Gider'e gider olarak kendiliğinden yazılır.";
        public const string PurchaseSummaryFormat = "{0} adet   ·   {1} kg   ·   1 kg fiyatı {2}";
        public const string ChooseExpense = "Gider kaydı seçin.";
        public const string CountFormat = "Kayıtlı stok: {0} adet";
        public const string CountedSpools = "_Elinizdeki makara sayısı";
        public const string CountHint = "Aradaki fark stok hareketi olarak yazılır. Kasa ve giderler değişmez.";

        // Filament messages
        public const string FilamentEntryLocked = "Bu gider bir filament alımına bağlı. Filament ekranından düzenleyin ya da silin.";
        public const string FilamentExpenseFormat = "Filament alımı: {0} makara, {1} kg";
        public const string FilamentBadWeight = "Makara ağırlığını kg olarak yazın. Örnek: 1 ya da 0,75";
        public const string FilamentExpenseUnavailable = "Bu gider artık bağlanamıyor. Listeyi yenileyip yeniden seçin.";
        public const string FilamentStockNegative = "Yapılamaz: makaraların bir kısmı bitmiş görünüyor, stok eksiye düşer. " +
            "Önce stok hareketlerinden ilgili kaydı geri alın.";
        public const string FilamentCountRange = "Makara sayısı 0 ile 100.000 arasında tam sayı olmalı.";
        public const string FilamentNothingBought = "Önce bir filament alımı girin.";

        // Filament Excel sheet
        public const string PurchaseSheet = "Filament alımları";
        public const string SpoolKgColumn = "Makara (kg)";
        public const string StockSpools = "Stok (adet)";
        public const string StockTodayNote = "Stok, seçilen döneme değil bugüne aittir.";

        // Spreading an expense over months
        public const string SpreadAccess = "A_ylara yay (yalnız Dükkân kârını etkiler)";
        public const string SpreadStartAccess = "Ba_şlangıç ayı";
        public const string SpreadStartYear = "Başlangıç yılı";
        public const string SpreadCountAccess = "Ka_ç ay";
        public const string SpreadSummaryFormat = "{0} – {1}, ayda {2}";
        public const string SpreadUnevenFormat = "{0} – {1}, ayda {2} (ilk {3} ay {4})";
        public const string SpreadCashNote = "Kasadan tutarın tamamı ödeme tarihinde çıkar.";
        public const string SpreadCountRange = "Ay sayısı 2 ile 120 arasında olmalı.";
        public const string SpreadOnlyExpense = "Yalnız giderler aylara yayılabilir.";
        public const string SpreadColumn = "Yayma";
        public const string SpreadMarkFormat = "{0} aya yayılı";

        // Shop profit
        public const string ShopProfit = "Dükkân kârı";
        public const string ShopSalesProfit = "Net kâr (satış)";
        public const string ShopOtherIncome = "Diğer gelir";
        public const string ShopExpense = "Giderler";
        public const string ShopSpreadPart = "Bunun yayılan payı";
        public const string ShopProfitHint = "Net kâr yalnız satışlardan kalandır; Dükkân kârı buna diğer gelirleri ekler, " +
            "bu aya düşen dükkân giderlerini çıkarır. Vergiler dahil değildir.";
        public const string InProfit = "Dükkân kârı";
        public const string InProfitAccess = "_Dükkân kârına katılsın";
        public const string InProfitHint = "Kapalıysa bu kategorinin kayıtları Dükkân kârı hesabına girmez (kasaya yine girer). " +
            "Satışta ürün maliyeti olarak zaten düşülen alımlar (ör. filament, ürün malzemesi) kapalı olmalı; yoksa iki kez düşülür.";
        public const string CategoriesNote = "\"Dükkân kârı\" işareti olan kategoriler Özet'teki Dükkân kârı hesabına katılır. " +
            "Filament ve ürün malzemesi (çakmak, anahtarlık zinciri gibi) satışta ürün maliyetine yazılır; " +
            "bu yüzden Dükkân kârına katılmaz. Değiştirmek için kategoriyi düzenleyin.";

        // Excel columns for spread entries
        public const string SpreadStartColumn = "Yayma başlangıcı";
        public const string SpreadMonthsColumn = "Yayma (ay)";

        // Default categories and marketplaces written into a new ledger
        public const string MaterialCategory = "Filament / Reçine";
        public static readonly string[] DefaultIncomeCategories = { "Elden satış", "Diğer gelir" };
        public static readonly string[] DefaultExpenseCategories =
        {
            MaterialCategory, "Paketleme", "Kargo (satış dışı)", "Kira", "Fatura (elektrik, su, internet)",
            "Makine / Yedek parça", "Reklam", "Diğer gider"
        };
        // Added or renamed by schema step 3; the list above stays as the first release wrote it.
        public const string OldPartsCategory = "Makine / Yedek parça";
        public const string PartsCategory = "Yedek parça / Bakım";
        public const string EquipmentCategory = "Demirbaş";
        public const string SetupCategory = "Tadilat / Kurulum";
        public const string ProductMaterialCategory = "Ürün malzemesi";
        /// <summary>Listed after every other expense category.</summary>
        public const string OtherExpenseCategory = "Diğer gider";
        public static readonly string[] DefaultMarketplaces = { "Trendyol", "Hepsiburada", "N11", "Amazon", "Etsy", "Diğer" };
    }
}
