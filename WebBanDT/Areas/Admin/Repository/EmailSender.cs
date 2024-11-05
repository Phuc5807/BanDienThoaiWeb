//using System.Net.Mail;
//using System.Net;

//using System.Threading.Tasks;
//namespace WebBanDT.Areas.Admin.Repository
//{
//    public class EmailSender : IEmailSender
//    {
//        public Task SendEmailAsync(string email, string subject, string message)
//        {
//            var client = new SmtpClient("smtp.gmail.com", 587)
//            {
//                EnableSsl = true, //bật bảo mật
//                UseDefaultCredentials = false,
//                Credentials = new NetworkCredential("trungtien5516@gmail.com", "ogfkrnsjbnrmkiyx")
//            };

//            return client.SendMailAsync(
//                new MailMessage(from: "trungtien5516@gmail.com",
//                                to: email,
//                                subject,
//                                message
//                                ));
//        }
//    }
//}
using System.Net.Mail;
using System.Net;
using System.Threading.Tasks;

namespace WebBanDT.Areas.Admin.Repository
{
    public class EmailSender : IEmailSender
    {
        public Task SendEmailAsync(string email, string subject, string message)
        {
            var client = new SmtpClient("smtp.gmail.com", 587)
            {
                EnableSsl = true, // bật bảo mật
                UseDefaultCredentials = false,
                Credentials = new NetworkCredential("trungtien5516@gmail.com", "ogfkrnsjbnrmkiyx")
            };

            // Tạo MailMessage và định nghĩa email là HTML
            var mailMessage = new MailMessage
            {
                From = new MailAddress("trungtien5516@gmail.com"),
                Subject = subject,
                Body = message,
                IsBodyHtml = true // Định dạng nội dung email dưới dạng HTML
            };

            mailMessage.To.Add(email);

            return client.SendMailAsync(mailMessage);
        }
    }
}
