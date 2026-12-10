# M3.5-C-R3 — Water Death Rule

10 Aralık 2026 · Campaign_01 nihai manuel kabulü geçti. [Kapanış kaydı](M3_5_C_Campaign_01_Final_Acceptance.md)

Unity 6000.3.26f1 · Campaign_01

## Uygulama

`Environment/Sea` üzerindeki `SeaLevel`, deniz yüksekliğini kendi dünya Y konumundan okur. Campaign_01’de bu değer **−3,4**. `Surface`, `UnderwaterOverlay` ve `UnderwaterDecoration` aynı kökte hizalıdır. Harita için yükseklik değişimi ortak kökten yapılır. Deniz bileşeni bulunmayan sahneler mevcut iniş ve dünya sınırı kurallarıyla çalışır.

| Prefab | WaterDeathPoint yerel XYZ | Düz zeminde fiziksel tabandan eşiğe mesafe |
|---|---|---:|
| Cannon Tower | (0; −0,3775; 0) | 0,0725 |
| Shield Tower | (0; −0,3675; 0) | 0,0825 |
| Mining Camp | (0; −0,2425; 0) | 0,0575 |

Noktalar, mevcut sprite’lardaki metal temel veya alt ahşap platformun üst çizgisine yerleştirildi. Prefab içindeki bağımsız Transform, Inspector’dan taşınabilir. Scene View gizmosu camgöbeği daire ve çizgiyle noktayı gösterir. Eğimli yapılarda dünya uzayındaki nokta kullanılır.

**Düşüş.** Mevcut düşüş adımı WaterDeathPoint su çizgisine geldiğinde tam o poza kadar ilerler. O adımdaki kuru terrain temasları önce değerlendirilir. Deniz seviyesindeki ve altındaki temaslar iniş veya destek adayı olmaz. Geçerli bağlı yüzeye oturma, kuru bağımsız parçaya inişte yıkım ve terminal dünya sınırı mevcut akışta kalır.

**Yerleşim.** Kara düğümleri hem taban pozuna hem fiziksel destek hücresine göre filtrelenir. Su seviyesinde veya altında işaret, önizleme pozu ve yakalama adayı oluşmaz. Mining Camp ayrıca cevherin kendi dünya konumunu kontrol eder. Son onay düğümleri yeniden üretir ve aynı kontrolü uygular. Hava düğümleri mevcut kurallarla çalışır.

**Destruction ve ağ.** Host mevcut `BuildingSupport` yetki kapısından geçer ve `BuildingActor.TryDestroy(WaterDeath)` çağırır. Tekil terminal snapshot, occupancy ve etkileşim temizliği ile kamp sahipliğinin bırakılması mevcut yoldan ilerler. `WaterDeath` mevcut reason alanına eklenir. Yeni mesaj veya protokol sürümü gerekmedi. Çalışma ağacında ayrı bir bina patlama efekti bulunmadığından, host ve replica terminal pozda mevcut `CannonProjectile` patlama görselini WaterDeathPoint’te oynatır. Bu görsel örnek uçuş, çarpışma veya hasar üretmez.

**Dosyalar.** `Campaign_01.unity`, `CannonTower.prefab`, `ShieldTower.prefab`, `MiningCamp.prefab`, `SeaLevel.cs`, `WaterDeathPoint.cs`, `BuildingSupport.cs`, `BuildingPlacementController.cs`, `BuildingActor.cs`, `BuildingDestruction.cs`, `CannonProjectile.cs` ve üç odaklı PlayMode test dosyası.

## Doğrulama

Unity derlemesi başarılı. **12 odaklı PlayMode vakasının tamamı geçti.** İlk koşuda 11 vaka geçti. Yerleşim testi deniz seviyesini eski konumuna aldıktan sonra düğüm yenilemesini beklemeden HUD kontrolüne geçti. Test yenilemeyi bekleyecek şekilde düzeltildi ve tekrar 1/1 geçti. [İlk koşu](../../.utmp/M35CR3_PlayMode.xml) · [Yerleşim tekrarı](../../.utmp/M35CR3_Placement.xml)

- Üç yapı için taban suya girdiğinde bina aktif kaldı. WaterDeathPoint **Y = −3,4** olduğunda bir yıkım ve bir patlama oluştu. Kesikten sonra altta sağlam su altı terrain’i vardı. Mining Camp’in gelir katkısı bitti ve cevher su altında yeniden yerleşti.
- Kuru aynı parçada iniş ve tekrar inşa, bağımsız kuru adaya inişte yıkım, su altı Cannon kesiti ve Level_01’de mevcut dünya sınırı doğrulandı. Su çizgisindeki kara düğümü, hareket sonrası önizleme ve final onaydan elendi. Su altı cevher düğümü elendi. Aynı yükseklikteki hava adayı, gemi ve Air Tender akışları çalıştı.
- Ayrı yerel FishNet istemcisi, mevcut `BuildingSnapshot` üzerinden `WaterDeath` nedenini aldı. Replica önceki terrain sırasındayken yıkımı sunmadı. İlgili sıra gelince tek yıkım sundu. Campaign_01 oynanış koşuları offline yapıldı, ağ testi yerel mesaj aktarımı ve replica sıralamasını kapsıyor.

## Manuel kabul

1. MainMenu’dan Campaign_01 açıp bir Cannon Tower kurun. Altını, kalan terrain tabanı su seviyesinin altında olacak şekilde kesin. Taban suya ilk değdiğinde bina düşmeye devam etmeli. Prefabın WaterDeathPoint’i çizgiye gelince tek patlama görünmeli.
2. Shield Tower ve Mining Camp ile tekrarlayın. Kamp yok olunca gelir katkısının bittiğini ve cevherin kendi fizik davranışını sürdürdüğünü kontrol edin.
3. Geçerli kuru krater yüzeyinde kurulum ve aynı bağlı yüzeye iniş deneyin. Su altındaki destek ve cevher için düğüm görünmemeli. Balonların yerleşimi ve gemiyle Air Tender kontrolleri çalışmalı.
