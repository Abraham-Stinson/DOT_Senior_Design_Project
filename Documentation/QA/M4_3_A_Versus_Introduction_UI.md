# M4.3-A — Versus Introduction UI

[BattleIntroduction](../../Assets/UI/Components/BattleIntroduction.prefab) mevcut bir Canvas’ın altında konumlandırılabilen, yalnızca sunum bileşenleri içeren bir prefab. `BackgroundDimmer` Canvas’ın tamamına esniyor. `VersusScreen`, mevcut `ReferenceFrame` ile 1920 × 1080 kompozisyonu orantılı ölçekliyor. Grafiklerin raycast hedefi kapalı.

## Hiyerarşi

```text
BattleIntroduction
  BackgroundDimmer
  VersusScreen
    PlayerGroup
      PlayerVisual
        ClassicPirateShip
      PlayerName
    VersusText
    EnemyGroup
      EnemyVisual
        ClassicPirateShip
      EnemyName
```

`PlayerGroup` ve `EnemyGroup` bağımsız RectTransform’lar. Grup hareketi gemiyi ve etiketi birlikte taşır. `PlayerVisual` ve `EnemyVisual` içindeki temsil daha sonra değiştirilebilir.

## Yerleşim ve mevcut assetler

| Öğe | 1920 × 1080 referansta sol üst orijinli merkez | Ölçü |
| --- | --- | --- |
| Mavi Classic Pirate | (480, 500) | 440 × 325,25 px |
| VS | (960, 500) | Pirata One Regular TMP, 150 |
| Kırmızı Classic Pirate | (1440, 500) | 440 × 325,25 px |
| Blue Fleet ve Red Fleet | (480, 740) ve (1440, 740) | Nunito ExtraBold TMP, 40 |

`ClassicPirateShip_Blue_Composite.png` ve `ClassicPirateShip_Red_Composite.png` mevcut oyun sanatından doğrudan Sprite olarak kullanıldı. Kaynaklar sola bakıyor. Mavi tarafta yalnız görüntü alt nesnesi X ekseninde aynalandı. İki geminin en boy oranı ve görsel boyutu eşit.

Design System kaynak paleti lacivert `#1E4056`, altın `#F4CA70`, krem `#FFF4DE` ve koyu lacivert `#19384C`. Versus yazıları krem. `BackgroundDimmer` Image rengi koyu lacivert ve alpha değeri **0,60**. Karartma Inspector’daki Image Color üzerinden ayarlanabilir.

## Önizleme ve entegrasyon

Önizleme, doğrulama projesinde gerçek MainMenu → Campaign hazırlık → diyalog → Campaign_01 akışını kullanır. Geçici test Canvas’ı Versus prefabını canlı sahnenin üzerinde gösterir. Yakalama süresince HUD görseli gizlenir ve test sonunda geri yüklenir. Karşılaştırma Game View’u üç gerçek ekran yakalamasını bir araya getirir.

Ürün akışı mevcut hazırlık, diyalog ve gameplay sırasını kullanıyor. Prefabın giriş animasyonu, ekran geçişi ve gameplay başlangıcına bağlanması M4.3-D/E kapsamındaki işler. [Güncel yol haritası](../Development_Roadmap.md)

## Görsel doğrulama

Unity 6000.3.26f1’de odaklı gerçek sahne PlayMode koşusu **1/1** geçti. 1280 × 720, 1920 × 1080 ve 2560 × 1440 Game View’da karartma tüm ekranı kapladı. Gemi merkezleri, isim hizaları, simetri, TMP fontları ve yazı taşması denetlendi. Önizlemede terrain, deniz ve sahne gemileri okunabilir kaldı. Dünya içi bölge sınırları, filikalar ve sağlık göstergesi karartılmış arka planda sahnenin parçası olarak görünüyor.

Son koşuda C# derleme hatası ve beklenmeyen exception görülmedi. Steam kapalı uyarısı yerel önizlemeyi etkilemedi. Karşılaştırma yakalamaları Unity’de sRGB olarak yeniden örneklendi. [Versus Game View](../Art/M4_3_A_Versus_Introduction/01_Versus_Introduction.png) · [Main Menu, Campaign ve Versus karşılaştırması](../Art/M4_3_A_Versus_Introduction/02_MainMenu_Campaign_Versus_Style_Comparison.png)
