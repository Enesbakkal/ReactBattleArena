# Sayfa modeli — 14 Ekim 2026 (19 Ekim güncellendi)

## Yazım kuralları (chat ve md)

Türkçe yaz. Cümleler birbirine bağlansın. Neden ve sonuç aynı yerde dursun. İngilizce cümle kalıbı kullanma. Kopuk kısa cümle yığını yazma.

Terim kendi adıyla kalsın. Takma ad kullanma. “Cetvel”, “fiş”, “çanta”, “kâğıt” gibi uydurma ad yok. Benzetme ancak kodu gösterdikten sonra olur ve her cümlede asıl ad durur.

“Bunu zaten biliyorsun” diye kısaltma. Tablo kurup karşılaştırmayı orada bırakma. Düz yazı ile anlat.

React parçasında ASP.NET veya `HttpClient` karşılığını söyle. Backend parçasında bu kodu hangi çağrının tetiklediğini söyle.

Kullanıcı mekanizmayı zaten doğru söylediyse yeniden uzun anlatma. Doğru olduğunu söyle ve hangi koda denk geldiğini göster.

Bir paragraf bir fikir. Birkaç cümle yeter. Sonra kod veya yeni paragraf. Anlatımı kısa diye kesme. Roman da yazma.

Liste yalnız gerçek listedir: dosya adı, komut, bu parçanın yazılacağı sıralı adımlar.

Öğrenim notu yazılacaksa: önce gerçek kod bloğu (`başlangıç:bitiş:dosya`), sonra açıklama. Kod görünmeden soyut anlatıma girme. Detay: `.cursor/rules/ogrenim-yazim.mdc`.

Plan / karar metinleri `CHECKPOINT.md` ve `CursorMarkdowns/` altında güncellenir. Eski `REACT-OGRENIM.md` arşiv; satır silinmez.

Kod VS Code’da yazılır. Cursor yönlendirir; kullanıcı “yaz / uygula” demeden implement etme. WinForms örneği yok.

---


Giriş yapılmış sayfalar Light Blue kabuktadır. Kabuk `AppLayout` içindedir. Sol menü ve üst çubuk `web/src/shell` altındadır. Giriş ve kayıt kabuğun dışında, mor palette kalır. Menü beş modülü taşır: dashboard, karakter, takım, kullanıcı, arena. Girişten sonra varsayılan adres Dashboard’dur. E-ticaret 29 Aralık 2026’da bu 6 adımlık yoldan çıktı. Canlı özet: `CHECKPOINT.md` bölüm 1–2.

## Karakterler

Katalog paylaşılan listedir. Giriş yapmış herkes aynı karakterleri görür. `Universe` eserin dünyasıdır. `CountryCode` eserin çıktığı ülkedir; `Latitude` / `Longitude` harita pin’idir. Üçü boş bırakılabilir; boş pin haritada çizilmez. `Karakter ekle` katalog kartını doğurur. Takıma üye yazmak bu modülün işi değildir.

Liste `GET /api/characters` ile dolar. İlk dilim `page` ve `pageSize` ile gelir. Arama aynı çağrıya metin ekler. ASP.NET liste action’ı query’yi okur. `HttpClient` yine `GET` atar.

- `/characters` liste ve arama
- `/characters/new` kataloga kart yazma
- `/characters/:id` detay
- `/characters/:id/edit` düzenleme

```mermaid
flowchart TD
  liste[Karakterler]
  yeni[KarakterEkle]
  detay[KarakterDetay]
  duzenle[KarakterDuzenle]
  liste -->|"Karakter ekle"| yeni
  liste -->|"karta tikla"| detay
  detay -->|"Duzenle"| duzenle
```

## Takımlar

Bir kullanıcının birden fazla takımı olur. Takımlarım yalnız onun satırlarını alta doğru dizer. Her takım yatay bir satırdır. Satırda sabit 5 yer vardır. Bütün takımlar aynı sayıya uyar. Dövüşe girmek için 5 yer de dolu olmalıdır.

Yeni takım boş satır olarak doğar ve aynı sayfada silinir. Her satırın adı ayrı bir alandan yazılır. O alana basmak düzenlemeye götürmez. Satırın geri kalanına basmak düzenlemeyi açar. Satır boş da olsa dolu da olsa aynı kapı çalışır. Ad alanı takım satırını günceller. Satıra tıklamak adres değiştirir. Düzenleme sayfası kendi `GET` isteğini atar.

Düzenlemede üstte takımın yerleri durur. Altta karakter aranır. Arama katalog listesiyle aynı `GET` çağrısıdır. Bu sayfada katalog oluşturma yoktur. Karakter sürüklenince bir yere girer veya takımdan çıkar. Ekle butonu da aynı üyeliği yazar. Üyelik, takım kimliği ile karakter kimliğini bir satıra kaydeder. Çıkarma o satırı siler. Sınır dolunca yeni karakter girmez.

```mermaid
flowchart TD
  takimlar[Takimlarim]
  edit[TakimDuzenleme]
  katalog[KarakterListesi]
  takimlar -->|"ad alani satiri gunceller"| takimlar
  takimlar -->|"satirin geri kalani"| edit
  edit -->|"arama ayni listeyi okur"| katalog
```

## Kullanıcı

User modülü Light Blue şablonundaki ekranlardır. Giriş ve kayıt bu modüle girmez. Menüde Users tabloyu açar. User Management altında My Profile, Edit Profile ve Change Password durur.

User Management bir tablodur. Kolonlar avatar, ad, soyad, telefon, e-posta, rol, disabled ve aksiyonlardır. Aksiyonlar View, Edit ve Delete’tir. Tabloda arama ve sayfa boyutu vardır. Liste `GET /api/users` ile dolar. View tek kaydı `GET /api/users/{id}` ile salt okunur açar. Delete `DELETE /api/users/{id}` olur ve `users.delete` iznine bakar.

Edit Profile ad, soyad, telefon, e-posta ve avatar yazar. Save, Reset ve Cancel durur. Aynı form hem tablodan açılan düzenlemede hem kişinin kendi profilinde kullanılır. Change Password mevcut parolayı, yeni parolayı ve tekrarını alır.

My Profile iki parçadır. Solda kapak, avatar, ad ve iletişim durur. Sağda Activities kolonu durur. Yazı, yorum ve Post kutusu o kolondadır.

```mermaid
flowchart TD
  tablo[UserManagement]
  view[ViewUser]
  edit[EditProfile]
  profil[MyProfile]
  sifre[ChangePassword]
  tablo -->|"View"| view
  tablo -->|"Edit"| edit
  profil --> edit
  profil --> sifre
```

## Arena

Savaş sayfası kullanıcının takımını seçtirir ve dövüşü başlatır. Kapı sade kalır. Sayfa açılınca takım listesi okunur. Bu okuma Takımlarım’ın listesiyle aynıdır. Başlatma `POST /api/battles` ile `{ teamId }` gider. Rakibi sunucu seçer. Hesap ve sonuç aynı cevapta döner. Canlı Fight ekranı iki takım satırı ve kaydırılan Steps tablosudur. Sayfa modelindeki aralıklı oynatma henüz yazılmadı. Ayrı oyun sayfası açılmaz. Formül, puan ve WebSocket kararı `CHECKPOINT.md` bölüm 2’dedir.

Savaş geçmişi, kullanıcının başlattığı veya rakip olduğu bitmiş dövüşleri grid’de gösterir. İlk dilim çizilir. Listenin sonu görünürse sonraki dilim gelir. Her dilim `page` ve `pageSize` ile bir `GET` olur. ASP.NET bunu `Skip` ve `Take` ile okur. Karta basınca `GET /api/battles/{id}` olay listesini getirir.

En güzel dövüşler `/arena/highlights` rotasındadır. Liste `IsHighlighted` işaretli dövüşleri okur. İşareti kim koyacağı sonraki iştir.

- `/arena` — takım seç, başlat, oynat
- `/arena/history` — kişisel geçmiş
- `/arena/highlights` — seçilmiş dövüşler
- `/arena/battles/:id` — kayıtlı olay listesi

```mermaid
flowchart TD
  savas[SavasSayfasi]
  gecmis[SavasGecmisi]
  guzel[EnGuzelDovusler]
  takimlar[TakimListesi]
  kayit[DovusKaydi]
  savas -->|"takimini sec ve baslat"| savas
  savas -->|"listeyi okur"| takimlar
  gecmis -->|"kaydirinca sonraki dilim"| gecmis
  gecmis -->|"karta tikla"| kayit
  guzel -->|"karta tikla"| kayit
```

## Dashboard

Dashboard Light Blue yerleşimindedir. Üstte özet şeritler, ortada büyük panel, yanında istatistik, altta chart kutuları ve listeler durur. Chart bileşeni bir kez yazılır. Dashboard ve karakter detayı onu kendi sayılarıyla çağırır. SPA’da bileşen import edilir. ASP.NET’te her sayfa kendi `GET` query’sine gider.

Sayılar şablondan kopya yazı olmaz. İki kaynaktan gelir. Birinci kaynak dövüş ve katalog satırlarıdır: kazanma, puan, nadirlik, son dövüşler `GroupBy`, `Count` ve `Sum` ile okunur. İkinci kaynak karakter satırındaki `CountryCode` / `Latitude` / `Longitude` alanlarıdır. Borsa, e-posta ve takvim kopyalanmaz. Yerlerine arena özeti, karakter dağılımı, puan şeridi ve son dövüş listesi konur.

Dashboard ekranı dövüş tablosundan sonra yapılır. Metne 19 Ekim’de girdi. Rota `/` (giriş sonrası varsayılan). 25 Aralık 2026’da ilk dilim yazıldı: dünya haritası ve karakter pin’leri. Diğer widget’lar sonra.

```mermaid
flowchart TD
  dash[Dashboard]
  arena[Arena]
  karakter[KarakterDetay]
  dash -->|"ozet ve chart"| dash
  dash -->|"son dovus"| arena
  karakter -->|"ayni chart bileseni"| karakter
```

## E-ticaret — bu 6 adımdan çıktı (29 Aralık 2026)

E-ticaret artık bu ürün yolunun sıradaki adımı değildir. Sonra ayrı modül olabilir; Angular veya MAUI de seçilebilir. Aşağıdaki dört ekran eski taslaktır, bu sırayı kilitlemez.

E-ticaret dashboard ve savaş tablosundan sonra yapılırdı. Dört ekran şablondaki yerleşimle durur. Vitrin ürünleri listeler. Puanla veya parayla satın alma bu sıranın ardından gelir. Add to Bag şablonda durur ve bu sırada sepete satır yazmaz.

Product Management yöneticinin tablosudur. Kolonlar kimlik, resim, başlık, alt başlık, fiyat ve yıldızdır. Create Product forma gider. Edit aynı formu doldurur. Delete satırı siler. Arama ve sayfa boyutu vardır. Liste `GET /api/products` ile dolar.

Product Detail, Edit product formudur. Resim, başlık, alt başlık, fiyat, indirim, iki açıklama, kod, hashtag, teknoloji ve yıldız buraya yazılır. Save `PUT /api/products/{id}` atar. Delete `DELETE` atar. Back tabloya döner. Resim, karakterdeki `ImageUrl` gibi bir adrestir.

Products Grid herkesin gezdiği vitrindir. Kartta resim, başlık, alt başlık, fiyat ve yıldız durur. Tip, marka, beden, renk, aralık ve sıralama aynı `GET` çağrısına query olarak gider. Karta basınca Product Page açılır. Grid satır yazmaz.

Product Page tek ürünü büyük resim, fiyat, açıklama, kod ve teknoloji ile gösterir. Altta benzer ürünler listeden gelir. Sayfa `GET /api/products/{id}` ile okunur. Beden, adet ve Add to Bag şablondaki yerindedir.

```mermaid
flowchart TD
  yonetim[ProductManagement]
  form[ProductDetail]
  grid[ProductsGrid]
  sayfa[ProductPage]
  yonetim -->|"Create veya Edit"| form
  form -->|"Save veya Back"| yonetim
  grid -->|"karta tikla"| sayfa
```

## Arena ve savaş — kilit özeti (19 Ekim 2026)

Ayrıntı `CHECKPOINT.md` bölüm 2’dedir. Kısa özet:

- 5’e 5; boş takım 400; rakip `POST` içinde (en yakın güçteki kullanıcı takımı, yoksa sistem dizilimi). Oyuncu rakip id’si göndermez.
- İki vuruş: `BaseAttack` sonra `BaseTechnique`. Isabet: `BaseAccuracy` vs `BaseForesight` (kura yok).
- Hesap tek `POST` cevabında; oynatma React aralığı. WebSocket / SignalR sonra.
- Kazanan 100, beraberlik 25, sistem dizilimine karşı puan yok.
- Sıradaki ders: `FindClosestOpponentTeamAsync` aynı seçimi SQL’de yapsın. Highlights ve Arena FE yok.
