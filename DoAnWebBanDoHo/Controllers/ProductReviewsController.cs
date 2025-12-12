using DoAnWebBanDoHo.Areas.Identity.Data;
using DoAnWebBanDoHo.Data;
using DoAnWebBanDoHo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DoAnWebBanDoHo.Controllers
{
    [Authorize] // bắt buộc đăng nhập
    public class ProductReviewsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public ProductReviewsController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // POST: /ProductReviews/Create
        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(int productId, int rating, string? comment)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return RedirectToAction("Login", "Account");
            }

            // Kiểm tra đã từng mua sản phẩm này chưa
            bool hasOrdered = await _context.Orders
                .Include(o => o.OrderItems)
                .AnyAsync(o => o.UserId == user.Id &&
                               o.OrderItems.Any(oi => oi.ProductId == productId));

            if (!hasOrdered)
            {
                TempData["ErrorMessage"] = "Bạn cần mua sản phẩm này trước khi đánh giá.";
                return RedirectToAction("Details", "Home", new { id = productId });
            }

            // Nếu đã có review trước đó, có thể update hoặc chặn
            var existing = await _context.ProductReviews
                .FirstOrDefaultAsync(r => r.ProductId == productId && r.UserId == user.Id);

            if (existing != null)
            {
                existing.Rating = rating;
                existing.Comment = comment;
                existing.ReviewDate = DateTime.Now;
                _context.Update(existing);
            }
            else
            {
                var review = new ProductReview
                {
                    ProductId = productId,
                    UserId = user.Id,
                    ReviewerName = user.FullName ?? user.UserName ?? "Khách hàng",
                    Rating = rating,
                    Comment = comment,
                    IsApproved = true
                };
                _context.ProductReviews.Add(review);
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Cảm ơn bạn đã đánh giá sản phẩm.";
            return RedirectToAction("Details", "Home", new { id = productId });
        }
    }
}