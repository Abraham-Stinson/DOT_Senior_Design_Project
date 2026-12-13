# M4.4-E — HQ Card Shop Panel Redesign

`BattlePresentation.cs` içinde oluşturulan HQ mağazasının dış paneli, seçili bina adı ve BUY/LEAVE satırları yenilendi. Görseller mevcut `HarborPresentation` tema bağlantılarından geliyor. Sahne, prefab veya yeni artwork değişikliği gerekmedi.

| Öğe | Görsel ve yerleşim |
| --- | --- |
| Dış panel | `UI_Button_Normal`, `#1E4056`, dört kenarda 24 px 9-slice |
| Panel ölçüsü | 1920 × 1080 referansta mevcut 382 × 134 px |
| Seçili bina adı | Nunito ExtraBold, en fazla 21 px, `#FFF4DE`, merkez hizalı, panel merkezinden `(0, 50)` px |
| BUY ve LEAVE | Ortak lacivert komut paneli, Nunito Bold 19 px `#FFF4DE`, Nunito ExtraBold 18 px `#19384C` keycap metni |
| Komut yerleşimi | Mevcut BUY `(-77, -54)` px, LEAVE `(77, -54)` px, `0,8×` görsel ölçek |
| Keycap durumu | Kullanılabilir `UI_Button_Selected` `#F4CA70`, kullanılamaz `UI_Button_Disabled` `#70838D`. Ortak komut stili `UI_Button_Pressed` `#C99B42` durumunu da destekliyor. Başarılı BUY ve LEAVE mevcut akışta mağazayı kapatıyor. |

Panel mevcut HQ dünya konumunu kamera üzerinden takip ediyor. Merkez anchor ve pivot, 108 px konum ofseti ve ekran kenarı sınırlandırması korunuyor. Seçili bina adı aktif slotun kart verisinden geliyor. Uzun adlar mevcut alana sığacak şekilde küçülüyor ve gerektiğinde üç nokta ile gösteriliyor.

Beş slot mevcut 62 × 70 px boyutlarını ve 68 px merkez aralıklarını koruyor. İkonlar, fiyat yazıları, kart çerçeveleri, pasif ve seçili görünümler, boş slotlar ve seçim ölçek animasyonu mevcut kodu kullanıyor. First Voyage’da Territory Balloon, Mining Camp ve Cannon Tower ile iki boş slot bulunuyor. Building Card Design, M4.4 sonrasında ayrı bir backlog maddesi olarak açık.

BUY keycap’i mevcut `BuildingPlacementController.CanBuy` değerine göre güncelleniyor. Boş slot veya yetersiz altın durumunda gri keycap gösteriliyor. Satın alma, altın kesintisi ve taşıma hâlâ mevcut gameplay akışından yürütülüyor. Campaign’de SPACE ve X, yerel PvP’nin ikinci oyuncusunda ENTER ve BACKSPACE mevcut işlevlerini koruyor.

## Odaklı doğrulama

- **Unity 6000.3.26f1 PlayMode.** Üç odaklı senaryo başarılı. First Voyage gerçek Main Menu akışından açıldı. Mağaza giriş sekansında gizli kaldı ve gerçek HQ yanaşmasında açıldı. Beş slot, kart sprite ve fiyat bağlantıları, klavye navigasyonu, seçili başlık, boş slot ve yetersiz altın kontrolü doğrulandı. Yetersiz altın ve X ile çıkış kesinti yapmadı. Başarılı satın alma fiyatı bir kez düşürdü, mağazayı kapattı ve taşıma durumunu başlattı.
- **Competitive_01 yerel PvP.** İki pilot rakip HQ’da mağaza açamadı. Kendi HQ’larında seçimler, local tuş etiketleri, BUY kullanılabilirliği ve mağazadan ayrılma birbirinden bağımsız çalıştı. Mevcut iki pilotlu yanaşma ve ayrılma regresyon testi de geçti. Canlı Steam oturumu kullanılmadı.
- **Game View.** 1280 × 720, 1920 × 1080 ve 2560 × 1440 boyutlarında panel ölçüsü, dünya konumu, tuş satırları, HQ sağlık göstergesiyle aralık ve metin sınırları kontrol edildi. Geçici uzun kart adı başlığın panel içinde kaldığını doğruladı. Görsel kontroller geçici Unity test kopyasında çalıştırıldı.
- **Console.** Beklenmeyen çalışma zamanı hatası veya exception görülmedi. Yetersiz altın senaryosu beklenen oyun kaydını üretti. Steam kapalı uyarısı ve Editor lisans erişim belirteci bildirimi test sonucunu etkilemedi.

[HQ mağazası, 1920 × 1080](../Art/M4_4_E_HQ_Card_Shop/01_HQ_Card_Shop.png) · [Cannon Tower seçili, 1920 × 1080](../Art/M4_4_E_HQ_Card_Shop/02_HQ_Card_Shop_Selected_Card.png)

## Manuel kabul

1. Main Menu → Campaign → First Voyage üzerinden girin. Giriş sekansında mağaza görünmemeli. Aktif oynanışta HQ’ya yaklaşın ve DOCK üzerinden mağazayı açın.
2. A/D ile beş slotu dolaşın. Üç kartın adı ve fiyatı seçime uymalı. Boş slotta BUY gri olmalı ve Space satın alma başlatmamalı.
3. Yeterli altınla bir kart alın. Gerçek fiyat bakiyeden bir kez düşülmeli, panel kapanmalı ve Air Tender taşıma durumuna geçmeli. X ile ayrı bir denemede harcama yapmadan çıkın.
4. Competitive_01 yerel PvP’de iki pilotla kendi HQ gemilerinize yanaşın. Her oyuncunun kendi kartlarını, seçimini, satın alma durumunu ve tuş etiketlerini kontrol edin.
