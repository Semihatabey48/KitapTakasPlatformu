# Canlıya alma

## 1. Yüklemeden önce
1. Hosting panelinden **canlı veritabanının yedeğini alın**. Uygulama ilk açılışta tabloları otomatik günceller.
2. Panelden **veritabanı şifresini değiştirin** (eskisi repoda açık duruyordu).

## 2. Sunucuya `appsettings.Secrets.json` ekleyin
Uygulamanın ana klasörüne (`web.config` ile aynı yere, `wwwroot` içine değil) koyun. Repoya eklemeyin.

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "appsettings.Production.json içindeki bağlantı, YENİ şifreyle"
  },
  "Admin": {
    "Password": "yeni ve güçlü bir admin şifresi"
  },
  "Email": {
    "Host": "smtp.saglayici.com",
    "Port": 587,
    "UserName": "SMTP kullanıcı adı",
    "Password": "SMTP şifresi",
    "From": "gonderen@adres.com",
    "SiteUrl": "https://sitenin-adresi"
  }
}
```

- `Admin:Password` ilk açılışta koddaki eski admin şifresinin yerine geçer. Admin şifresini daha önce kendiniz değiştirdiyseniz dokunulmaz.
- `Email` boş kalırsa site çalışır; ancak e-posta doğrulama zorunlu olmaz ve şifre sıfırlama kapalı kalır.
- Port 587 (STARTTLS) kullanın; 465 desteklenmez.
- Gmail kullanılacaksa normal şifre değil "uygulama şifresi" gerekir.

## 3. Dosyaları yükleyin
- `yayin` klasörünün **içindekileri** yükleyin; dosyalar kilitliyse önce siteyi panelden durdurun.
- Sunucudaki şunları **silmeyin**: `wwwroot/uploads` (kullanıcı fotoğrafları), `App_Data`, `appsettings.Secrets.json`.
  Visual Studio ile yayınlıyorsanız "Remove additional files at destination" kapalı olsun.
- Uygulamanın `wwwroot/uploads` ve `App_Data` klasörlerine yazma izni olmalı.

## 4. Kontrol
1. `admin@isubu.edu.tr` ile **yeni** şifre giriş yapıyor, eskisi yapmıyor olmalı.
2. Site ve bir ilan detayı açılıyor mu? (Açılmıyorsa sunucudaki `web.config` içinde `stdoutLogEnabled="true"` yapın, `logs` klasörü oluşturup siteyi yeniden başlatın; hata oraya yazılır. Sonra geri kapatın.)
3. Kendi e-postanızla kayıt olun: doğrulama e-postası geliyor mu?
4. "Şifremi unuttum" bağlantısı doğru site adresini açıyor mu?
5. Fotoğraflı bir ilan ekleyin, admin olarak onaylayın, vitrinde görün.
