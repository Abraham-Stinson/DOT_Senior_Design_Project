# M2 Finalization · Görev 04 · Victory & Defeat

## Sonuç ve sonlandırma

Level_01’in mevcut BattleSessionBootstrap bileşeni sahneye bağlı BattleMatch’i kurar. Gemi kimlikleri CombatTarget ve CombatHealth üzerindeki gerçek owner bilgisiyle belirlenir. BattleMatch iki geminin ölüm olayına abone olur. İki gemi hayattayken sonuç boş kalır. Ölüm olayı bekleyen değerlendirmeyi işaretler. Bir sonraki fizik adımı başında veya aynı karede fizik sonrası değerlendirmede iki HP değeri birlikte okunur. Blue kaybederse Red, Red kaybederse Blue kazanır. Aynı adımda iki gemi sıfıra düşerse Draw oluşur.

Sonuç değişmez değer olarak bir kez kaydedilir. Dünya, sonuç bildiriminden önce durdurulur ve gemi olay abonelikleri kaldırılır. Sahneye ait durdurma koşulu yeni hasarı, iyileşmeyi, altın harcama/ekleme, yeni arazi kesimi ve bina yıkımı isteklerini engeller. Aktif kule kontrolü çözülür, zeppelin görseli döner ve hareket girdisi ve hız sıfırlanır. Satın alma/taşıma girişleri kapanır. Geçici taşıma önizlemesi ve node işaretleri temizlenir. Sonuç anındaki bakiye korunur. Mermiler etkisizleştirilip kaldırılır. Cannon/Shield cooldown ve hareketi, pasif/maden geliri ile bina düşüşü ilerlemez. Zaman ölçeği değiştirilmez.

## Ekranlar ve tekrar oynama

BattleLaunchService mevcut Context ile sonuç durumunu taşır. ScreenRouter mevcut 15_Victory ve 16_Defeat prefablarını kullanır. Local PvP’de BLUE VICTORY, RED VICTORY veya DRAW yazılır. Campaign ve Battle vs AI için oyuncunun Context içindeki takımına göre VICTORY, DEFEAT veya DRAW yazılır. Draw mevcut Victory yerleşiminde sunulur. BattleHudState enum değerlerine Draw eklendi. Sonuç geldiğinde Pause ve gerçek Battle HUD gizlenir. Eski debug Win/Lose girişleri kapatıldı.

Menü üzerinden açılmış maçta Replay/Retry, Level_01’i mevcut unload kuyruğu üzerinden kapatır ve aynı Context, harita ve loadout ile yeniden additive açar. Main Menu normal kapanışı tetikler. Continue, Campaign haritasına veya Skirmish’e döner. Tek sahneli Editor prototipinde BattleLaunchService, gerçek sonuç oluşunca mevcut MainMenu’yu additive açar. Bu yoldaki Replay, mevcut yerel gameplay koşullarını sağlayan tek sahneli Level_01’i geri yükler.

## Campaign ilerlemesi

Mevcut ilerleme nesnesi yalnız bellekte yaşar. Geçerli Campaign sonucu, oyuncu takımı kazandıysa ve debug araçları maç boyunca kullanılabilir durumda olmadıysa ilerlemeye işlenir. Beraberlik, yenilgi, tek sahneli prototip, Skirmish, online sonuç ve tekrar aynı bölüm galibiyeti ödül vermez. Territory Balloon sabit Slot 1 ve ilk üç kart mevcut şartlarla başlar. Seviye 02 galibiyetinin Shield Tower kilidini açması, gerçek kart kataloğu ile izole testte doğrulanmıştır. Skirmish ve multiplayer hazırlık UI’si aynı ilerleme bilgisini okur.

Gerçek Level 02 sahnesi ve Campaign savaş entegrasyonu henüz yok. Bölüm seçimi Level 02 önizlemesini gösterebilir, oynatma yalnız uygulanan Level 01 için etkin. Shield Tower ödülüyle hazırlanmış gerçek loadout’ların mevcut iki bitlik kart kodlaması, online doğrulaması ve savaş sistemine aktarılması sonraki entegrasyon işidir. Oyuncu profiline kalıcı kayıt bulunmuyor.

## Değişen dosyalar

| Alan | Dosyalar |
|---|---|
| Sonuç | Yeni BattleMatch.cs ve .meta. BattleSessionBootstrap.cs, BattleLaunchContext.cs, BattleLaunchService.cs |
| Oyun sonu durdurma | BuildingPlacementController.cs, BalloonPlacementController.cs, BuildingActor.cs, BuildingSupport.cs, CannonProjectile.cs, CombatHealth.cs, CombatTarget.cs, GoldEconomy.cs, MiningCamp.cs, DestructibleTerrain.cs |
| Mevcut UI | ScreenRouter.cs, CampaignPreviewProgress.cs, BattleFieldHud.cs, BattleHud.cs, BattleHudState.cs, 15_Victory.prefab, 16_Defeat.prefab |
| Odaklı testler | MatchResultTests.cs ve CampaignMatchRewardTests.cs, ilgili Unity .meta dosyaları |

Gameplay veri assetleri, sahneler, vuruş istatistikleri, terrain algoritması ve ağ variant’ları bu görev kapsamında düzenlenmedi.

## Son doğrulama · 2 Aralık 2026

| Kontrol | Sonuç |
|---|---|
| Unity 6000.3.26f1 | Derleme başarılı |
| Odaklı EditMode | 23 geçti, 0 başarısız, 0 atlandı · [NUnit kaydı](M2_Task04/EditMode.xml) |
| Odaklı PlayMode | 6 geçti, 0 başarısız, 0 atlandı · [NUnit kaydı](M2_Task04/PlayMode.xml) |

Tek sahneli Level_01’de üç gerçek seviye 3 top mermisi Red Ship’i yenip BLUE VICTORY ekranını açtı. Maç sonrası HP, altın, terrain ve yerleştirme işlemleri engellendi. Aktif top ve havadaki mermi durduruldu. Replay sonrası 30 HP, 100 altın, başlangıç arazi checksum’ı, zeppelin konumu, boş bina/kule kayıtları ve yeniden kullanılabilir cevherler doğrulandı.

Mevcut BattleLaunchService üzerinden additive Local PvP, Battle vs AI ve Campaign açıldı. Gerçek CombatHealth bileşenleri testte doğrudan hasar aldı. RED VICTORY, DEFEAT ve DRAW ekranları, tek sonuç bildirimi, geç hasar reddi, aynı Context ile Retry/Replay, çift Replay engeli ve Main Menu dönüşü doğrulandı. Bu üç vaka menü maçlarının tam savaş kabulünü kapsamıyor.

Görev 03’ün bütün regresyon paketi, Release/Windows oyuncusu ve iki Steam hesabıyla online oyun bu görevde çalıştırılmadı.

## Doğrulama sınırı ve manuel kontrol

- Unity Editor’da Level_01’i tek başına ve debug izni kapalı açın. Gemilerden birini gerçek top atışlarıyla yenin. Takım sonucunu, taşıma/mermi/üretimin durmasını ve sonuç ekranındaki Replay’i kontrol edin.
- Replay sonrası yeni Level_01’de iki gemi 30 HP ile başlamalı. Altın, terrain, zeppelin konumu ve cevher işgali başlangıç durumuna dönmeli. Main Menu seçilince menü dışında Level_01 kalmamalı.
- Campaign ve Battle vs AI’nin additive sahnelerinde sonuç ekranı ve Retry, aşağıdaki kontrollü HP testiyle doğrulandı. Mevcut top/yerleştirme/ekonomi guard’ları tek sahneli Editor prototipi içindir. Campaign veya AI savaş galibiyeti uçtan uca kabul edilmedi.
- Online oyun, sunucu otoritesi ve sonuç yayını için oyun modundan bağımsız sonuç sözleşmesini kullanabilir. Bu görevde online combat bağlama, sonuç senkronizasyonu veya iki bilgisayarlı kabul yapılmadı.
