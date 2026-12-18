# M4.12-E — Canlı HQ Shop kompakt kart entegrasyonu

M4.12-D kullanıcı manuel kabulü tamamlandı. Game HUD artık açık HQ mağazalarında onaylı Compact prefabını kullanır. Battle Preparation mevcut kart bileşenleriyle çalışır.

## Entegrasyon

- [BattlePresentation](../../Assets/Gameplay/Scripts/Core/BattlePresentation.cs), [HarborPresentation](../../Assets/UI/Resources/HarborPresentation.asset) ve [ortak tema](../../Assets/UI/Presentation/GameplayPresentationTheme.cs) her oyuncunun mağazasında beş [Compact kart](../../Assets/UI/Components/BuildingCardCompact.prefab) oluşturur. 382 × 134 panel, 62 × 70 kart kökü, 68 merkez aralığı, odak ölçeği, HQ gemisi projeksiyonu, başlık ve BUY/LEAVE yerleşimi korunur.
- [BuildingPlacementController](../../Assets/Gameplay/Scripts/Buildings/BuildingPlacementController.cs) yüklenmiş slotun [katalog kaydını](../../Assets/Gameplay/Scripts/Buildings/BuildingCardCatalog.cs) sunum için taşır. Portre slotun gerçek binasına ve oyuncu takımına göre seçilir. Bedel slotu oluştururken mevcut katalogdan alınır. İlk Voyage loadout'u Territory Balloon, Mining Camp, Cannon Tower ve iki boş slottur. Shield Tower uygun loadout'ta gösterilir.
- [BuildingCardView](../../Assets/UI/Presentation/BuildingCardView.cs) prefab GUID'sini koruyarak ortak sunum assembly'sine taşındı. Ad ve kilit metinlerini kullanan M4.12-D önizlemesi [BuildingCardCatalogBinding](../../Assets/UI/Runtime/BuildingCardCatalogBinding.cs) ile çalışır. İki prefabın script assembly kaydı ve önizleme assembly başvurusu güncellendi.
- Focus, mevcut seçili slottan gelir. Dolu slot bakiye altında kalıyorsa portre karartılır ve fiyat onaylı yetersiz altın rengine geçer. Yeterli altını olduğu halde BUY uygunluğu olmayan slot pasif görünür. Boş kart portre veya ücret göstermez. Açık mağazanın kart durumları güncel bakiye üzerinden yenilenir.
- Başarılı satın almada panel aynı anda kapanır ve taşıma başlar. Satın alınan kartın onaylı 0,14 sn Pressed animasyonu, kapanan panelden bağımsız görsel geri bildirim olarak oynar. Geri bildirim taşıma iptali, pause veya mağazanın yeniden açılması sırasında temizlenir.
- Tutorial kart sınırı mevcut `VisibleTutorialCard` üzerinden yeni kartın kökünü takip eder. Altın focus kartın kendi katmanında, tutorial vurgusu ayrı HUD katmanındadır. Eğitim state machine'i, dünya hedef okları ve Speed başlangıç kuralı mevcut kod üzerinden çalışır.

## Game View

Unity 6000.3.26f1 Play Mode'da Campaign_01, Competitive_01 Local PvP ve Competitive_01 Battle vs AI mağazaları 1280 × 720, 1920 × 1080 ve 2560 × 1440'ta incelendi. 720p'de fiyat metni doğal Canvas ölçeğiyle küçülür. Dört portre 1080p iki oyuncu görüntüsünde, Cannon ve Shield silüetleri dahil, ayrı ayrı görülebilir.

| 1920 × 1080 Game View | Gösterilen durum |
| --- | --- |
| [01 Campaign HQ Shop](../Art/M4_12_E_HQ_Shop_Integration/01_Campaign_HQ_Shop.png) | Üç dolu kart, iki boş slot ve mevcut HQ başlığı. |
| [02 Campaign Focused Card](../Art/M4_12_E_HQ_Shop_Integration/02_Campaign_Focused_Card.png) | Normal bakiyeyle Cannon Tower altın focus çerçevesi. |
| [03 Campaign Unaffordable Card](../Art/M4_12_E_HQ_Shop_Integration/03_Campaign_Unaffordable_Card.png) | 44 G bakiye, 45 G kart, karartılmış portre ve pasif BUY. |
| [04 Campaign Tutorial Highlight](../Art/M4_12_E_HQ_Shop_Integration/04_Campaign_Tutorial_Card_Highlight.png) | Territory Balloon üzerindeki ayrı tutorial sınırı. |
| [05 Competitive Blue](../Art/M4_12_E_HQ_Shop_Integration/05_Competitive_Blue_HQ_Shop.png) | Blue portreleri, Mining Camp focus ve P1 kontrolleri. |
| [06 Competitive Red](../Art/M4_12_E_HQ_Shop_Integration/06_Competitive_Red_HQ_Shop.png) | Red portreleri, Shield Tower focus ve P2 kontrolleri. |
| [07 Competitive iki oyuncu](../Art/M4_12_E_HQ_Shop_Integration/07_Competitive_Both_Players_HQ_Shop.png) | Her iki mağaza aynı karede, farklı kartlar odakta. |

## Teknik doğrulama

EditMode **7/7**. İki takımın dört portresi, gerçek katalog fiyatları, kart bağlamları ve durum temizliği için M4.12-D testleri geçti. Yeni kontrol ortak temanın 93 × 105 Compact master prefabına başvurduğunu doğruladı. [EditMode testleri](../../Assets/UI/Tests/EditMode/BuildingCardViewTests.cs)

Grafik PlayMode koşusunda Campaign mağazasının beş slotu, katalog fiyatları, odak, bakiye değişimi, yetersiz altın ve boş slot engeli, tek ücret, iade, yeniden docking ve Pause/Resume doğrulandı. Competitive_01 yerel PvP'de iki loadout, takım portreleri ve bağımsız focus doğrulandı. Battle vs AI rotası gerçek Competitive_01 oyuncu mağazasını açtı. Mevcut M4.12-D pressed testi ile Campaign yön eşdeğerliği ve Competitive P1/P2 izolasyonu testleri geçti.

Altı odaklı PlayMode senaryosunun tamamı geçti. İlk grafik koşusunda beş test geçti ve tutorial testindeki yeni doğrulama, docking sonrası sunum karesinden önce çalıştı. Test, kart kökünün Game HUD'da görünmesini bekleyecek şekilde düzeltildi. Tekrar koşusunda yön tuşlarıyla gerçek T01–T14 akışı, iki balon, maden, top, üç kartın tutorial hedefleri ve Speed başlangıcı doğrulandı. Başarılı koşularda beklenmeyen gameplay exception'ı raporlanmadı. [HQ mağazası testleri](../../Assets/UI/Tests/PlayMode/OfflineMatchIntegrationTests.HqShopCards.cs) · [Tutorial regresyon testi](../../Assets/UI/Tests/PlayMode/OfflineMatchIntegrationTests.TutorialRuntime.cs)

Canlı Steam testi gerçekleştirilmedi. Battle vs AI doğrulaması mevcut oyuncu akışı ve Compact HQ ile sınırlıydı.

## Manuel kabul

1. Campaign First Voyage'da HQ mağazasını açın. Üç portre, iki boş slot ve seçili kart başlığını kontrol edin. Kart yüzlerinde bina adı bulunmaz.
2. A/D ve sol/sağ oklarla gezinip iki sağ yön tuşunu birlikte kullanın. Tek geçiş olmalı. Bütçe yetersizken altın focus ve yetersiz altın görünümü birlikte görünmeli.
3. Geçerli bir kart alın. Bakiye bir kez düşmeli, panel kapanmalı ve taşıma başlamalı. Taşımayı iptal edin ve mağazayı tekrar açın. Bakiye, focus ve portreler güncel olmalı. Pause/Resume ve LEAVE akışını kontrol edin.
4. First Voyage eğitiminde balon, maden ve top kartı vurgularını izleyin. Vurgulu kartın altın focus çerçevesiyle birlikte gösterilebildiğini kontrol edin.
5. Competitive_01 Local PvP'de her iki oyuncunun kendi HQ mağazasını açın. P1 WASD, P2 yön tuşlarıyla ayrı seçim yapabilmeli. Battle vs AI akışında oyuncunun Compact HQ mağazasını kontrol edin.
