using System.Net;
using System.Security.Cryptography;
using System.Text;
using DoAnWebBanDoHo.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Options;

namespace DoAnWebBanDoHo.Services
{
    public class VnPayService
    {
        private readonly VnPaySettings _settings;

        public VnPayService(IOptions<VnPaySettings> settings)
        {
            _settings = settings.Value;
        }

        private string HmacSHA512(string key, string data)
        {
            using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(key));
            byte[] hashBytes = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
            // VNPAY dùng HEX IN HOA trong ví dụ, nhưng so sánh không phân biệt hoa/thường
            return BitConverter.ToString(hashBytes).Replace("-", "").ToUpper();
        }

        /// <summary>
        /// Tạo URL thanh toán gửi sang VNPAY (theo tài liệu: sort + UrlEncode trước khi ký)
        /// </summary>
        public string CreatePaymentUrl(Order order, HttpContext httpContext)
        {
            var vnpUrl = _settings.BaseUrl;
            var vnpReturnUrl = _settings.ReturnUrl;
            var vnpTmnCode = _settings.TmnCode;
            var vnpHashSecret = _settings.HashSecret;

            long amount = (long)order.TotalAmount * 100; // VNPAY yêu cầu *100

            var vnpParams = new SortedDictionary<string, string>
            {
                ["vnp_Version"] = "2.1.0",
                ["vnp_Command"] = "pay",
                ["vnp_TmnCode"] = vnpTmnCode,
                ["vnp_Amount"] = amount.ToString(),
                ["vnp_CurrCode"] = "VND",
                ["vnp_TxnRef"] = order.Id.ToString(),
                ["vnp_OrderInfo"] = $"Thanh toán đơn hàng #{order.Id} tại HTH Luxury",
                ["vnp_OrderType"] = "other",
                ["vnp_Locale"] = "vn",
                ["vnp_ReturnUrl"] = vnpReturnUrl,
                ["vnp_IpAddr"] = httpContext.Connection.RemoteIpAddress?.ToString() ?? "127.0.0.1",
                ["vnp_CreateDate"] = DateTime.Now.ToString("yyyyMMddHHmmss")
                // Có thể thêm vnp_ExpireDate nếu cần
            };

            // Chuỗi để ký & query đều phải dùng giá trị đã UrlEncode
            var sb = new StringBuilder();
            foreach (var kv in vnpParams)
            {
                if (!string.IsNullOrEmpty(kv.Value))
                {
                    sb.Append(kv.Key);
                    sb.Append('=');
                    sb.Append(WebUtility.UrlEncode(kv.Value));
                    sb.Append('&');
                }
            }

            // Bỏ dấu & cuối cùng
            if (sb.Length > 0)
                sb.Length -= 1;

            var signData = sb.ToString();                        // Dùng chính chuỗi này để ký
            var vnpSecureHash = HmacSHA512(vnpHashSecret, signData);

            var paymentUrl = $"{vnpUrl}?{signData}&vnp_SecureHash={vnpSecureHash}";
            return paymentUrl;
        }

        /// <summary>
        /// Kiểm tra chữ ký khi VNPAY redirect về (cũng phải UrlEncode trước khi ký giống phía gửi)
        /// </summary>
        public bool ValidateReturn(IQueryCollection query)
        {
            string vnpSecureHash = query["vnp_SecureHash"];

            if (string.IsNullOrEmpty(vnpSecureHash))
                return false;

            var vnpData = new SortedDictionary<string, string>();

            foreach (var kv in query)
            {
                var key = kv.Key;
                if (key.StartsWith("vnp_") &&
                    key != "vnp_SecureHash" &&
                    key != "vnp_SecureHashType")
                {
                    vnpData[key] = kv.Value.ToString();
                }
            }

            var sb = new StringBuilder();
            foreach (var kv in vnpData)
            {
                if (!string.IsNullOrEmpty(kv.Value))
                {
                    sb.Append(kv.Key);
                    sb.Append('=');
                    sb.Append(WebUtility.UrlEncode(kv.Value));
                    sb.Append('&');
                }
            }
            if (sb.Length > 0)
                sb.Length -= 1;

            var signData = sb.ToString();
            var checkHash = HmacSHA512(_settings.HashSecret, signData);

            return string.Equals(checkHash, vnpSecureHash, StringComparison.OrdinalIgnoreCase);
        }
    }
}