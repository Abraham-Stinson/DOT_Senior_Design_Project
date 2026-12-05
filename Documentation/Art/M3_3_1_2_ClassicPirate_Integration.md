# M3.3.1 ve M3.3.2 — Classic Pirate entegrasyonu

Classic Pirate Ship PS-R1 ve Air Tender PS-R1 paketlerindeki 32 gemi ve 20 filika PNG’si, manifest SHA-256 değerleriyle eşleşiyor. Sprite’lar 400 PPU, Full Rect, Bilinear ve Clamp ile aktarıldı. 1,25× gemi ve 1,15× filika ölçekleri exportlarda işlendiği için Unity’de ikinci kez uygulanmadı. Prefab kimlikleri, FishNet kayıtları ve Zeppelin kod adları korundu. Yelken, bayrak, mandal, kanca ve pervane parçaları M6 için bağımsız.

## Yanaşma, taşıma ve kadraj

- Blue gemisi sağa, Red gemisi sola bakıyor. Kıç istasyonları ve görsel ankrajlar birlikte aynalanıyor. Fizik ve ağ köklerinin ölçeği pozitif kaldı. Maç başında her iki filika gerçek pozisyonuyla kendi istasyonuna sabitleniyor. Mağaza oyuncu açana kadar kapalı.
- Yanaşma kökü, mevcut `(0, 0.62, 0)` noktasına göre takım yönünde aynalanan `(+1.095, +0.085, 0)` ofsetine karşılık geliyor. Gerçek filika konumu `DockAnchor − DockSocket` ile belirleniyor. Satın alma ve ayrılma mandalları açıyor. Serbest uçuşta yatay hareket yönü izleniyor ve dikey uçuş yönü koruyor.
- Dört bina kendi `CargoSocket` noktasını kullanıyor. Cannon Tower soketi `(0, 0.635, 0)` ile kule gövdesi ekseninde. Serbest taşıma 0,45× ölçekte kancanın altında, 1× yakalanmış önizleme mevcut yerleştirme kökünde kalıyor. Halat her iki durumda da görsel kanca ile bina soketini birleştiriyor.
- Level_01 kamerası 5,625 ortografik boyutta ve 20 × 11,25 dünya biriminde sabit. HUD ve bağlamsal arayüz kadrajla hizalı. 1024×768’de üst-alt, 2560×1080’de yan bantlar kullanılıyor. 1920×1080 ve 1280×720’de bant oluşmuyor.
- Görünen gemi genişliği 2,995 birim. Mevcut 2,4 × 0,6 hasar ve yerleştirme kutusu büyütülmedi. Pruva ve kıçtaki görsel uçlar kutunun dışına çıkabilir. Yelkenler ve bayraklar hasar alanına eklenmedi. İstasyon mevcut gemi etkileşim menzilinin içinde. Su çizgisi dünya Y = −3,4.

## Doğrulama

Unity 6000.3.26f1 derlemesi, 6/6 odaklı PlayMode ve 2/2 EditMode kontrolü başarılı. Red network varyantının ilk renk ayarı yanlış kalıtım hedefini kullanıyordu. Unity ile doğru hedef kaydedildikten sonra varyant, kayıt ve otorite kontrolleri geçti. MainMenu üzerinden Level_01 Local PvP, Campaign ve Battle vs AI çalıştırıldı. Local PvP’de iki istasyon, mağaza, satın almadan ayrılma, uçuş yönü, dört yükün her iki önizleme ölçeği ve yerleştirme doğrulandı. Gerçek Cannon mermileri, testte tekrarlanabilir mesafeye alınan hedef gemiye isabet etti. Replay iki filikayı yeniden kendi istasyonunda başlattı.

Kadraja ait görseller Level_01’in Unity kamera çıktısından, ilgili oranların viewport ölçüleriyle kaydedildi. Dört boyutun kamera dünya sınırları ve HUD ankrajları testte ölçüldü.

Ayrı yerel FishNet istemcisi yanaşma, yön, mağaza ve taşıma paketlerini doğruladı. Yeni güvenilir pilot mesajıyla Steam lobi protokolü 4’e çıkarıldı. İki bilgisayarlı Steam maçı [bekleyen kabul listesine](../QA/PendingMultiplayerAcceptance.md) eklendi.

[Ekran görüntüleri](M3_3_1_2_ClassicPirate_Gameplay/)
