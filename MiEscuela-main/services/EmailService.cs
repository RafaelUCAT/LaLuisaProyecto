using System.Threading.Tasks;
using Microsoft.Extensions.Configuration;
using MimeKit;                  // <- MimeMessage, BodyBuilder, MailboxAddress
using MailKit.Net.Smtp;         // <- SmtpClient

namespace SchoolSite.Services
{
    public interface IEmailService
    {
        Task SendAsync(string toEmail, string subject, string htmlBody);
    }

    public class EmailService : IEmailService
    {
        private readonly IConfiguration _cfg;
        public EmailService(IConfiguration cfg) => _cfg = cfg;

        public async Task SendAsync(string toEmail, string subject, string htmlBody)
        {
            var msg = new MimeMessage();
            msg.From.Add(new MailboxAddress(_cfg["Mail:FromName"], _cfg["Mail:FromEmail"]));
            msg.To.Add(MailboxAddress.Parse(toEmail));
            msg.Subject = subject;

            var builder = new BodyBuilder { HtmlBody = htmlBody };
            msg.Body = builder.ToMessageBody();

            using var smtp = new SmtpClient();
            var host = _cfg["Mail:SmtpHost"];
            var port = int.Parse(_cfg["Mail:SmtpPort"] ?? "25");
            var useSsl = bool.Parse(_cfg["Mail:UseSsl"] ?? "false");

            await smtp.ConnectAsync(host, port, useSsl);

            var user = _cfg["Mail:User"];
            var pass = _cfg["Mail:Pass"];
            if (!string.IsNullOrWhiteSpace(user))
            {
                await smtp.AuthenticateAsync(user, pass);
            }

            await smtp.SendAsync(msg);
            await smtp.DisconnectAsync(true);
        }
    }
}
