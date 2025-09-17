using WebBanDT.Models.Vnpay;

namespace WebBanDT.Service.Vnpay
{
    public interface IVnPayService
    {
      string CreatePaymentUrl(PaymentInformationModel model, HttpContext context);
        PaymentResponseModel PaymentExecute(IQueryCollection collections);

    }
}
