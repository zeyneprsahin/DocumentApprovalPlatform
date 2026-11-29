KARARLAR

## 1. Katmanlı Mimari

### Durum

Kabul edilen tasarım kararı.

### Bağlam

İş kurallarının veritabanı, HTTP ve mesajlaşma teknolojilerinden bağımsız olması gerekmektedir.

### Alternatifler

- Tek katmanlı uygulama
- Clean Architecture
- Mikroservis mimarisi

### Karar

Clean Architecture ilkelerini temel alan katmanlı API ve bağımsız Worker mimarisi kullanılacaktır.

### Sonuçlar

Test edilebilirlik ve bakım kolaylığı sağlanacaktır. Birden fazla proje ve bağımlılık yönetimi başlangıç karmaşıklığını artıracaktır.

---

## 2. Transactional Outbox

### Durum

Kabul edilen tasarım kararı.

### Bağlam

Veritabanı kaydı oluşturulduktan sonra RabbitMQ mesaj yayını başarısız olursa işleme talebi kaybolabilir.

### Alternatifler

- Doğrudan RabbitMQ yayını
- Dağıtık transaction
- Transactional Outbox

### Karar

Belge, sürüm ve outbox kaydı aynı PostgreSQL transaction'ında oluşturulacaktır.

Outbox Publisher yayınlanmamış mesajları RabbitMQ'ya gönderecek ve publisher confirmation sonrasında yayın durumunu güncelleyecektir.

### Sonuçlar

Broker kesintilerinde iş kaybı riski azaltılır.

Tekrarlı mesaj yayını mümkün olduğundan Worker idempotent tasarlanmalıdır.

---

## 3. Kalıcı Dosya Depolama

### Durum

Kabul edilen tasarım kararı.

### Bağlam

Belge içeriklerinin container yeniden oluşturulduğunda korunması gerekmektedir.

### Alternatifler

- PostgreSQL içerisinde binary veri
- Docker named volume
- S3 uyumlu nesne depolama

### Karar

İlk sürümde Docker named volume kullanılacaktır.

API ve Worker aynı dosya depolama alanına erişecektir.

### Sonuçlar

Kurulum basitleşir ve veritabanı boyutunun gereksiz büyümesi önlenir.

Çok sunuculu dağıtımda S3 uyumlu depolamaya geçiş değerlendirilmelidir.

---

## 4. Mesaj Teslim Güvenilirliği

### Durum

Kabul edilen tasarım kararı.

### Bağlam

Worker çökmesi, bağlantı kesintisi veya publisher tekrar denemeleri nedeniyle aynı mesaj birden fazla kez teslim edilebilir.

### Alternatifler

- At-most-once delivery
- At-least-once delivery
- Uygulama düzeyinde exactly-once etkisi

### Karar

RabbitMQ at-least-once teslim yaklaşımı ile kullanılacaktır.

Worker, veritabanındaki işlem kimliği ve durum kontrolleriyle idempotent davranacaktır.

Manual acknowledgement, sınırlı retry ve dead-letter queue kullanılacaktır.

### Sonuçlar

Mesaj kaybı riski azaltılır. Tekrarlı teslimleri güvenli biçimde yönetmek için ek transaction ve eşzamanlılık kontrolleri gerekir.

---

## 5.Eşzamanlılık Kontrolü

### Durum

Kabul edilen tasarım kararı.

### Bağlam

Aynı belgeye birden fazla kullanıcı eşzamanlı olarak onay, ret veya sürüm güncelleme isteği gönderebilir.

### Alternatifler

- Uygulama içi lock
- Pessimistic locking
- Optimistic concurrency control

### Karar

Belge ve sürüm kayıtlarında PostgreSQL xmin concurrency token kullanılacaktır.

Unique constraint ve transaction mekanizmalarıyla veri bütünlüğü desteklenecektir.

Geçersiz veya çakışan güncellemeler HTTP 409 Conflict ile bildirilecektir.

Worker iş sahipliği için ayrıca atomik veritabanı koordinasyonu kullanılacaktır.

### Sonuçlar

Farklı API ve Worker instance'ları arasında tutarlılık sağlanabilir.

Concurrency hatalarının açıkça ele alınması ve test edilmesi gerekir.

---

## 6. Kimlik Doğrulama ve Yetkilendirme

### Durum

Kabul edilen tasarım kararı.

### Bağlam

Belgelerin içeriği, metadata bilgileri ve onay geçmişi yetkisiz kullanıcılardan korunmalıdır.

### Alternatifler

- Özel parola ve oturum yönetimi
- ASP.NET Core Identity ve cookie authentication
- ASP.NET Core Identity ve JWT Bearer

### Karar

ASP.NET Core Identity kullanıcı ve rol yönetimi için kullanılacaktır.

API isteklerinde JWT Bearer authentication uygulanacaktır.

Rol bazlı kontrol, belge sahipliği ve onaycı atama kontrolleriyle desteklenecektir.

### Sonuçlar

Standart kimlik yönetimi bileşenlerinden yararlanılır. JWT anahtar yönetimi, token süresi ve istemci tarafındaki güvenli kullanım dikkatle yapılandırılmalıdır.

## 7. Kaynak Bazlı Belge Yetkilendirmesi

### Durum
Kabul edildi.

### Bağlam
Rol bazlı yetkilendirme tek başına belge güvenliğini sağlamak için yeterli değildir.

### Alternatifler
- Rol bazlı yetkilendirme.
- Belge bazlı onaycı ataması.
- Organizasyon bazlı erişim kontrolü.

### Karar
DocumentAssignment ile belge bazlı onaycı ataması yapılacaktır. DocumentAccessService, belge sahipliğini, onaycı atamalarını ve güncel kullanıcı rollerini kontrol edecektir. Yetkisiz belge isteklerinde bilgi sızıntısını önlemek için HTTP 404 döndürülecektir.

### Sonuçlar
Belge erişim güvenliği artırılır ve onaycı yetkileri belge bazında yönetilir. Ek veritabanı sorguları performans maliyeti oluşturabilir. Yetkilendirme otomatik güvenlik testleriyle doğrulanmalıdır.
