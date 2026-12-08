# M3.4-A — Dynamic Surface Solver

Level_01 test sahnesindeki yerleştirme ve iniş kodu, taban aralığında en yüksek katı satırı ortak `TerrainLandingUtility.TryFindFloor` üzerinden buluyordu. Bu sonuç tek başına eğim, sürekli destek genişliği ve boşta kalan taban oranını açıklamıyordu. Önceki M3.4 raporunda, tabanın en yüksek hücreye oturması ile görünür bina kaidesinin eğim üzerinde temas edememesi arasındaki fark belgelenmişti. Yeni solver M3.4-B için gerekli ölçüleri sağlıyor. Mevcut yerleştirme, inşa, destek ve düşüş çağrıları kendi karar akışlarını kullanıyor. [M3.4 teknik raporu](M3_4_Terrain_Environment_Foundation.md) · [M3.4-R1 raporu](M3_4_R1_Terrain_Visual_Revision.md)

## Sorgu sözleşmesi

| API | Davranış |
|---|---|
| `SurfaceQuery(origin, footWidth, maxDrop[, sampling])` | Dünya koordinatında taban merkezini, yatay genişliği ve aşağı yönlü arama mesafesini alır. `footWidth = 0` tek nokta sorgusudur. |
| `DynamicSurfaceSolver.FindBelow(terrain, query)` | Güncel fiziksel maskede üstü açık ilk yüzeyi arar. Birden fazla terrain için liste overload’u en yüksek teması seçer. Eşit yükseklikte küçük `TerrainId` önceliklidir. |
| `FindBelow(terrain, query, samples, out written)` | İsteğe bağlı `Span<SurfaceSample>` içine sorgu ışınlarını ve destekleyen, yalnızca eğime katılan, kopuk, farklı parçaya ait veya boş örneklerin durumunu yazar. |
| `SurfaceResult` | `Found`, `NoSurface`, `TerrainUnavailable` veya `InvalidQuery` durumu. Temas bulunduğunda dünya noktası, maske hücresi, yukarı bakan normal, sağa bakan teğet, işaretli Z eğimi, destek aralığı ve oranı ile terrain kimliği, parça kimliği ve revizyonu hazırdır. |
| `MeetsLimits(maxSlopeDegrees, minSupportedFraction)` | Çağıranın eğim ve destek eşiklerini uygular. Güvenilir eğim için en az üç farklı maske sütunundan uygun örnek gerekir. Tek nokta ve çok dar platform sorguları bu güven koşulunu sağlamadan gerçek temas döndürebilir. |
| `current.IsContinuationOf(previous)` | Aynı terrain üzerinde aynı revizyondaki parça kimliğini, birbirini takip eden revizyonlarda mevcut `TerrainTopology.ResolveContinuation` ile önceki temas hücresinin devamını değerlendirir. Bu sorguyu revizyon değişiminde kullanın. Önceki hücre silinmişse mevcut topoloji yardımcısı en yakın kalan hücreyi arar. |

## Örnekleme, destek ve eşzamanlama

- `TerrainMask` ve collider’ın paylaştığı 800 × 352 hücre, 64 px/birim ızgarası kullanılır. `TerrainLandingUtility` ile dünya-sütun sınır dönüşümü ortaktır. Her sütunda güncel maskenin yukarı bakan, açık hücre yüzü aranır. En yüksek temas, eşitlikte taban merkezine yakınlığı ve sütun sırası ile seçilir.
- Varsayılan **7** örnek taban boyunca eşit aralıklı dağıtılır. Sadece aynı bileşene ait, yerel olarak birbirine temas eden yüzeylerdeki noktalar eğime girer. Çiftler arasındaki eğimlerin medyanı, tek piksellik çıkıntının açı üzerindeki etkisini azaltır. Boş sütun, yerel kopukluk veya büyük yükseklik adımı örnek aralığını keser.
- Eğim örnekleri daha aşağıdaki yüzeyi de kapsayabilir. Taban desteği, gerçek temas yüksekliğinin altındaki ayrı destek bandında ölçülür. `SupportWidth` en geniş kesintisiz yatay destek aralığıdır. `SupportedFraction` destek bandındaki aralıkların toplam yatay izdüşümünün taban genişliğine oranıdır. Tek nokta temasında genişlik 0, oran 1’dir.
- Sorguda allocation gerektirmeyen sabit örnek sınırı ve yerel sütun tamponu kullanılır. Maske veya collider kopyası tutulmaz. Kesik, parça ayrılması ve Replay sonrasında çağrı o andaki maskeyi ve revizyonu okur. Parça kimliği revizyona bağlıdır. Yeni sahne veya birden çok revizyon atlayan eski sonuç için devamlılık kurulmaz.
- `TerrainSync` mevcut sıralı kesimleri ve host otoritesini taşır. Solver okuma yapar ve ağ mesajı üretmez. Çimen, dekorasyon ve görsel destek sprite’ları örneklemeye girmez.

## Inspector ve M3.4-B

Play Mode sırasında ayrı bir GameObject’e `Pirate Game > Debug > Terrain Surface Probe` ekleyin. Terrain referansını atayın ve `Show In Scene View` seçeneğini açın. Probe’un konumu sorgu başlangıcıdır. Inspector’dan taban genişliği, maksimum düşüş, örnek sayısı **3–21**, destek derinliği **0,10**, eğim örnekleme derinliği **1,00** ve bitişik sütunlar arasındaki azami adım **0,12** ayarlanabilir. Ölçüler dünya birimindedir. Scene View gizmos çizimi örnekleri, destek genişliğini, normali, teğeti, açıyı ve kimlikleri gösterir.

M3.4-B, yerleştirme ve zemin desteği için taban genişliğiyle `FindBelow` çağırabilir. Yüzeye hizalama için `Contact`, `Normal` ve `SlopeDegrees`, yerleştirme eşiği için `MeetsLimits`, kesim sonrası iniş için `IsContinuationOf` kullanılabilir. Mevcut solver düşey yaklaşım ve yatay taban izdüşümü içindir. Taban döndürüldüğünde destek eşiği ve görsel hizalama M3.4-B’de belirlenecek.

## Doğrulama

Unity **6000.3.26f1** derlemesi başarılı. İlk odaklı PlayMode koşusu **17/17** geçti. Açık krater ve ayrık parça testlerine ek olarak mevcut yerleştirme, eğimli bina desteği, düşme ve ayrık parçaya iniş kontrolleri geçti. Yerel olarak kopuk ancak uzakta birbirine bağlı yüzeylere yönelik ek kontrolün ardından solver ve doğrudan bağlı Level_01 testleri **14/14** geçti.

Kapsam düz zemin, her iki yönde eğim, piksel çıkıntısı, dar platform, dik adım, yuvarlak tepe, krater, kısmi destek, ayrı terrain nesneleri ve parçaları, tekrarlanan kesik, boş sorgu, collider ile temas eşleşmesi ve gerçek Replay sıfırlamasını içeriyor. Üç tanılama görseli, Level_01 Local PvP’nin **1920 × 1080** Unity kamera çıktısı üzerine aynı sorguların örnek ve sonuç verileri işlenerek hazırlandı.

- [Düz zemin ve iki eğim](M3_4_A_Surface_Debug/01_Flat_And_Slopes.png)
- [Kesim sonrası krater yüzeyi](M3_4_A_Surface_Debug/02_Crater.png)
- [Ayrı parçalar ve boşluk](M3_4_A_Surface_Debug/03_Separated_Components.png)

İki bilgisayarlı Steam kabulü mevcut QA kaydında bekliyor. [Bekleyen Steam kabulü](../QA/PendingMultiplayerAcceptance.md)
