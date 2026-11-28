# Gereksinim Analizi ve Proje Kapsamı

^^Document Approval Platform

PDF ve görsel belgelerin merkezi bir sistem üzerinden güvenli biçimde yüklenmesini, saklanmasını, asenkron olarak işlenmesini, sürümlenmesini ve yetkili kullanıcılar tarafından onaylanmasını veya reddedilmesini sağlayan bir web platformu geliştirmek.

Sistem, uzun süren belge işleme operasyonlarını HTTP isteklerinden bağımsız yürütmeyi ve sistem arızalarında veri kaybını önlemeyi hedeflemektedir.

## Kullanıcı Rolleri

### Belge Sahibi
- Yeni belge yükleyebilir.
- Kendi belgelerini listeleyebilir.
- Kendi belgelerinin işlem durumlarını görüntüleyebilir.
- Kendi belgelerini indirebilir.
- Yeni belge sürümü ekleyebilir.
- Kendi belgelerinin onay geçmişini görüntüleyebilir.

### Onaycı

- Kendisine atanmış belgeleri görüntüleyebilir.
- Yetkili olduğu belge sürümlerini indirebilir.
- Başarıyla işlenmiş güncel belge sürümlerini onaylayabilir.
- Gerekçe belirterek belgeleri reddedebilir.
- Yetkili olduğu belgelerin karar geçmişini görüntüleyebilir.

### Admin 

- Kullanıcıları ve rolleri yönetebilir.
- Belgelere onaycı atayabilir.
- Sistem ve işlem durumlarını takip edebilir.
- Başarısız işleri inceleyebilir.
- Yönetim kapsamında belge metadata bilgilerine erişebilir.
- Admin rolü tek başına belge içeriğini okuma veya onay kararı verme yetkisi sağlamaz.

##  Sorular

TABLO HALİNDE:

| No | Soru | Önerilen Karar | Tasarıma Etkisi |
|---|---|---|---|
| 1 | Hangi dosya türleri desteklenecek? | PDF, PNG ve JPEG | Dosya doğrulama servisi |
| 2 | Maksimum dosya boyutu ne olacak? | 10 MiB | HTTP ve depolama sınırları |
| 3 | Kullanıcı kayıt işlemi nasıl yapılacak? | Kullanıcılar Owner olarak kayıt olacak | Identity ve rol yönetimi |
| 4 | Admin yetkisi nasıl verilecek? | Güvenli başlangıç yapılandırması ve yönetim işlemleri | Yetki yükseltme güvenliği |
| 5 | Onaycılar nasıl belirlenecek? | Admin tarafından belge bazında atanacak | DocumentAssignments modeli |
| 6 | Owner başka kullanıcıların belgelerini görebilecek mi? | Hayır | Kaynak bazlı yetkilendirme |
| 7 | Onaycı kendi belgesini onaylayabilecek mi? | Hayır | Onay iş kuralları |
| 8 | İşlenmemiş belgeler onaylanabilecek mi? | Hayır | Durum geçişleri |
| 9 | Yeni sürüm eski onayı geçersiz kılacak mı? | Güncel sürüm yeniden onay bekleyecek | Sürüm yönetimi |
| 10 | Eski sürümler saklanacak mı? | Evet | Kalıcı dosya ve metadata kayıtları |
| 11 | Ret gerekçesi zorunlu mu? | Evet | Validation ve onay geçmişi |
| 12 | Bir sürüme birden fazla nihai karar verilebilir mi? | Hayır | Unique index ve concurrency |
| 13 | Aynı dosya yeniden yüklenebilir mi? | Evet, ayrı sürüm olarak saklanabilir | Hash ve sürüm politikası |
| 14 | Başarısız işlemler kaç defa denenecek? | Toplam üç işleme denemesi | Retry ve dead-letter politikası |
| 15 | RabbitMQ kapalıyken belge yüklenebilir mi? | Evet, outbox üzerinden sonra işlenecek | Transactional Outbox |
| 16 | Worker işlem sırasında çökerse ne olacak? | Mesaj yeniden teslim edilecek ve güvenli işleme uygulanacak | Idempotency ve recovery |
| 17 | Dosyalar nerede saklanacak? | Kalıcı Docker volume | Dosya depolama servisi |
| 18 | Kullanıcılar belge silebilecek mi? | İlk sürümde hayır | Veri geçmişinin korunması |
| 19 | Kimlik doğrulama nasıl yapılacak? | Identity ve JWT Bearer | Authentication altyapısı |
| 20 | Sistem nasıl dağıtılacak? | Docker Compose ile uzak Linux test ortamına | CI/CD ve deployment |

## 5. İş Kuralları

- 1: Sisteme giriş yapılmadan özel belgelere erişilemez.
- 2: Owner yalnızca sahibi olduğu belgelere erişebilir.
- 3: Approver yalnızca yetkilendirildiği belgeleri inceleyebilir.
- 4: Kullanıcı kendisine yönetici veya onaycı rolü veremez.
-5: Yalnızca PDF, PNG ve JPEG dosyaları kabul edilir.
- 6: Dosya boyutu 10 MiB sınırını aşamaz.
- 7: Dosya türü yalnızca uzantıya bakılarak belirlenemez.
- 8: Fiziksel dosya adı sistem tarafından güvenli ve benzersiz olarak üretilir.
- 9: Yeni belge ilk sürüm numarası 1 olacak şekilde oluşturulur.
- 10: Yeni sürüm numarası önceki sürüm numarasından bir fazla olmalıdır.
- 11: Yeni sürüm oluşturulduğunda önceki sürümlerin onay geçmişi korunur.
- 12: Yeni sürüm yeniden onay bekleme durumuna geçer.
- 13: Başarıyla işlenmemiş belge sürümü onaylanamaz veya reddedilemez.
- 14: Ret işlemi için gerekçe zorunludur.
- 15: Bir belge sürümüne yalnızca bir nihai karar verilebilir.
- 16: Kullanıcı kendi belgesini onaylayamaz.
- 17: Aynı mesajın tekrar teslim edilmesi mükerrer işlem sonucu oluşturmamalıdır.
- 18: Başarısız işlemler sınırlı sayıda yeniden denenmelidir.
- 19: Kalıcı başarısız işlemler hata kaydı ve dead-letter yaklaşımıyla izlenmelidir.
- 20: Belge kaydı ile outbox mesajı aynı veritabanı transaction'ında oluşturulmalıdır.
- 21: Hassas belge içerikleri ve gizli kimlik bilgileri loglanmamalıdır.
- 22: Eşzamanlı onay ve sürüm güncelleme işlemleri veri tutarlılığını bozmamalıdır.

## 6. Fonksiyonel Gereksinimler

- Kullanıcı kayıt ve giriş işlemleri
- JWT kimlik doğrulama
- Rol ve kaynak bazlı yetkilendirme
- Güvenli belge yükleme ve indirme
- Belge listeleme ve ayrıntı görüntüleme
- Belge sürüm yönetimi
- RabbitMQ üzerinden asenkron belge işleme
- Metadata ve SHA-256 hash üretimi
- Kalıcı işlem durumu takibi
- Onaycı atama
- Onay ve gerekçeli ret işlemleri
- Karar geçmişinin görüntülenmesi
- Başarısız işlerin izlenmesi

## 7. Fonksiyonel Olmayan Gereksinimler

- Güvenlik
- Veri tutarlılığı
- Hata toleransı
- Ölçeklenebilirlik
- Gözlemlenebilirlik
- Bakım yapılabilirlik
- Tekrarlanabilir kurulum
- Otomatik test ve dağıtım

## 8. Varsayımlar

- Sistem ilk aşamada yerel ve uzak test ortamlarında çalışacaktır.
- PDF ve görsel dosyalar en fazla 10 MiB olacaktır.
- Kullanıcı rolleri ASP.NET Core Identity ile yönetilecektir.
- PostgreSQL kalıcı veri kaynağı olacaktır.
- RabbitMQ mesaj taşıma bileşeni olarak kullanılacaktır.
- API ve Worker aynı kalıcı dosya depolama alanına erişecektir.
- Aynı sunucuda birden fazla Worker instance çalıştırılabilecektir.

## 9. Kapsam Dışı Konular

- OCR
- Yapay zekâ tabanlı içerik analizi
- Elektronik imza
- Mobil uygulama
- Çok kiracılı SaaS mimarisi
- Kubernetes
- Gelişmiş belge düzenleme
- Harici ödeme sistemleri

## 10. Başarı Kriterleri

Sistem; belge yükleme, kuyruk, Worker işleme, sonuç sorgulama ve onay süreçlerini uçtan uca gerçekleştirmelidir.

Güvenlik, tekrar teslim, eşzamanlılık ve gerçek arıza senaryoları testlerle doğrulanmalıdır.

Docker Compose kurulumu, CI/CD pipeline ve uzak Linux dağıtımı çalışır durumda gösterilmelidir.

Her kabul kriteri ilgili test çıktısı, çalışma kaydı veya ekran görüntüsüyle desteklenmelidir.