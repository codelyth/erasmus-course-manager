# Academic Structure Guide

## Kurulan Yapı

| Kavram | Anlamı |
| --- | --- |
| Faculty | Birden fazla bölümü kapsayan fakülte. |
| Department | Bir fakülteye bağlı bölüm. |
| AcademicianDepartment | Akademisyenin kurumsal bölüm bağlılığı; birden fazla olabilir, tam biri Primary olur. |
| Course.DepartmentId | Dersi açan/sorumlu bölüm. |
| CourseDepartment | Dersin açıldığı bölümler. Sahip bölüm de bu seçimin içinde olmalıdır. |
| Course.AcademicianId | Derse atanan akademisyen. Bölüm bağlılıklarından bağımsızdır. |

Bir akademisyen hem Computer Engineering hem Mathematics bölümüne bağlı olabilir. Primary Department, ana kurumsal bağlılığını gösterir. Kurumsal bağlılığı olmayan Electrical Engineering bölümünün dersine de atanabilir.

Bir ders birden fazla fakültenin bölümlerine açılabilir. Tek ders kaydı, tek akademisyen ataması, ortak kontenjan ve öğrenci başına tek kayıt kullanır. Farklı bölümler için ayrı kontenjan veya ayrı ders kodu oluşturulmaz. Birden fazla öğretim elemanıyla ortak ders verme bu sürümün kapsamına eklenmedi; önceki tek akademisyen kuralı korunuyor.

## İlk Kullanım

1. Yönetici olarak giriş yap ve Academic Structure ekranını aç.
2. Fakülteleri ekle. Bölümleri ilgili fakültelerde oluştur.
3. Mevcut akademisyenlerden aktarılan bölümler Imported Departments altında görünür. Gerçek fakülte bilinmediği için tahmin yapılmadı. Edit Selected ile bölümü doğru fakülteye taşı.
4. Akademisyen eklerken/düzenlerken Affiliated Departments listesinden bir veya daha fazla bölüm işaretle. Primary Department yalnızca işaretlediklerin arasından seçilir.
5. Yeni bölüm gerekiyorsa aynı formdaki Add Department düğmesini kullan. Eklenen seçenek başka akademisyen/ders formlarında da görünür ve TXT dosyasına kaydedilir.
6. Ders formunda Offered To Departments listesini ve Owning Department alanını seç. Akademisyen seçiminde tüm aktif akademisyenler kullanılabilir.
7. Ders kataloğunda All Faculties ve All Departments filtreleriyle arama yap. Ortak ders, açıldığı her bölümün filtresinde görünür.

İçe aktarılan eski dersler, bölüm bilgileri geçmişte saklanmadığından Not Classified durumundadır. Bu dersler ve kayıtları korunur. Birini düzenlerken gerçek sahip ve sunulan bölümleri seçmelisin.

## Güvenli Güncelleme ve Eski Veriler

Dosya yolu aynı kalır. Yeni biçim SchemaVersion 2 kullanır. Eski dosya önce bellekte dönüştürülür. İlk yeni kayıt öncesi eski dosya aynı klasörde şu adla yedeklenir:

```text
application-data.txt.pre-structure-v1.bak
```

Var olan yedek üzerine yazılmaz. Gelecek/bilinmeyen schema sürümleri açılmaz. Mevcut akademisyen kimlikleri, şifre hash'leri, öğrenci bilgileri, ders kimlikleri ve kayıtlar değiştirilmez. Eski formatı kullanan uygulama sürümüne doğrudan geri dönmek yerine, gerekirse bu yedek kullanılmalıdır; eski yedeği geri yüklemek sonraki değişiklikleri geri alır.

## Merkezi Kurallar

- Fakülte kodu ve adı benzersizdir.
- Bölüm kodu/adı kendi fakültesinde benzersizdir; başka fakültede aynı ad olabilir.
- Karşılaştırmalar büyük/küçük harfi ve gereksiz boşlukları ayırt etmez.
- Her akademisyenin en az bir bölüm bağlılığı ve tam bir ana bağlılığı olur.
- Her yeni dersin en az bir sunulan bölümü ve bu gruptan bir sahip bölümü olur.
- Bağlantısı olan bölüm silinemez. İçinde bölüm bulunan fakülte silinemez.
- Yeniden adlandırma ve fakülte değiştirme ID'leri korur; bağlı kayıtları metin arayarak güncellemek gerekmez.
- Kullanıcı veya ders silinince ilgili bağlantı kayıtları aynı kaydetme işlemi içinde temizlenir.
- Öğrenci ve akademisyen yapıyı değiştiremez. Öğrencinin başka bölümden ders almasına kurumsal bağlılık kısıtı konmaz.

## Veritabanına Geçiş

Entity'ler ve bağlantılar ilişkisel geçişe uygun ayrıldı: Faculty, Department, AcademicianDepartment ve CourseDepartment. Bağlantılar isim değil ID taşır; iki bağlantı tablosu çift alanlı anahtarla temsil edilebilir. SQL tarafında foreign key, uniqueness ve transaction kuralları ayrıca tanımlanmalıdır.

Bu hazırlık, veritabanına geçişin otomatik olduğu anlamına gelmez. FileRepository ve AppDataStore akışı DB sorguları/transaction'larla uyarlanmalı; çok bilgisayarlı kullanım için merkezi API ve sunucu yetkilendirmesi eklenmelidir. Şimdilik ders gereksinimine uygun yerel TXT saklama devam eder.
