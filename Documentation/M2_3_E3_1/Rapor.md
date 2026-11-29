# M2.3-E3.1 · Geliştirme binalarının varsayılan doğuşu

## Kök neden

Eski E3 oyuncusunda Level_01, Buildings altında tek bir TestCannonTower işareti taşıyor. İşaret ID 1, DevelopmentBuilding prefabı ve DestructibleIsland kaynak arazisine bağlı. E3’te menüden girildiğinde birinci örnek işaretin merkezinde oluşturuluyordu. İkinci Instantiate çağrısı komut satırında -e3-two-buildings bulunmasına bağlıydı. Eski giriş kodu F8’i ID 1’e, F9’u ID 2’ye bağlıyordu. Normal açılışta kullanıcının gördüğü tek merkez bina ve onu kaldıran F8 bu iki koşulla örtüşüyor.

Önceki E3 Player.log dosyasında merkezdeki ID 1 için DevelopmentTest yıkımı iki ayrı maçta kayıtlıydı. Önceki ek Editor testi ikinci binayı açan parametreyle çalıştırılmıştı. Dolayısıyla o sonuç normal standalone açılışını doğrulamıyordu. Prefabın sprite’ı, ilk destek denetimi ve yaşam döngüsü kaydı çalışıyordu; normal E3 açılışında ikinci bina bu denetimlere hiç ulaşmıyordu.

## Değişiklikler

- Assets/Gameplay/Scripts/Buildings/BuildingFallTester.cs artık menüden başlatılan her geliştirme maçında aynı prefabı işaretin solunda ve sağında oluşturuyor. Ek komut satırı parametresi gerekmiyor. İki örnek aynı başlangıç yolundan geçiyor. Başlangıç kaydı kimliği, dünya konumunu ve yerel destek veya ağ sunumu rolünü yazıyor. Tek sahneli doğrudan Editor arazi senaryoları orijinal test işaretini kullanmaya devam ediyor.
- Assets/Gameplay/Scripts/Buildings/DevelopmentBuildingInput.cs içinde **sol Shift + F9 soldaki ID 1**, **sol Shift + F8 sağdaki ID 2** olarak eşlendi. Her komut E3’ün mevcut yetki ve tek seferlik yıkım denetiminden geçiyor.
- Assets/UI/Tests/PlayMode/NavigationTests.cs iki kimliğin kaydını, tamamlanan destek başlangıcını, Grounded durumunu, sprite’ların açık olmasını, dünya X değerlerini ve görünür sınırların ayrılığını denetliyor. Yeni Campaign tuş testi F9, F9, F8, F8 dizisinde yalnız hedefin devreden çıktığını ve toplam iki olay üretildiğini kontrol ediyor.
- Önceki [E3 raporuna](../M2_3_E3/Rapor.md) sürüm notu eklendi. [Bekleyen multiplayer kabul kaydında](../QA/PendingMultiplayerAcceptance.md) iki bilgisayarlı işlemin başlatma ve tuş talimatları E3.1’e uyarlandı.

Level_01 işareti X=0 noktasında, prefabın genişliği 0,6 dünya birimi. Merkezler −0,65 ve +0,65 olduğundan binaların arasında 0,7 birim açıklık var. İki konum da mevcut merkezi plato üzerinde. Aynı kaynak arazi, yerçekimi, katman, düşüş ve terminal durum kuralları geçerli. Menüden girilen dört mod aynı kurulumu kullanıyor; online konukta sunum, yetkili hostta simülasyon kuruluyor. Steam lobi protokolü 2.
