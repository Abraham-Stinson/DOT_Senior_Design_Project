# M2 Finalization · Görev 01 · Gameplay Debug Cleanup

## Neden ve kapsam

Level_01 doğrudan Unity Editor’da açıldığında TerrainDestructionTester, tek sahneli test yolunda sol tıklama için Shift şartını atlıyordu. Script aktif DestructibleIsland üzerinde etkin olduğundan normal denemelerde de maske değişiyordu. Diğer girişler, TerrainLayerTest ve TerrainSeparationTest bağlam menüleri, BattleSessionBootstrap üzerinden geçici DevelopmentBuilding üretimi, TestCannonTower işareti, Shift+F8/F9 yıkım kısayolları ve E1’in uzak TerrainCut alıcısıydı.

GoldEconomy ve CombatHealth yollarında oyuncunun erişebildiği test altın, hasar veya HP kısayolu bulunmadı. F1 ağ paneli teknik NetworkZeppelinTest sahnesine ait. MainMenu, NetworkTestPanel bileşenini prefab örneğinde zaten kapatıyor.

## Uygulama

`Enable Gameplay Debug Tools` ortak izni varsayılan olarak kapalıdır. Terrain tıklaması ve bina test kısayolları Editor veya Development koşulu ve bu izinle çalışır. Editor’a özel oyuk ve ayırma komutları ayrıca ortak izni denetler. Normal Level_01 girişinde BattleSessionBootstrap test işaretini etkinleştirmez ve geçici binalar oluşmaz. Uzak E1 debug kesimi, doğrulanmış FishNet bağlantısına ek olarak hostta aynı açık izni gerektirir. Normal multiplayer açılışında bu izin kapalıdır.

Gerçek CannonProjectile, mevcut balistik çarpışma ve DestructibleTerrain.ApplyDestruction yolunu kullanmaya devam eder. Kontrollü test API’leri de korunur. Aynı bağlantılı terrain bileşenine güvenli iniş, mevcut Inspector değerleri ve gerçek oyun prefabları olduğu gibi bırakıldı.

| Dosya | Değişiklik |
|---|---|
| GameplayDebugTools.cs ve .meta | Ortak izin, Editor menüsü ve Development argümanı |
| BattleSessionBootstrap.cs | Test bina işaretinin etkinleştirilmesi izne bağlı |
| TerrainDestructionTester.cs | Doğrudan Editor tıklaması ve Shift+sol tık izne bağlı |
| TerrainLayerScenarioTester.cs ve TerrainSeparationTester.cs | Editor derleme koşulu ve ortak izin |
| TerrainSync.cs | E1 debug isteği için host izni |
| BuildingFallTester.cs ve DevelopmentBuildingInput.cs | Geçici bina kurulumu ve yıkım tuşları için ortak izin |
| NavigationTests.cs | Kapalı ve açık izin senaryoları, gerçek mermi çarpışması ve Campaign kontrolü |

Sahne ve prefab dosyalarında değişiklik gerekmedi. Level_01’de UpperIsland, TerrainLayerTest, TerrainSeparationTest ve TestCannonTower zaten pasif olarak kayıtlı. Unity GUID ve sahne başvuruları korundu.

## Yeniden etkinleştirme ve manuel kontrol

- Unity 6000.3.26f1 Editor’da Play öncesinde **Tools → Gameplay → Enable Gameplay Debug Tools** işaretlenir. İzin o Editor oturumu boyunca tutulur. Normal oynanıştan önce işaret kaldırılır. Bina üretimine etki etmesi için yeni maç veya Play oturumu başlatılır.
- Tek başına Level_01 açıldığında izin açıkken sol tık terrain testini çalıştırır. Oyuk veya ayırma senaryosu için ilgili Hierarchy nesnesi ayrıca etkinleştirilir. Menüden girilen izinli maçta Shift+sol tık kesim yapar. Shift+F9 soldaki, Shift+F8 sağdaki geçici binayı kaldırır.
- Daha sonra oluşturulacak bir Development oyuncusu, `-enable-gameplay-debug-tools` argümanıyla açılabilir. Özel iki hesaplı debug denemesinde yetki hem host hem konukta açık olmalıdır. Normal maçta argüman kullanılmaz.
- Manuel kontrolde izin kapalıyken Level_01’e girip tıklayın, eski tuşları deneyin ve geçici binaların bulunmadığını kontrol edin. Ardından gerçek top atışıyla zemine vurun. Debug senaryosu gerekiyorsa izin açılıp yeni maç başlatılır.

## Kapsam dışındaki gözlemler

Mevcut CannonProjectile.Launch, gerçek top atışını doğrudan tek sahneli Level_01 Editor prototipiyle sınırlıyor. Bu prototip kısıtlaması görev kapsamında kaldırılmadı. Tarihî BuildingFallTests içindeki oyuk vakaları eski DifferentSurfaceLayer reddini bekliyor. Güncel aynı bağlantılı bileşene güvenli iniş kuralı korunuyor ve tarihî beklentiler bu odaklı koşuya alınmadı. İki hesaplı Steam kabul durumu değişmedi.

## Odaklı doğrulama · 2 Aralık 2026

Unity 6000.3.26f1 Editor derlemesi tamamlandı. Son PlayMode koşusunda 3 geçti, 0 başarısız ve 0 atlandı.

| Kontrol | Sonuç |
|---|---|
| Doğrudan Level_01, izin kapalı | Sol tık ve Shift+sol tık sonrası terrain checksum aynı kaldı. |
| Gerçek Cannon Projectile | Aynı sahnede mevcut projectile prefabı `Launch` yoluyla ateşlendi. Balistik çarpışma 626 piksel kaldırdı. |
| Doğrudan Level_01, izin açık | Editor sol tık testi 5.414 piksel kaldırdı. |
| Normal Campaign | Eski Shift+F8/F9 kısayolları maskeyi değiştirmedi. DevelopmentBuilding oluşmadı. Menüye dönüş geçti. |
| Açık izinle Campaign | Test binaları ayrı kimlik ve konumlarla etkinleşti. İki kısayol hedeflerine birer kez uygulandı. |

Release koşulu, Unity’nin Development bayrağı kapalı Windows Player script derlemesiyle ayrıca kontrol edildi. Gameplay DLL içinde DevelopmentBuildingInput, oyuk/ayırma komutları, uzak debug istek sayacı ve komut satırı okuyucusuna başvuru bulunmadı. Argüman, derleme sabiti olarak metadata içinde yer alır. Release izin özelliği doğrudan false döndürür. CannonProjectile ve ApplyDestruction mevcut. Çalıştırılabilir Windows oyuncusu veya Release build üretilmedi.
