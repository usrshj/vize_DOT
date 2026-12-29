# DOTfinal — 3D Action Platformer

Unity 6 / C# ile hazırlanan, fizik tabanlı hareket ve yakın dövüş içeren üç seviyeli bir 3D platform oyunu. Sahneler, animasyon controller'ı, HUD ve efekt prefab'ları ilk Unity açılışında editör kurulum aracı tarafından oluşturulur.

## Açma ve çalıştırma

1. Projeyi Unity **6000.3.15f1** ile açın. Unity Package Manager `Packages/manifest.json` içindeki Cinemachine 2.10.3 bağımlılığını çözmelidir.
2. İlk içe aktarma/derleme tamamlanınca `Assets/Scenes/MainMenu.unity` sahnesi açılır. Play'e basıp **Oyuna Başla** düğmesiyle Level1'e geçin. İlk açılışta kurulum otomatik çalışır. Gerekirse `DOTfinal > Generate Platformer Project` menüsünden yeniden üretin.
3. MainMenu, Level1, Level2 ve Level3 Build Settings'e bu sırayla eklenir. Bir bölümde skor hedefini karşılayıp üç hedefi yenince sonraki bölüm açılır.

## Kontroller

| Eylem | Kontrol |
| --- | --- |
| Hareket | WASD veya ok tuşları |
| Sprint | Sol Shift |
| Crouch | C veya Sol Ctrl |
| Zıplama | Space (yalnızca yerde) |
| Saldırı | Sol fare tuşu veya J |
| Kamera | Fareyi hareket ettir |
| İmleci serbest bırak | Esc |
| Yeniden başlat | R (Game Over/Victory ekranında) veya Restart düğmesi |
| Menüden oyuna başla | MainMenu sahnesindeki OYUNA BAŞLA düğmesi |
| Oyun içi duraklatma / ana menü | Esc, ardından OYUNA DÖN veya ANA MENÜ |

## Oyun sistemleri

- Rigidbody hareketi, kamera yönüne göre yön vektörü, sprint/crouch hızları ve `GroundCheck` ile yerde zıplama.
- Cinemachine FreeLook fare orbit kamerası.
- Normal ve crouch için ayrı 1D Blend Tree; saldırı Trigger'ı ve vuruş anında `ApplyAttackHit` çağıran Animation Event.
- `OverlapSphere` ile fiziksel hedef tarama; her saldırı penceresinde hedef başına tek hasar. Animasyon olayı 0,36 saniyede vuruşu çalıştırır; olay gelmezse 0,4 saniyedeki yedek sorgu çalışır. Oyuncu ve üç sabit hedefte güncellenen baş üstü sağlık barı.
- Her sahnede yedi veya daha fazla toplanabilir, üç hedef, zıplanabilir platformlar ve en az iki temas tehlikesi.
- Temasta koddan tetiklenen pickup ve vuruş efektleri; oyuncu yere indiğinde zeminden yukarı yükselen parçacık efekti.
- Skor, süre, hedef sayacı, süre dolunca/oyuncu ölünce Game Over, hedefler tamamlanınca Victory ve Restart.

## Akış şeması

```mermaid
flowchart TD
    A[Seviye başlat] --> B[Hareket, süreyi azalt]
    B --> C{Toplanabilir teması?}
    C -- Evet --> D[Skoru artır ve pickup efektini oynat]
    C -- Hayır --> E{Tehlikeye temas?}
    D --> E
    E -- Evet --> F[Oyuncuya hasar ver ve temas efektini oynat]
    E -- Hayır --> G{Saldırı girdisi?}
    F --> G
    G -- Evet --> H[Attack Trigger, 0.36 saniyede hedef sorgusu]
    H --> I{Animation Event çalıştı mı?}
    I -- Hayır --> J[0.4 saniyede tek yedek sorgu]
    I -- Evet --> K[Her hedefe saldırı başına bir kez hasar]
    J --> K
    G -- Hayır --> L{Oyuncu öldü veya süre bitti?}
    K --> L
    L -- Evet --> M[Game Over, Restart bekle]
    L -- Hayır --> N{Skor hedefi ve 3 hedef tamam mı?}
    N -- Hayır --> B
    N -- Evet --> O{Son seviye mi?}
    O -- Hayır --> P[1.8 saniye sonra sonraki seviyeyi yükle]
    O -- Evet --> Q[Son bölüm Victory, Restart bekle]
```

## Test planı ve hata öngörüsü

Unity Play Mode'da aşağıdaki kontrolleri her seviye için uygulayıp sonucu/Unity sürümünü teslim videosu veya test kaydına yazın. Bu depo metni test sonucu yerine geçmez.

| Kontrol | Beklenen sonuç | Hata olasılığı / çözüm |
| --- | --- | --- |
| WASD, Shift ve C | Kamera yönüne hareket; sprint hızlanır, crouch yavaşlar ve görsel crouch Blend Tree'ye geçer | Kamera/oyuncu referansı eksikse sahne üretimini yeniden çalıştırın |
| Havada Space, yerde Space | Havada zıplamaz; zeminde tek zıplama | GroundCheck yarıçapı/konumu ve zemin collider'ını kontrol edin |
| Fare orbit | Kamera oyuncu çevresinde döner | Cinemachine paketi çözülmediyse Package Manager ve `packages-lock.json` durumunu kontrol edin |
| Sol tık/J ile hedef vurma | Animasyonun temas karesinde yakın hedefin canı bir kez azalır; event yoksa tek yedek sorgu çalışır | Animator Event adı `ApplyAttackHit`; hedef maskesi, AttackOrigin ve mesafeyi kontrol edin |
| Pickup, tehlike ve yere iniş | Skor artar; tehlike oyuncu sağlığını azaltır; pickup/temas efekti ve inişte zeminden yükselen efekt görünür | Collider, Rigidbody, zemin geçişi ve efekt prefab referanslarını kontrol edin |
| Can/süre/ölüm | İki baş üstü bar güncellenir; oyuncu ölümü veya süre bitimi Game Over gösterir | GameManager UI referansları ve sahne nesnelerini kontrol edin |
| Kazanma/Restart | Skor eşiği ve üç hedef tamamlanınca ilerler; son bölüm Victory gösterir; R/düğme yeniden başlatır | Build Settings sahne sırası ve target/enemy alanlarını kontrol edin |

## Kod sorumlulukları

- `PlayerController`: giriş, Rigidbody hareket, GroundCheck, sprint/crouch/zıplama ve pickup teması.
- `PlayerCombat`: saldırı girdisi ve Animation Event ile çağrılan fiziksel vuruş sorgusu.
- `Health`, `PlayerHealth`, `HealthBar`, `EnemyTarget`, `Hazard`: sağlık, baş üstü gösterge, hedef yenilmesi ve tehlike hasarı.
- `GameManager`: skor, süre, arayüz, bölüm geçişi, Game Over/Victory ve restart.
- `FinalProjectSetup`: üç sahneyi ve Animator/efekt/material/UI asset'lerini üretir.

## Varlık ve AI beyanı

Sahne geometrisi, karakter/hedef görselleri ve parçacıklar Unity yerleşik primitive ve Particle System bileşenleriyle bu kurulum kodunda üretilir. Arayüz fontu projeyle gelen TextMesh Pro Liberation Sans'tır. Kamera paketi Unity Package Manager üzerinden Cinemachine'dir. Harici model, doku veya ses dosyası eklenmemiştir.

Bu geliştirme sırasında kod ve proje düzenlemesi için AI yardımından yararlanılmıştır. Teslimden önce öğrenci kodu gözden geçirip açıklayabilmeli, kendi Unity test sonuçlarını ve varsa akran incelemesini gerçek kayıtlarla tamamlamalıdır.

## Teslim öncesi öğrenci tarafından tamamlanacaklar

- Unity Play Mode'da test tablosunu uygulayıp gerçek sonuçları ekleyin.
- 1–3 dakikalık oynanış videosu kaydedin.
- Projeyi GitHub'a yükleyip erişilebilir depo URL'sini yönergenin istediği PDF teslim kanıtına ekleyin. Burada bir GitHub deposu veya video bağlantısı uydurulmamıştır.
- Kendi/akran çalışma kaydını ve test tarihini doldurun.
