using DoAnWebBanDoHo.Areas.Identity.Data;
using DoAnWebBanDoHo.Data;
using DoAnWebBanDoHo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Collections.Generic;
namespace DoAnWebBanDoHo.Controllers
{
    [Authorize] // bắt buộc đăng nhập
    public class OrdersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;

        public OrdersController(ApplicationDbContext context, UserManager<ApplicationUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        // GET: /Orders/MyOrders - danh sách đơn hàng của user hiện tại
        public async Task<IActionResult> MyOrders()
        {
            var userId = _userManager.GetUserId(User);

            var orders = await _context.Orders
                .Where(o => o.UserId == userId)
                .OrderByDescending(o => o.OrderDate)
                .ToListAsync();

            return View(orders);
        }

        // GET: /Orders/Details/5 - chi tiết 1 đơn hàng (chỉ cho owner xem)
        public async Task<IActionResult> Details(int id)
        {
            var userId = _userManager.GetUserId(User);

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == id && o.UserId == userId);

            if (order == null)
            {
                return NotFound();
            }

            return View(order);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Manage(string statusFilter)
        {
            var query = _context.Orders
                .Include(o => o.User)
                .OrderByDescending(o => o.OrderDate)
                .AsQueryable();

            if (!string.IsNullOrEmpty(statusFilter) && statusFilter != "Tất cả")
            {
                query = query.Where(o => o.OrderStatus == statusFilter);
            }

            var orders = await query.ToListAsync();

            ViewBag.StatusFilter = statusFilter;
            ViewBag.StatusList = new List<string>
    {
        "Tất cả",
        "Chờ xác nhận",
        "Đang xử lý",
        "Đang giao",
        "Hoàn thành",
        "Đã hủy"
    };

            return View(orders);
        }

        [Authorize(Roles = "Admin")]
        public async Task<IActionResult> Edit(int id)
        {
            var order = await _context.Orders
                .Include(o => o.User)
                .FirstOrDefaultAsync(o => o.Id == id);

            if (order == null) return NotFound();

            ViewBag.StatusList = new List<string>
    {
        "Chờ xác nhận",
        "Đang xử lý",
        "Đang giao",
        "Hoàn thành",
        "Đã hủy"
    };

            return View(order);
        }

        [HttpPost]
        [Authorize(Roles = "Admin")]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, string orderStatus, string? notes)
        {
            var order = await _context.Orders.FindAsync(id);
            if (order == null) return NotFound();

            order.OrderStatus = orderStatus;
            order.Notes = notes;
            _context.Update(order);
            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Cập nhật trạng thái đơn hàng thành công.";

            return RedirectToAction(nameof(Manage));
        }


    }
}