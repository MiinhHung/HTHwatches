using DoAnWebBanDoHo.Models;
using Microsoft.Extensions.Options;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;

namespace DoAnWebBanDoHo.Services
{
    public class MomoService
    {
        private readonly HttpClient _httpClient;
        private readonly MomoSettings _settings;

        public MomoService(HttpClient httpClient, IOptions<MomoSettings> settings)
        {
            _httpClient = httpClient;
            _settings = settings.Value;
        }

        private string HmacSHA256(string text, string key)
        {
            var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(key));
            byte[] hashValue = hmac.ComputeHash(Encoding.UTF8.GetBytes(text));
            return BitConverter.ToString(hashValue).Replace("-", "").ToLower();
        }

        public async Task<string?> CreatePaymentAsync(Order order)
        {
            // MoMo yêu cầu amount là số nguyên (VND)
            long amount = (long)order.TotalAmount;

            string partnerCode = _settings.PartnerCode;
            string accessKey = _settings.AccessKey;
            string secretKey = _settings.SecretKey;
            string endpoint = _settings.Endpoint;

            string orderId = $"ORDER{order.Id}";
            string requestId = $"{order.UserId}_{order.Id}_{DateTime.Now.Ticks}";
            string orderInfo = $"Thanh toán đơn hàng #{order.Id} tại HTH Luxury";
            string redirectUrl = _settings.ReturnUrl;
            string ipnUrl = _settings.NotifyUrl;
            string extraData = ""; // có thể gửi thêm thông tin nếu cần

            // raw signature theo docs MoMo v2 – chú ý đúng thứ tự key
            string rawHash =
                $"accessKey={accessKey}" +
                $"&amount={amount}" +
                $"&extraData={extraData}" +
                $"&ipnUrl={ipnUrl}" +
                $"&orderId={orderId}" +
                $"&orderInfo={orderInfo}" +
                $"&partnerCode={partnerCode}" +
                $"&redirectUrl={redirectUrl}" +
                $"&requestId={requestId}" +
                $"&requestType=captureWallet";

            string signature = HmacSHA256(rawHash, secretKey);

            var payload = new
            {
                partnerCode,
                partnerName = "HTH Luxury",
                storeId = "HTH-Luxury-Store",
                requestId,
                amount = amount.ToString(),
                orderId,
                orderInfo,
                redirectUrl,
                ipnUrl,
                lang = "vi",
                extraData,
                requestType = "captureWallet",
                signature
            };

            string json = JsonSerializer.Serialize(payload);

            var content = new StringContent(json, Encoding.UTF8, "application/json");
            var response = await _httpClient.PostAsync(endpoint, content);

            if (!response.IsSuccessStatusCode)
            {
                return null;
            }

            var responseBody = await response.Content.ReadAsStringAsync();
            using var doc = JsonDocument.Parse(responseBody);
            var root = doc.RootElement;

            // MoMo trả về payUrl để redirect
            if (root.TryGetProperty("payUrl", out var payUrlElement))
            {
                return payUrlElement.GetString();
            }

            return null;
        }
    }
}