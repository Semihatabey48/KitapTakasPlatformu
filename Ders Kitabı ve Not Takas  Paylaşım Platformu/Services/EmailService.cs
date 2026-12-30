using System.Net;
using System.Net.Mail;
using System.Text;

namespace KitapTakasPlatformu.Services
{
    // appsettings / ortam değişkeni "Email" bölümü. Şifreyi repoya yazmayın:
    // canlıda appsettings.Secrets.json (bkz. CANLIYA-ALMA.md) kullanın.
    public class EmailOptions
    {
        public string? Host { get; set; }
        public int Port { get; set; } = 587;
        public string? UserName { get; set; }
        public string? Password { get; set; }
        public string? From { get; set; }

        // Sitenin adresi, örn. https://site.com. Bağlantılar istekteki Host başlığından
        // üretilirse saldırgan şifre sıfırlama bağlantısını kendi sitesine yönlendirebilir.
        public string? SiteUrl { get; set; }

        public bool IsConfigured => !string.IsNullOrWhiteSpace(Host)
            && !string.IsNullOrWhiteSpace(From)
            && Uri.TryCreate(SiteUrl, UriKind.Absolute, out _);
    }

    public interface IEmailService
    {
        // SMTP ayarlı değilse ve geliştirme ortamında değilsek false
        bool IsAvailable { get; }

        // path site içi adrestir (/Account/...). Gönderilemezse false döner.
        Task<bool> SendLinkAsync(string to, string subject, string text, string buttonText, string path);
    }

    public class EmailService : IEmailService
    {
        private readonly EmailOptions _options;
        private readonly bool _isDevelopment;
        private readonly ILogger<EmailService> _logger;

        public EmailService(EmailOptions options, IHostEnvironment env, ILogger<EmailService> logger)
        {
            _options = options;
            _isDevelopment = env.IsDevelopment();
            _logger = logger;
        }

        public bool IsAvailable => _options.IsConfigured || _isDevelopment;

        public async Task<bool> SendLinkAsync(string to, string subject, string text, string buttonText, string path)
        {
            if (!_options.IsConfigured)
            {
                // Bağlantı hesaba erişim verdiği için yalnızca geliştirme ortamında loglanır
                if (_isDevelopment)
                    _logger.LogWarning("SMTP ayarlı değil, e-posta gönderilmedi.\n  Kime: {To}\n  Konu: {Subject}\n  Bağlantı: {Path}", to, subject, path);
                return _isDevelopment;
            }

            var link = WebUtility.HtmlEncode(_options.SiteUrl!.TrimEnd('/') + path);
            try
            {
                using var message = new MailMessage(new MailAddress(_options.From!, "BookLoop"), new MailAddress(to))
                {
                    Subject = subject,
                    SubjectEncoding = Encoding.UTF8,
                    BodyEncoding = Encoding.UTF8,
                    IsBodyHtml = true,
                    Body = $"<p>{WebUtility.HtmlEncode(text)}</p><p><a href=\"{link}\">{WebUtility.HtmlEncode(buttonText)}</a></p>"
                        + $"<p>Bağlantı açılmazsa bu adresi tarayıcınıza yapıştırın:<br>{link}</p>"
                        + "<p>Bu işlemi siz yapmadıysanız bu e-postayı dikkate almayın.</p>"
                };
                using var client = new SmtpClient(_options.Host, _options.Port) { EnableSsl = true };
                if (!string.IsNullOrEmpty(_options.UserName))
                    client.Credentials = new NetworkCredential(_options.UserName, _options.Password);

                using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(20));
                await client.SendMailAsync(message, timeout.Token);
                return true;
            }
            catch (Exception ex) when (ex is SmtpException or OperationCanceledException or FormatException)
            {
                _logger.LogError(ex, "E-posta gönderilemedi: {Subject}", subject);
                return false;
            }
        }
    }
}
