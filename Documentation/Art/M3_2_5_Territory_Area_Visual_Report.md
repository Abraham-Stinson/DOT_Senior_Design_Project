# M3.2.5 — Hâkimiyet alanı görseli

Level_01’de mavi-cyan ve kırmızı-pembe iki takım alanı, %22 opaklıklı dolgu, ince parlak kontur ve hafif dış parıltıyla güncellendi. Renkler, dolgu opaklığı, kontur kalınlığı ve opaklığı ile parıltı genişliği ve opaklığı, `TerritoryGridView` bileşeninin **Territory Appearance** bölümünden ayarlanabiliyor.

`TerritoryUnionMask` takımın kaynaklarını önce tek maskede birleştiriyor, sonra konturu dış sınır boyunca hesaplıyor. Aynı takımın ortak alanı tek dolgu olarak kalıyor. Karşı takımların yarı saydam maskeleri ortak alanda karışıyor. Mevcut çizim sırası korunuyor. Maskeler kamera arka planının önünde, deniz ve arazinin arkasında. Kaynakların konumu ve yarıçapı mevcut `TerritorySource` değerlerinden geliyor. Yalnızca değişen takımın maskesi yeniden hesaplanıyor ve mevcut tamponlar tekrar kullanılıyor. Gameplay yarıçapları, contested kontrolü, yerleştirme, collider ve ağ kodu değişmedi.

## Doğrulama

Unity 6000.3.26f1 derlemesi başarılı. Dört odaklı PlayMode testi geçti. İlk koşuda yeni çakışma testindeki gemi referansı yanlış bileşen konumuna bakıyordu. Referans düzeltildikten sonra iki takımın alanlarını buluşturmak için ikişer ek balon yerleştirildi ve hedefli koşu geçti.

- **MainMenu → Local PvP → Level_01** akışında tekil gemi alanları, balon inşası sırasında büyüme, aynı takım birleşiminde sabit dolgu ve iki takımın contested bölgesi doğrulandı. Contested noktada iki takımın da yerleştirme izni reddedildi.
- İki oyuncunun satın alma ve yerleştirme yolları, düğüm vurguları ve geçersiz X göstergesi odaklı PlayMode testlerinde geçti. Oyunun kendi görüntüsü 1920×1080 çekildi.
- Merkezde gerçek satın alma ile kurulan Cannon Tower, kontrollü arazi kesisi sonrasında düşerken alanı taşıdı. Bağlantılı araziye indiğinde maske yeni konumdaydı. Kontrollü ölümden sonra maske temizlendi.
- Bu koşuda Campaign, Battle vs AI ve uzak Steam oturumları oynanmadı. İki bilgisayarlı Steam kabulü **Pending**.

[Ekran görüntüleri](M3_2_5_Territory_Gameplay/)
