# Erasmus Course Manager Test Package

Bu paket, 3 Aralık'ta gönderilen güncel proje kaynaklarına göre hazırlandı. Uygulama dosyalarını değiştirmez. `ui-tests` ve `verification` klasörlerini repository'nin ana klasörüne, `ErasmusCourseManager.WinForms` klasörünün yanına koy.

## Tek Komutla Çalıştırma

Normal uygulamayı kapat. Visual Studio'daki Developer PowerShell veya Windows PowerShell'i repository ana klasöründe aç ve çalıştır:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\ui-tests\Run-AllTests.ps1 -OpenReport
```

Windows, .NET 10 SDK ve açık bir masaüstü oturumu gerekir. Yönetici olarak çalıştırman gerekmez. Test pencereleri açılıp kapanırken müdahale etme. Ekranı kilitlemeden çalıştır. Ek NuGet test paketi veya Python kurulumu gerekmez.

Daha yavaş izlemek için:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\ui-tests\Run-AllTests.ps1 -Slow -OpenReport
```

Örneğin yalnızca şifre sıfırlamayı tekrar çalıştırmak için:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File .\ui-tests\Run-AllTests.ps1 -Scenario "06-Password-Reset" -SkipCore -OpenReport
```

Farklı bir klasörden çağırırken `-RepositoryRoot "C:\...\ErasmusCourseManager"` kullanabilirsin. Paket klasörlerini önce o repository'ye yerleştir.

## Ne Yapıyor?

| Katman | Yöntem | Kapsam |
| --- | --- | --- |
| Uygulama derlemesi | Gönderdiğin gerçek `.csproj` derlenir. | Derleme hataları ve uyarı çıktısı. |
| CoreChecks | Gerçek modeller ve servisler geçici dosyalarla çalışır. | 106 iş kuralı, yetki, saklama, aktarım ve hata senaryosu. |
| UiChecks | Güncel form kaynakları ayrı bir test uygulamasında açılır. Alanlar doldurulur, seçimler değiştirilir, `PerformClick` ile gerçek buton olayları çalıştırılır. | 18 bağımsız UI senaryo grubu; tablolar, hata/onay pencereleri ve kaydedilen sonuçlar kontrol edilir. |
| Görüntüler | Belirli formlar ve başarısız senaryolar `DrawToBitmap` ile kaydedilir. | Manuel görünüm incelemesi için form görüntüleri. |

Form testleri servis testlerinin yerine geçmez; ikisi birlikte çalışır. UI senaryolarının başlangıç verileri fixture olarak servislerden hazırlanır. Test edilen iş akışları form kontrollerinden yürütülür; sonuçlar hem tablodan hem test TXT dosyasından okunur.

Buton olayları gerçek form kodunda çalışır. Bu paket fiziksel fare hareketi, işletim sistemi klavye odaklama davranışı veya dışarıdan başlatılan üretim EXE'si için bir otomasyon aracı değildir. Ekran görüntülerini otomatik olarak piksel piksel karşılaştırmaz. Farklı DPI, tab sırası ve fiziksel giriş kontrolleri aşağıdaki manuel listede kalır.

## Veri İzolasyonu

- Her çalışma benzersiz bir `test-results/ui-TARIH-KIMLIK` klasörü üretir.
- UI testinin içinde, yalnızca test derlemesi için kullanılan bir `AppSettings` vardır.
- Uygulamanın gerçek `Configuration/AppSettings.cs` dosyası değiştirilmez ve UI test derlemesine alınmaz.
- Normal `%LocalAppData%\ErasmusCourseManager\Data` dosyan açılmaz, taşınmaz veya silinmez.
- Her senaryonun kendine ait yeni veri klasörü olur. Bir senaryonun sonucu diğerinin ön koşulu değildir.
- Kaydetme hatası testi yalnızca kendi oluşturduğu test klasöründe yazmayı engeller; gerçek veriye dokunmaz.
- Testler örnek hesaplarla çalışır. Gerçek şifreni veya yönetici bilgilerini girmen gerekmez.
- Geçiş testi, paket içinde kodla oluşturulan eski biçimli örnek veriyi kullanır; senin gerçek verinin kopyasını kullanmaz.

## Raporlar

Çalışma bitince açılan `report.html`, servis ve UI sonuçlarını birlikte gösterir. İçindeki `ui-report.html` bölümünde her senaryonun PASS/FAIL durumu, doğrulamalar, hata ayrıntıları, işlem günlüğü ve varsa form görüntüleri bulunur.

Aynı sonuç klasöründe:

- `report.html`: birleşik servis ve UI raporu.
- `summary.json`: core/UI sonuçları ve komut çıkış kodu.
- `ui-report.json`: makine tarafından okunabilen UI sonuçları.
- `source-manifest.json`: test edilen kaynak dosyaların SHA-256 değerleri.
- `application-build.log`, `core-checks.log`, `ui-build.log`, `ui-console.log`: tanılama çıktıları.
- `screenshots/`: örnek veri kullanan form görüntüleri.
- `isolated-test-run/data/`: her UI senaryosunun test verileri ve varsa eski format yedeği.

Çıkış kodu `0`: seçilen kontroller geçti. `1`: bir test başarısız. `2`: kurulum/derleme/runner sorunu. UI runner'ın genel 25 dakika zaman aşımı kodu `3` olabilir; bu durumda yarım kalan raporu incele.

Başarısız bir senaryo sonrakileri otomatik olarak başarısız saymaz. Test pencereleri temizlenemiyorsa suite durur ve raporda ABORTED görünür; kalan testler çalışmış gibi gösterilmez. `-Scenario` kullanıldığında rapor yalnızca seçilen kapsamı temsil eder.

## Senaryolar

| No | Senaryo | Başlıca Kontroller |
| --- | --- | --- |
| 01 | İlk kurulum | Şifre tekrarı, e-posta, kısa şifre, ilk yönetici ve tekrar yükleme. |
| 02 | Giriş/çıkış | Boş/yanlış şifre, pasif hesap, şifre gösterme, e-posta harf farkı, oturum kapatma. |
| 03 | Akademik yapı | Fakülte/bölüm oluşturma, tekrar kontrolü, bölüm taşıma, arama, silme onayı ve bağımlılık. |
| 04 | Kullanıcı ekleme | Geçersiz bilgiler, öğrenci, çoklu bağlı akademisyen, yönetici, rol filtresi, hash gizliliği. |
| 05 | Kullanıcı düzenleme | Profil alanları, aktiflik, sabit rol, bağlı bölümler ve silme onayı. |
| 06 | Şifre sıfırlama | Eşleşme, kısa şifre, başarı penceresi, eski/yeni şifreyle gerçek giriş. |
| 07 | Ders yönetimi | Bölüm şartı, kod tekrarı, farklı bölümden akademisyen, düzenleme, atama kaldırma, silme. |
| 08 | Katalog filtreleri | İsim arama, boş sonuç, fakülte/bölüm bağı, ortak dersler ve uygun kontenjan. |
| 09 | Öğrenci kaydı | Kendi adına kayıt, tekrar kaydı, canlı kontenjan, ECTS, iptal ve başka öğrenciyi koruma. |
| 10 | Dolu ders | Dolu ortak derse kayıt reddi ve yanlış başarı oluşmaması. |
| 11 | Yönetici kayıtları | Aktif öğrenci seçenekleri, başkası adına kayıt, tekrar/dolu ders, filtre, iptal. |
| 12 | Akademisyen listesi | Sadece atanmış ders, kendi öğrenci listesi, arama, salt okunur kontroller. |
| 13 | Bağlı kayıt kuralları | Dolu dersi/öğrenciyi silme, kapasiteyi azaltma, atanmış akademisyeni kapatma, son yönetici. |
| 14 | Boş durumlar | Seçim olmayan işlemler, boş kayıt listesi, form içinden yeni fakülte/bölüm, tekrar kullanım. |
| 15 | Kalıcılık | Formları ve servisleri yeniden oluşturarak ders, kayıt ve sıfırlanan şifreyi yükleme. |
| 16 | Eski format aktarımı | İçe aktarılan bölümler, sınıflandırılmamış ders, birebir yedek, bağlantı/kayıt koruma. |
| 17 | Kaydetme hatası | Formda hata gösterimi, başarı oluşmaması, bellek ve dosyanın korunması. |
| 18 | Boyutlandırma | Minimum/büyük pencere, tablo alanı, kaydırılabilir uzun form, sayısal minimumlar. |

## Manuel Kalan Son Kontroller

- [ ] Normal uygulamanın gerçek EXE/Visual Studio başlangıcı ve ilk kurulum yönlendirmesi.
- [ ] Farenin fiziksel tıklaması, Tab/Shift+Tab sırası, Enter/Esc kısayolları.
- [ ] %100, %125, %150 ölçeklerde taşma, kesilme, yazı ve buton hizası.
- [ ] Kaydırma/odak davranışı ve okunabilirlik.
- [ ] Normal uygulamayı tamamen kapatıp ayrı süreç olarak yeniden açma.
- [ ] Gerçek kamera ve AI akışları, bunlar henüz bu C# testlerinin kapsamında değildir.

## Git

Test kodlarını commit edebilirsin. Üretilen raporlar, test verileri ve resimler için repository'nin mevcut `.gitignore` dosyasına şu satırı ekle:

```gitignore
test-results/
```

Mevcut `bin/` ve `obj/` kuralların test projelerini de kapsamalı. Normal uygulama dosyalarını bu paketle değiştirmen gerekmez.

## Bu Paketin Hazırlanırken Doğrulanan Kısmı

Güncel uygulama kaynaklarıyla UI test projesi Windows hedefi için derlenir. Linux ortamında Windows formları çalıştırılamadığından UI senaryolarının gerçek sonucu senin bilgisayarındaki raporda oluşur. Paketle birlikte önceden doldurulmuş bir başarılı UI raporu verilmez.

## Message Box Driver Fix

The first Windows report passed 7 of 18 UI groups; the other 11 stopped at the same missing OK-button-ID check. The driver now enumerates visible/enabled native buttons, uses exact IDs for confirmations, and allows a sole non-Yes/No button only for a title/body-matched OK response. Yes/No mappings remain strict. Actual IDs and captions are recorded in the action log. The 106 portable checks include 13 regression checks for this selector. Remaining Windows UI scenarios must be rerun; they are not marked passed by this patch.
