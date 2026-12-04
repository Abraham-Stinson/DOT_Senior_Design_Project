# M3.1.1 · Photoshop Cannon Assets Unity Integration

4 Aralık 2026 · Unity 6000.3.26f1

Cannon Tower PS-R1 ve Cannon Projectile PS-R2, Blue ve Red için entegre edildi. Photoshop PNG’leri 400 PPU, Single / Full Rect, Bilinear, Clamp, sRGB, saydam alfa, sıkıştırmasız ve mipmapsiz içe aktarılıyor. Gövde ve mermi için mevcut sprite GUID’leri korundu. Kule ve mermi prefab GUID’leri değişmedi.

Body, TeamColorPanel ve MechanicalSupport sabit. CannonHead ve BrassGear ortak R1 pivotunda dönüyor. Panel gövdenin arkasında, mekanik taşıyıcı kökten Y=0.32 konumunda. Gövde zemin çizgisi köke göre Y=−0.45. Üç seviye, kendi görselleri hazırlanana kadar aynı parçaları ve takım görsellerini kullanıyor. Eski Krita parçaları prefab tarafından kullanılmıyor.

Tüm seviyelerde pivot kökten (0, 0.48, 0), namlu ağzı pivotun altında (0.376, −0.004, 0). Gerçek spawn ve yörünge aynı Muzzle’ı kullanıyor. Lv2/Lv3 de Lv1’in onaylı çıkış ankrajına geçti. Önceki placeholder ağız konumlarına göre yakın mesafe temas noktası değişebilir. Hasar, hız, HP, cooldown, çarpışma, patlama yarıçapı, yükseltme maliyeti, territory ve ağ yetkisi mevcut kaynaklarından okunuyor.

PS-R2 mermi PNG’si 1006×515 px. Alfa ≥128 bölgesinin yüksekliği 509 px. Lv1 için 509 / 400 × 0.14 = **0.17815 birim** görünür çap. Full Rect yüksekliği 0.18025. Mevcut Lv2 ve Lv3 kök ölçekleri .18 ve .22 ile aynı görünür ölçüm .22905 ve .27995 birim. Renderer ölçeği 1, CircleCast yarıçapları sırasıyla .07, .09 ve .11. Baş gövde yönü ve mermi sprite yönü +X. Uçuş sırasında sprite hareket vektörünü izliyor ve mevcut kalkan geçişi seviye çarpanını uyguluyor.

## Doğrulama

Unity derlemesi ve altı odaklı PlayMode testi geçti (6/6, atlanan yok). İlk koşuda pirinç çark referansı eski sprite’ı gösterdi. Paylaşılan Photoshop çark ve taşıyıcı bağlantıları düzeltildi, prefab GUID referansları yeniden kontrol edildi.

MainMenu → Local PvP → Level_01 akışında iki takımın kule alımı, zemine kurulum, inşa, nişan alma, Lv1 → Lv2 → Lv3 yükseltme ve her seviyede gerçek atışı doğrulandı. Ayrı testler 360 tam dereceyi, namlu/spawn eşleşmesini, kalkan geçişini, takım renkli replica sunumunu ve mevcut hız sınırlarını kapsadı. İki bilgisayarlı Steam oynanışı bu koşuda çalıştırılmadı.

## Level_01 kayıtları · 1920×1080

- [İnşa](M3_1_1_Photoshop_Gameplay/01_R1_Construction_1920.png)
- [Blue ve Red komutları](M3_1_1_Photoshop_Gameplay/02_R1_Context_1920.png)
- [Lv1 yörünge](M3_1_1_Photoshop_Gameplay/03_R1_Trajectory_1920.png)
- [Lv1 iki atış](M3_1_1_Photoshop_Gameplay/04_R1_Fired_1920.png)
- [Lv2 yörünge](M3_1_1_Photoshop_Gameplay/Lv2_Trajectory_1920.png)
- [Lv2 iki atış](M3_1_1_Photoshop_Gameplay/Lv2_Fired_1920.png)
- [Lv3 yörünge](M3_1_1_Photoshop_Gameplay/Lv3_Trajectory_1920.png)
- [Lv3 iki atış](M3_1_1_Photoshop_Gameplay/Lv3_Fired_1920.png)
