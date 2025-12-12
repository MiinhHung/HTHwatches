using Microsoft.AspNetCore.Mvc;

namespace DoAnWebBanDoHo.Controllers
{
    public class PagesController : Controller
    {
        // THÔNG TIN
        public IActionResult About() => View(); // Về chúng tôi
        public IActionResult Warranty() => View(); // Chính sách bảo hành
        public IActionResult ReturnPolicy() => View(); // Chính sách đổi trả
        public IActionResult HowToBuy() => View(); // Hướng dẫn mua hàng

        // HỖ TRỢ
        public IActionResult FAQ() => View(); // Câu hỏi thường gặp
        public IActionResult Contact() => View(); // Liên hệ
        public IActionResult ServiceCenter() => View(); // Trung tâm bảo hành

        // ĐĂNG KÝ NHẬN TIN
        [HttpPost]
        [ValidateAntiForgeryToken]
        public IActionResult Subscribe(string email)
        {
            if (string.IsNullOrWhiteSpace(email))
            {
                TempData["NewsletterMessage"] = "Vui lòng nhập email hợp lệ.";
            }
            else
            {
                // TODO: nếu muốn có thể lưu email vào DB ở đây
                TempData["NewsletterMessage"] = "Cảm ơn bạn đã đăng ký nhận tin!";
            }

            // Quay lại trang trước (footer nằm ở mọi trang)
            var referer = Request.Headers["Referer"].ToString();
            if (!string.IsNullOrEmpty(referer))
                return Redirect(referer);

            return RedirectToAction("Index", "Home");
        }
    }
}