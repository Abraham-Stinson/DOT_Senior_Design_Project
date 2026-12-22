# Boom & Balloon — M4.14-A-R1 · Muted Cartoon Pirate

İlk üç önizleme reddedildi. R1 için koy silueti, hazırlık ekranı kompozisyonu ve Campaign çevre paleti yeniden ele alındı. VIS-001 ve VIS-002 üretim kapsamı dışında. REV-004 ve REV-005 görsel kabulü açık.

| Ekran | R1 kararı |
| --- | --- |
| Main Menu | Gün batımı, iki ada derinliği, su yansımaları ve ön plan palmiyeleri ayrı vektör katmanları. Ufuktaki küçük gemi mevcut Classic Pirate sprite’ı. Sol negatif alanda Lilita One ile iki renkli Boom & Balloon tipografik logosu ve Nunito menü. Altın dolgu mevcut klavye odağını gösteriyor. |
| Battle Preparation | Kataloglar yanlara alındı ve harita merkezi açıldı. Küçük Selected sırasını dört sütunlu Choices ve odaktaki karta bağlı bilgi alanı izliyor. Blue/Red başlıklar ve mevcut kart portreleri ayırt ediliyor. Mevcut READY, cihaz, Random Building ve zorluk davranışlarına Editor görünümü uygulandı. |
| Campaign Gameplay | Yalnızca çevre sprite katmanları derecelendiriliyor. Gökyüzü, su, zemin ve bitkiler için ayrı RGB kazançları ve %76–80 doygunluk çarpanları var. Terrain görselinin mevcut kesilme maskesi kullanılmaya devam ediyor. HUD petrol mavisi ve füme mavi, metin kırık beyaz, komut vurgusu antik altın. |

MainMenu sahnesinde Play Mode’a girip **Tools → UI → Preview Boom & Balloon** seç. Önizleme Play Mode sahne kopyalarında çalışır. Koyun katmanları Canvas hiyerarşisinde, biçimleri ve paleti `CoveLayer.cs` içinde düzenlenebilir. Görsel kabulün ardından canlı uygulama değerlendirilecek.

- [Main Menu](../Art/M4_14_A_R1_UI_Composition/01_Main_Menu.png)
- [Battle Preparation](../Art/M4_14_A_R1_UI_Composition/02_Battle_Preparation.png)
- [Campaign Gameplay](../Art/M4_14_A_R1_UI_Composition/03_Campaign_Gameplay.png)

Üç kare gerçek Unity Game View’dan 1920 × 1080 kaydedildi. Ana menü klavye odağı, Blue kart odağı ve simüle gamepad ile bağımsız Red READY durumu doğrulandı. Campaign karesinde gerçek First Voyage HQ Shop ve katman bazlı çevre malzemeleri kontrol edildi. İzole Editor açılışındaki Unity Search dizinleme istisnası kayıtları engellemedi.
