using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using DoAnWebBanDoHo.Data;
using DoAnWebBanDoHo.Models;
using DoAnWebBanDoHo.Services;
using DoAnWebBanDoHo.Areas.Identity.Data;

namespace DoAnWebBanDoHo.Controllers
{
    [Authorize]
    public class CheckoutController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly CartService _cartService;
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly VnPayService _vnPayService;

        public CheckoutController(
            ApplicationDbContext context,
            CartService cartService,
            UserManager<ApplicationUser> userManager,
            VnPayService vnPayService)
        {
            _context = context;
            _cartService = cartService;
            _userManager = userManager;
            _vnPayService = vnPayService;
        }

        public async Task<IActionResult> Index()
        {
            var cartItems = _cartService.GetCartItems();
            if (!cartItems.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng của bạn đang trống. Vui lòng thêm sản phẩm để thanh toán.";
                return RedirectToAction("Index", "Cart");
            }

            var currentUser = await _userManager.GetUserAsync(User);
            var order = new Order
            {
                UserId = currentUser.Id,
                ReceiverName = currentUser.FullName,
                Email = currentUser.Email,
                PhoneNumber = currentUser.PhoneNumber,
                ShippingAddress = currentUser.Address
            };

            ViewBag.CartItems = cartItems;
            ViewBag.CartSubtotal = _cartService.GetCartSubtotal();
            ViewBag.CartTotalPrice = _cartService.GetCartTotalPrice();
            ViewBag.AppliedDiscount = _cartService.GetAppliedDiscount();

            return View(order);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> PlaceOrder([Bind("ReceiverName,PhoneNumber,ShippingAddress,Email,Notes,PaymentMethod")] Order order)
        {
            var cartItems = _cartService.GetCartItems();
            if (!cartItems.Any())
            {
                TempData["ErrorMessage"] = "Giỏ hàng của bạn đang trống. Không thể tạo đơn hàng.";
                return RedirectToAction("Index", "Cart");
            }

            var currentUser = await _userManager.GetUserAsync(User);
            order.UserId = currentUser.Id;

            var appliedDiscount = _cartService.GetAppliedDiscount();

            order.TotalAmount = _cartService.GetCartTotalPrice();
            order.OrderDate = DateTime.Now;
            order.OrderStatus = "Chờ xác nhận";

            if (ModelState.IsValid)
            {
                // Kiểm tra tồn kho
                foreach (var cartItem in cartItems)
                {
                    var productInDb = await _context.Products.FindAsync(cartItem.ProductId);
                    if (productInDb == null || productInDb.StockQuantity < cartItem.Quantity)
                    {
                        TempData["ErrorMessage"] = $"Sản phẩm '{cartItem.ProductName}' không đủ số lượng trong kho.";
                        ViewBag.CartItems = cartItems;
                        ViewBag.CartSubtotal = _cartService.GetCartSubtotal();
                        ViewBag.CartTotalPrice = _cartService.GetCartTotalPrice();
                        ViewBag.AppliedDiscount = appliedDiscount;
                        return View("Index", order);
                    }
                }

                _context.Add(order);
                await _context.SaveChangesAsync();

                // Mã giảm giá
                if (appliedDiscount != null)
                {
                    var discountInDb = await _context.Discounts.FindAsync(appliedDiscount.Id);
                    if (discountInDb != null)
                    {
                        discountInDb.UsedCount++;
                        _context.Update(discountInDb);
                    }
                }

                // Tạo OrderItem & trừ kho
                foreach (var cartItem in cartItems)
                {
                    var orderItem = new OrderItem
                    {
                        OrderId = order.Id,
                        ProductId = cartItem.ProductId,
                        ProductName = cartItem.ProductName,
                        Price = cartItem.Price,
                        DiscountedPrice = cartItem.DiscountedPrice,
                        Quantity = cartItem.Quantity
                    };
                    _context.Add(orderItem);

                    var productToUpdate = await _context.Products.FindAsync(cartItem.ProductId);
                    if (productToUpdate != null)
                    {
                        productToUpdate.StockQuantity -= cartItem.Quantity;
                        _context.Update(productToUpdate);
                    }
                }
                await _context.SaveChangesAsync();

                if (order.PaymentMethod == "Thanh toán VNPAY")
                {
                    order.OrderStatus = "Chờ thanh toán (VNPAY)";
                    _context.Update(order);
                    await _context.SaveChangesAsync();

                    var paymentUrl = _vnPayService.CreatePaymentUrl(order, HttpContext);
                    if (string.IsNullOrEmpty(paymentUrl))
                    {
                        TempData["ErrorMessage"] = "Không tạo được yêu cầu thanh toán VNPAY. Vui lòng chọn phương thức khác.";
                        return RedirectToAction("Index", "Cart");
                    }

                    // Chưa xoá giỏ hàng – chỉ xoá sau khi VNPAY trả về thành công
                    return Redirect(paymentUrl);
                }
                else
                {
                    // COD hoặc chuyển khoản
                    _cartService.ClearCart();
                    _cartService.RemoveDiscount();
                    TempData["SuccessMessage"] = $"Đơn hàng của bạn (#ORD{order.Id}) đã được đặt thành công!";
                    return RedirectToAction("OrderConfirmation", new { orderId = order.Id });
                }
            }

            ViewBag.CartItems = cartItems;
            ViewBag.CartSubtotal = _cartService.GetCartSubtotal();
            ViewBag.CartTotalPrice = _cartService.GetCartTotalPrice();
            ViewBag.AppliedDiscount = appliedDiscount;
            return View("Index", order);
        }

        public async Task<IActionResult> OrderConfirmation(int orderId)
        {
            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
                .FirstOrDefaultAsync(o => o.Id == orderId && o.UserId == _userManager.GetUserId(User));

            if (order == null)
            {
                return NotFound();
            }

            _cartService.RemoveDiscount();
            return View(order);
        }

        // VNPAY redirect sau khi thanh toán
        [AllowAnonymous]
        public async Task<IActionResult> VnPayReturn()
        {
            var query = Request.Query;

            // 1. Kiểm tra chữ ký
            if (!_vnPayService.ValidateReturn(query))
            {
                TempData["ErrorMessage"] = "Chữ ký VNPAY không hợp lệ.";
                return RedirectToAction("Index", "Cart");
            }

            string? vnp_TxnRef = query["vnp_TxnRef"];
            string? vnp_ResponseCode = query["vnp_ResponseCode"];

            if (string.IsNullOrEmpty(vnp_TxnRef) || !int.TryParse(vnp_TxnRef, out int orderId))
                return RedirectToAction("Index", "Home");

            var order = await _context.Orders
                .Include(o => o.OrderItems)
                .FirstOrDefaultAsync(o => o.Id == orderId);

            if (order == null)
                return RedirectToAction("Index", "Home");

            if (vnp_ResponseCode == "00")
            {
                order.OrderStatus = "Đã thanh toán (VNPAY)";
                _context.Update(order);
                await _context.SaveChangesAsync();

                _cartService.ClearCart();
                _cartService.RemoveDiscount();

                TempData["SuccessMessage"] = "Thanh toán VNPAY thành công!";
                return RedirectToAction("OrderConfirmation", new { orderId = order.Id });
            }
            else
            {
                order.OrderStatus = "Thanh toán VNPAY thất bại";
                _context.Update(order);
                await _context.SaveChangesAsync();

                TempData["ErrorMessage"] = "Thanh toán VNPAY thất bại hoặc bị hủy.";
                return RedirectToAction("Index", "Cart");
            }
        }
    }
}