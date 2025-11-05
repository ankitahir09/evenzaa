using System.Net;
using System.Net.Mail;

namespace EventManagementAPI.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(string toEmail, string subject, string htmlBody)
        {
            var settings = _configuration.GetSection("EmailSettings");
            var smtpServer = settings["SmtpServer"];
            var port = int.Parse(settings["Port"] ?? "587");
            var senderEmail = settings["SenderEmail"];
            var senderName = settings["SenderName"] ?? "Evenzaa";
            var senderPassword = settings["SenderPassword"];

            if (string.IsNullOrWhiteSpace(smtpServer) || string.IsNullOrWhiteSpace(senderEmail) || string.IsNullOrWhiteSpace(senderPassword))
            {
                // Fallback to console output for development
                Console.WriteLine($"[Email Fallback] To: {toEmail} | Subject: {subject}\n{htmlBody}");
                return;
            }

            using var client = new SmtpClient(smtpServer, port)
            {
                Credentials = new NetworkCredential(senderEmail, senderPassword),
                EnableSsl = true
            };

            var mail = new MailMessage
            {
                From = new MailAddress(senderEmail, senderName),
                Subject = subject,
                Body = htmlBody,
                IsBodyHtml = true
            };
            mail.To.Add(new MailAddress(toEmail));

            await client.SendMailAsync(mail);
        }
    }
}


