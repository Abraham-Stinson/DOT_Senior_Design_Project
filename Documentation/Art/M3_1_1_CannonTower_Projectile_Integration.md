# M3.1.1-I · Cannon Tower ve Projectile Lv1

4 Aralık 2026 · Unity 6000.3.26f1

## Entegrasyon

Cannon Tower Lv1 için Blue ve Red gövde, panel, cannon başı, pirinç dişli ve taşıyıcı PNG’leri entegre edildi. Gövde, panel ve mekanik taşıyıcı sabit. Cannon başı ve dişli ortak R1 pivotuyla dönüyor. Takım rengi PNG’lerde hazır olduğu için renderer tint beyaz. Aynı renk eşlemesi taşıma önizlemesinde kullanılıyor.

PNG importu 400 PPU, Single / Full Rect, Bilinear, Clamp, sRGB, alpha transparency, sıkıştırmasız ve mipmapsiz. Pivotlar onaylı R1 metadata değerleriyle eşlendi.

Lv1 pivotu köke göre (0, 0.48, 0), namlu ağzı pivotun altında (0.376, -0.004, 0). Kullanıcı onayından sonra gerçek mermi spawn ve trajectory aynı R1 Muzzle'a bağlandı. Lv2 ve Lv3 mevcut placeholder rig, (0, 0.29, 0) pivot ve (0.60, 0, 0) muzzle değerlerine dönüyor. Mermi çıkış konumu Lv1’de değiştiği için önceki sürüme göre yakın arazi/kalkan teması farklı olabilir. Atış yönü, balistik, hız, hasar, patlama yarıçapı, cooldown, collider, footprint, dock ve territory değerleri mevcut tanımlarından okunuyor.

Lv1 merminin Blue/Red sprite seçimi hostta ve FishNet sunumunda takım ve güncel seviyeden geliyor. Görsel +X yönü uçuş vektörünü takip ediyor. Kalkan temasıyla Lv1’e düşüş sprite’ı, mevcut 0.14 kök çapı ve 0.07 CircleCast yarıçapıyla birlikte gösteriyor. Lv2/3 mermi placeholder’ları ve mevcut isabet görseli korunuyor.

## Dosyalar

- Assets/Gameplay/Art/Cannon/Lv1 altında 12 onaylı PNG ve Unity import metadata dosyaları
- CannonTower.prefab ve CannonProjectile.prefab, mevcut GUID’lerle
- CannonTower.cs, CannonProjectile.cs ve taşıma sprite seçimi için BuildingPlacementController.cs
- LocalGameplayTests.cs ve OfflineMatchIntegrationTests.cs

## Doğrulama

- Unity derlemesi başarılı. Altı odaklı PlayMode testi geçti. Final düz zemin ve ekran kaydı senaryosu ayrı takip koşusunda 1/1 geçti.
- Her iki takımda 0–359° arası her tam derecede R1 namlu ağzı ve dönen dişli hizası kontrol edildi. Sabit gövde/taşıyıcı, gerçek mermi başlangıcı, Lv2 ve Lv3’te placeholder dönüşü doğrulandı.
- MainMenu → Local PvP → Level_01 üzerinden iki takımın satın alma, inşa, dock, contextual komutları, trajectory, gerçek atış ve çıkış akışı geçti. Kalkan matrisi Lv1’e geçişi, ayrı duraklamaları ve tahmin/gerçek isabet uyumunu doğruladı.
- Konuk mermi sunumu izole replikasyon testiyle kontrol edildi. İki bilgisayarlı Steam kabulü bekliyor.
- Dik arazi kenarlarında mevcut geniş footprint’in bir ucu desteklenirken daha dar görsel taban ile eğim arasında boşluk görülebilir. Düz zemin kayıtlarında taban araziye oturuyor. Gameplay desteği mevcut kurallarla çalışıyor.
- Kaynak projectile metadata durum etiketi eski kalmış. Kullanıcının açık görsel kabulü esas alındı ve Unity’ye kopyalanan 12 PNG kaynakla byte düzeyinde eşleşti.

## 1920×1080 gameplay kayıtları

- [İnşa](M3_1_1_Gameplay/01_R1_Construction_1920.png)
- [Blue/Red komutları](M3_1_1_Gameplay/02_R1_Context_1920.png)
- [İki namlu ve trajectory](M3_1_1_Gameplay/03_R1_Trajectory_1920.png)
- [İki takımın gerçek atışı](M3_1_1_Gameplay/04_R1_Fired_1920.png)
