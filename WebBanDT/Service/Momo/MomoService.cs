using Microsoft.Extensions.Options;
using Newtonsoft.Json;
using RestSharp;
using System.Security.Cryptography;
using System.Text;
using WebBanDT.Models;
using WebBanDT.Models.Momo;

namespace WebBanDT.Service.Momo
{
    public class MomoService : IMomoService
    {
        private readonly IOptions<MomoOptionModel> _options;
        public MomoService(IOptions<MomoOptionModel> options)
        {
            _options = options;
        }

        public async Task<MomoCreatePaymentResponseModel> CreatePaymentMomo(OrderInfoModel model)
        {
            model.OrderId = DateTime.UtcNow.Ticks.ToString();
            model.OrderInfomation = "Khách hàng: " + model.FullName + ". Nội dung: " + model.OrderInfomation;
            
            // Chuỗi dữ liệu để ký
            var rawData =
                $"partnerCode={_options.Value.PartnerCode}" +
                $"&accessKey={_options.Value.Accesskey}" +
                $"&requestId={model.OrderId}" +
                $"&amount={model.Amount}" +
                $"&orderId={model.OrderId}" +
                $"&orderInfo={model.OrderInfomation}" +
                $"&returnUrl={_options.Value.ReturnUrl}" +
                $"&notifyUrl={_options.Value.NotifyUrl}" +
                $"&extraData=";

            // Tạo chữ ký HMAC SHA256
            var signature = ComputeHmacSha256(rawData, _options.Value.SecretKey);

            // Tạo yêu cầu RestClient
            var client = new RestClient(_options.Value.MomoApiUrl);
            var request = new RestRequest() { Method = Method.Post };
            request.AddHeader("Content-Type", "application/json; charset=UTF-8");

            // Dữ liệu yêu cầu dưới dạng JSON
            var requestData = new
            {
                accessKey = _options.Value.Accesskey,
                partnerCode = _options.Value.PartnerCode,
                requestType = _options.Value.RequestType,
                notifyUrl = _options.Value.NotifyUrl,
                returnUrl = _options.Value.ReturnUrl,
                orderId = model.OrderId,
                amount = model.Amount.ToString(),
                orderInfo = model.OrderInfomation,
                requestId = model.OrderId,
                extraData = "",
                signature = signature
            };

            // Gửi dữ liệu yêu cầu
            request.AddParameter("application/json", JsonConvert.SerializeObject(requestData), ParameterType.RequestBody);
            var response = await client.ExecuteAsync(request);

            // Xử lý phản hồi từ API
            if (response.IsSuccessful && response.Content != null)
            {
                return JsonConvert.DeserializeObject<MomoCreatePaymentResponseModel>(response.Content);
            }
            throw new Exception("Payment creation failed: " + response.ErrorMessage);
        }

        public MomoExecuteResponseModel PaymentExecuteAsync(IQueryCollection collection)
        {
            // Kiểm tra và lấy giá trị từ callback của Momo
            var amount = collection["amount"].ToString();
            var orderInfo = collection["orderInfo"].ToString();
            var orderId = collection["orderId"].ToString();

            if (string.IsNullOrEmpty(amount) || string.IsNullOrEmpty(orderInfo) || string.IsNullOrEmpty(orderId))
            {
                throw new ArgumentException("Payment callback parameters are missing.");
            }

            return new MomoExecuteResponseModel()
            {
               Amount = double.Parse(amount), // Chuyển đổi từ string sang double
                OrderId = orderId,
                OrderInfo = orderInfo
            };
        }

        private string ComputeHmacSha256(string message, string secretkey)
        {
            var keyBytes = Encoding.UTF8.GetBytes(secretkey);
            var messageBytes = Encoding.UTF8.GetBytes(message);
            byte[] hashBytes;

            using (var hmac = new HMACSHA256(keyBytes))
            {
                hashBytes = hmac.ComputeHash(messageBytes);
            }
            var hashString = BitConverter.ToString(hashBytes).Replace("-", "").ToLower();

            return hashString;
        }
    }
}
