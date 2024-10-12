using System.Net.Mail;
using System.Net;

namespace WebBanDT.Areas.Admin.Repository
{
    public class EmailSender : IEmailSender
    {
        public Task SendEmailAsync(string email, string subject, string message)
        {
            var client = new SmtpClient("smtp.gmail.com", 587)
            {
                EnableSsl = true, //bật bảo mật
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential("trungtien5516@gmail.com", "ogfkrnsjbnrmkiyx")
            };

            return client.SendMailAsync(
                new MailMessage(from: "trungtien5516@gmail.com",
                                to: email,
                                subject,
                                message
                                ));
        }
    }
}
