# M3.4-D — Photoshop terrain artwork üretim rehberi

Her bağımsız terrain nesnesi için bir PSD ve bir Unity artwork tanımı hazırlayın. Bir PSD’den **Terrain Body**, gerekirse **Back Vegetation** ve **Front Vegetation**, ayrıca **Collision Mask** dışa aktarılır. Dairesel kesikler, fiziksel collider ve yüzey sorguları aynı canvas koordinatını kullanır.

## Canvas ve PSD

- **2048 × 1024 px** ile başlayın. Kamera yaklaşımında daha fazla çizim ayrıntısı gerekiyorsa **4096 × 2048 px** kullanın. Bu boyutlar örnektir. Ada biçimi ve ekran kapsamına göre farklı oranlar seçilebilir.
- `Guides`, `Terrain Body`, `Back Vegetation`, `Front Vegetation` ve `Collision Mask` gruplarını ayrı tutun. Guides grubunda dünya sınırlarını, sol alt orijini, zemin hattını, bina taban genişliklerini ve varsa ön/arka bitki ayrımını işaretleyin. Kılavuzlar PNG’ye girmez.
- Üç görsel dışa aktarım aynı piksel boyutuna, aynı şeffaf kenarlara ve aynı orijine sahip olmalı. **Trim** veya katman sınırlarına göre kırpma kullanmayın. Boş bir bitki katmanını hiç dışa aktarmayabilirsiniz.
- Physics ve artwork farklı piksel boyutlarında olabilir. Collision Mask aynı ada dikdörtgeninin tamamını temsil eder. Sanat ölçeğinde boşluk eklediğinizde karşılık gelen boş alanı fizik canvas’ında da saklayın.

## Dışa aktarım ve Unity importu

| Katman | Photoshop PNG | Unity import ayarı |
|---|---|---|
| Terrain Body | Kaya, toprak ve ana ada boyası. RGBA 8 bit, sRGB, şeffaf arka plan. | Default Texture, sRGB açık, Input Texture Alpha, Alpha Is Transparency açık, Bilinear, Clamp, Read/Write kapalı. |
| Back Vegetation | Ada gövdesinin arkasında kalacak çimen ve bitki örtüsü. Ortak canvas üzerine RGBA 8 bit. | Terrain Body ile aynı. |
| Front Vegetation | Tabanın bir kısmını örtecek çimen uçları ve ön bitkiler. Ortak canvas üzerine RGBA 8 bit. | Terrain Body ile aynı. |
| Collision Mask | RGBA 8 bit. Katı hücre **beyaz RGB ve alfa 255**. Boş hücre **alfa 0**. Katı kararı alfa ≥ 128. Yumuşatma, yarı saydam fırça ve renk profili dönüşümü uygulamayın. | Default Texture, sRGB kapalı, Input Texture Alpha, Alpha Is Transparency kapalı, Point, Clamp, Read/Write açık, mipmap kapalı, sıkıştırmasız. |

Bütün PNG’lerde NPOT **None** seçin ve **Max Size** değerini kaynak boyutunu koruyacak şekilde ayarlayın. Görsel örneklerde mipmap kapalı ve veri sıkıştırmasızdır. Nihai görsellerde alfa kalitesini koruyan platform sıkıştırmasını ve mipmap’i uygun gameplay kamera ölçülerinde karşılaştırın. Fiziksel PNG’de platforma özel yeniden boyutlandırma veya sıkıştırma kullanmayın. PNG’lerde arka plan, deniz ve başka adalar ayrı kalmalı.

## Unity’de bağlama ve ölçü

1. **Create > Pirate Game > Terrain Artwork** ile bir tanım oluşturun. Terrain Body, Collision Mask, varsa bitki katmanları ve ortak artwork materyalini atayın. Üretime başlangıç için `DiagnosticArtwork.mat` dosyasındaki **PirateGame/Terrain Artwork** shader’ı kullanılabilir.
2. Tanımı sahnedeki **DestructibleTerrain > Artwork** alanına bağlayın. Her arazi örneğine benzersiz pozitif **Terrain Id** verin. Aynı tanım birden fazla nesneye bağlandığında her örnek ayrı fizik ve görsel maske alır.
3. Terrain GameObject’in dünya konumu, ortak canvas’ın **sol alt (0,0)** orijinidir. Dünya rotasyonu **0°**, ölçek **(1,1,1)** olmalı. Ortak sınırları değiştirmek için Collision Mask ölçülerini ve PPU’yu düzenleyin. Artwork katmanları bu sınırların tamamına yerleşir. Kalibrasyon sırasında SpriteRenderer flip, negatif ölçek veya ayrı katman pivotu kullanmayın.
4. **Show Artwork Alignment** seçeneğini açıp Scene View’da terrain’i seçin. Turuncu çerçeve dünya sınırıdır. Camgöbeği çizgiler fiziksel hücre dış hattını gösterir. Edit Mode’da import edilen maske, Play Mode’da güncel runtime maske çizilir.

Dünya genişliği **collision genişliği / collision PPU**, yükseklik **collision yüksekliği / collision PPU**. Örneğin Level_01, **800 × 352 @ 64 PPU** ile **12,5 × 5,5** Unity birimidir. **2048 × 1024** görsel aynı dikdörtgene yerleşir. **192 × 96 @ 48 PPU** bağımsız ada ise **4 × 2** birimdir. Canvas oranı ve dünya oranı farklıysa görsel her eksende kendi ölçüsüyle hizalanır. Çizimde dairesel veya kare nesneleri korumak için mümkünse canvas’ı hedef dünya oranına yakın seçin.

Unity UV ve fizik hücreleri yukarı doğru artar. Photoshop’ta üstten sayılan bir PNG satırının fizik karşılığı **yükseklik − 1 − satır**. PNG’yi elle ters çevirmeyin. Unity importu ve runtime UV yerleşimi bunu karşılar.

## Harita kontrolü

- Her adayı ayrı tanımlayın. Bir fiziksel ada sonradan kesilerek ayrılabilir ve mevcut bileşen kuralları uygulanır. Baştan bağımsız adalar ayrı origin ve terrain kimliği alır.
- Bina adaylarını gerçek gameplay ölçeğinde deneyin. Cannon ve Shield tabanı **0,60**, Mining Camp tabanı **0,80**, Gold Deposit tabanı **0,38** Unity birimidir. Cannon ve Shield için **40°**, Mining Camp için **35°**, cevher için **60°** azami oturma eğimi başlangıç değerleridir. Uçurum ve dar çıkıntılarda kesintisiz taban desteği önemlidir.
- Çimen, sarmaşık ve dekorasyonun dışa taşmasını görsel PNG’lerde bırakın. Collision Mask’e yalnızca destek veren kaya ve toprak yüzeyini işleyin. Maden yatakları ve başlangıç yapıları için gerçek temas çizgisini kılavuzda gösterin.
- Campaign adalarında seviye hedeflerine göre asimetri kullanılabilir. Competitive üretimde fiziksel silüet, ore dağılımı, başlangıç yüksekliği ve ulaşılabilir taban alanlarını iki taraf için aynalayın. Kaplama rengi ve dekorasyon fiziksel adaleti değiştirmez.
- Mevcut maskede kesik içine düşen bitki pikselleri kırpılır. Kök bağlantısı, uzakta kalan sahipsiz dekorasyon ve nihai foreground sorting sonraki aşamaların verisidir. Bu aşamada bitki PNG’lerini ayrı tutun.
