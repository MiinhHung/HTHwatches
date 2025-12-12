using DoAnWebBanDoHo.Areas.Identity.Data;
using DoAnWebBanDoHo.Data;
using DoAnWebBanDoHo.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering; // Required for SelectList
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

namespace DoAnWebBanDoHo.Controllers
{
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;
        private readonly ApplicationDbContext _context;
        private readonly UserManager<ApplicationUser> _userManager;
        public HomeController(ApplicationDbContext context, UserManager<ApplicationUser> userManager, ILogger<HomeController> logger)
        {
            _logger = logger;
            _context = context;
            _userManager = userManager;
        }

        // Updated Index method to support category filtering, brand, search, and advanced filters
        public async Task<IActionResult> Index(
    int? categoryId,
    int? brandId,
    string? searchTerm,
    string? sortOrder,
    string? gender,
    string? origin)
        {
            // ===== 1. Lọc & sắp xếp cho khu vực sản phẩm chính =====
            ViewData["CategoryId"] = new SelectList(_context.Categories, "Id", "Name", categoryId);
            ViewData["CurrentSearchTerm"] = searchTerm;

            ViewBag.CurrentCategoryId = categoryId;
            ViewBag.CurrentBrandId = brandId;
            ViewBag.SortOrder = sortOrder;
            ViewBag.SelectedGender = gender;
            ViewBag.SelectedOrigin = origin;

            // Query gốc cho danh sách sản phẩm chính (grid phía dưới)
            var productsQuery = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .AsQueryable();

            // Lọc theo Danh mục
            if (categoryId.HasValue && categoryId.Value > 0)
            {
                productsQuery = productsQuery.Where(p => p.CategoryId == categoryId.Value);
            }

            // Lọc theo Thương hiệu
            if (brandId.HasValue && brandId.Value > 0)
            {
                productsQuery = productsQuery.Where(p => p.BrandId == brandId.Value);
            }

            // Lọc theo từ khóa
            if (!string.IsNullOrEmpty(searchTerm))
            {
                productsQuery = productsQuery.Where(p =>
                    p.Name.Contains(searchTerm) ||
                    p.Description.Contains(searchTerm));
            }

            // Lọc theo Giới tính (bỏ "Đôi")
            if (!string.IsNullOrEmpty(gender))
            {
                productsQuery = productsQuery.Where(p => p.Gender == gender);
            }

            // Lọc theo Xuất xứ
            if (!string.IsNullOrEmpty(origin))
            {
                productsQuery = productsQuery.Where(p => p.Origin == origin);
            }

            // Sắp xếp theo giá
            switch (sortOrder)
            {
                case "price_asc":
                    productsQuery = productsQuery
                        .OrderBy(p => (p.DiscountedPrice ?? p.Price));
                    break;

                case "price_desc":
                    productsQuery = productsQuery
                        .OrderByDescending(p => (p.DiscountedPrice ?? p.Price));
                    break;

                default:
                    productsQuery = productsQuery
                        .OrderBy(p => p.Name); // mặc định: theo tên
                    break;
            }

            // Danh sách Giới tính & Xuất xứ duy nhất để fill dropdown filter
            var gendersList = await _context.Products
                .Where(p => !string.IsNullOrEmpty(p.Gender) && p.Gender != "Đôi")
                .Select(p => p.Gender)
                .Distinct()
                .OrderBy(g => g)
                .ToListAsync();

            var originsList = await _context.Products
                .Where(p => !string.IsNullOrEmpty(p.Origin))
                .Select(p => p.Origin)
                .Distinct()
                .OrderBy(o => o)
                .ToListAsync();

            ViewBag.Genders = gendersList;
            ViewBag.Origins = originsList;

            // Danh sách sản phẩm cho grid chính
            var products = await productsQuery.ToListAsync();

            // ===== 2. Dải "Thương hiệu phân phối" =====
            var topBrands = await _context.Brands
                .OrderBy(b => b.Name)
                .ToListAsync();     // lấy hết Brand

            ViewBag.TopBrands = topBrands;

            // ===== 3. 3 khối "Sản phẩm nổi bật theo thương hiệu" (HTH Luxury) =====
            string[] featuredBrandNames = new[] { "Rolex", "Omega", "Patek Philippe","Seiko" };

            var featuredBrands = await _context.Brands
                .Where(b => featuredBrandNames.Contains(b.Name))
                .ToListAsync();

            // Dictionary: BrandId -> Danh sách sản phẩm nổi bật của brand đó
            var featuredBrandProducts = new Dictionary<int, List<Product>>();

            foreach (var fb in featuredBrands)
            {
                var fbProducts = await _context.Products
                    .Where(p => p.BrandId == fb.Id)
                    .Include(p => p.Category)
                    .Include(p => p.Brand)
                    .OrderByDescending(p => p.CreatedDate)   // mới nhất trước
                    .ThenByDescending(p => p.Price)         // giá cao hơn ưu tiên
                    .Take(4)                                // mỗi brand 4 sp
                    .ToListAsync();

                if (fbProducts.Any())
                {
                    featuredBrandProducts[fb.Id] = fbProducts;
                }
            }

            ViewBag.FeaturedBrands = featuredBrands;
            ViewBag.FeaturedBrandProducts = featuredBrandProducts;
            // ===== 4b. Sản phẩm "Bán chạy" =====
            var bestSellersQuery = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Where(p => p.IsBestSeller);

            var bestSellers = await bestSellersQuery
                .OrderByDescending(p => p.CreatedDate)
                .ThenByDescending(p => p.Price)
                .Take(8)
                .ToListAsync();

            // Fallback: nếu chưa gán Bán chạy cho sản phẩm nào, lấy theo logic cũ
            if (!bestSellers.Any())
            {
                bestSellers = await _context.Products
                    .Include(p => p.Category)
                    .Include(p => p.Brand)
                    .OrderByDescending(p => p.CreatedDate)
                    .ThenByDescending(p => p.Price)
                    .Take(8)
                    .ToListAsync();
            }

            ViewBag.BestSellers = bestSellers;

            // Khối "Khuyến mãi / Deal hot"
            var promoProducts = await _context.Products
                .Where(p => p.DiscountedPrice.HasValue && p.DiscountedPrice.Value < p.Price)
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .OrderByDescending(p => p.Price - p.DiscountedPrice.Value)
                .Take(8)
                .ToListAsync();

            ViewBag.PromoProducts = promoProducts;

            // ===== 5. Banner hero (slider trên cùng) =====
            var banners = await _context.Banners
                .Where(b => b.IsActive)
                .OrderBy(b => b.DisplayOrder)
                .ToListAsync();

            ViewBag.Banners = banners;

            // ===== 6. Sản phẩm đã xem gần đây (giữ nguyên logic cũ) =====
            string cookieName = "RecentlyViewedProducts";
            string viewedCookieValue = Request.Cookies[cookieName] ?? "";
            List<int> viewedProductIdsInt = viewedCookieValue
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(int.Parse)
                .ToList();

            List<Product> recentlyViewedProducts = new List<Product>();
            if (viewedProductIdsInt.Any())
            {
                recentlyViewedProducts = await _context.Products
                    .Where(p => viewedProductIdsInt.Contains(p.Id))
                    .Include(p => p.Category)
                    .Include(p => p.Brand)
                    .ToListAsync();

                recentlyViewedProducts = recentlyViewedProducts
                    .OrderBy(p => viewedProductIdsInt.IndexOf(p.Id))
                    .ToList();
            }
            ViewBag.RecentlyViewedProducts = recentlyViewedProducts;

            // Trả về View với Model là danh sách sản phẩm chính
            return View(products);
        }

        public async Task<IActionResult> Shop(

    int? categoryId,
    int? brandId,
    string? searchTerm,
    string? sortOrder,
    string? gender,
    string? origin,
    bool? limited)
        {
            ViewBag.Limited = limited;
            // Lấy danh mục & thương hiệu cho filter bên trái
            var categories = await _context.Categories
                .OrderBy(c => c.Name)
                .ToListAsync();

            var brands = await _context.Brands
                .Where(b => _context.Products.Any(p => p.BrandId == b.Id))
                .OrderBy(b => b.Name)
                .ToListAsync();

            ViewBag.Categories = categories;
            ViewBag.Brands = brands;

            ViewBag.SelectedCategoryId = categoryId;
            ViewBag.SelectedBrandId = brandId;
            ViewBag.SearchTerm = searchTerm;
            ViewBag.SortOrder = sortOrder;
            ViewBag.SelectedGender = gender;
            ViewBag.SelectedOrigin = origin;


            // ===== BANNER CHO TRANG SHOP =====
            string heroTitle = "Bộ sưu tập đồng hồ";
            string heroSubtitle = "Khám phá các mẫu đồng hồ cao cấp theo phong cách của bạn.";
            string heroImageUrl = "/images/shop/banner-default.jpg";   // ảnh mặc định
            string? heroLogoUrl = null;

            // Ưu tiên brand trước nếu có brandId
            if (brandId.HasValue)
            {
                var selectedBrand = brands.FirstOrDefault(b => b.Id == brandId.Value);
                if (selectedBrand != null)
                {
                    heroTitle = selectedBrand.Name;
                    heroSubtitle = $"Bộ sưu tập đồng hồ {selectedBrand.Name} chính hãng tại HTH Luxury.";
                    heroLogoUrl = selectedBrand.LogoUrl;

                    // Map ảnh banner riêng cho từng thương hiệu (bạn tự chuẩn bị file)
                    // Tạo slug từ tên thương hiệu: "Patek Philippe" -> "patek-philippe"
                    string brandSlug = selectedBrand.Name.Trim().ToLower()
                        .Replace(" ", "-")
                        .Replace("&", "")
                        .Replace(".", "")
                        .Replace("é", "e").Replace("ê", "e")
                        .Replace("ô", "o").Replace("ơ", "o").Replace("ư", "u")
                        .Replace("đ", "d");   // xử lý cơ bản dấu tiếng Việt

                    heroImageUrl = $"/images/brand-banners/{brandSlug}.jpg";
                    // Ví dụ: /images/brand-banners/rolex.jpg, /omega.jpg, /patek-philippe.jpg
                   
                }
            }
            // Nếu không có brand, ưu tiên gender
            else if (!string.IsNullOrEmpty(gender))
            {
                if (gender == "Nam")
                {
                    heroTitle = "Đồng hồ Nam";
                    heroSubtitle = "Phong cách mạnh mẽ, sang trọng dành cho nam giới.";
                    heroImageUrl = "/images/shop/banner-men.jpg";
                }
                else if (gender == "Nữ")
                {
                    heroTitle = "Đồng hồ Nữ";
                    heroSubtitle = "Thanh lịch, tinh tế dành cho phái đẹp.";
                    heroImageUrl = "/images/shop/banner-women.jpg";
                }
            }

            // Nếu không có brandId mà có categoryId → banner theo danh mục
            else if (categoryId.HasValue)
            {
                switch (categoryId.Value)
                {
                    case 1:
                        heroTitle = "Đồng hồ Nam";
                        heroSubtitle = "Phong cách mạnh mẽ, sang trọng dành cho nam giới.";
                        heroImageUrl = "/images/shop/banner-men.jpg";
                        break;
                    case 2:
                        heroTitle = "Đồng hồ Nữ";
                        heroSubtitle = "Thanh lịch, tinh tế dành cho phái đẹp.";
                        heroImageUrl = "/images/shop/banner-women.jpg";
                        break;
                    case 4:
                        heroTitle = "Phụ kiện cao cấp";
                        heroSubtitle = "Dây da, hộp, winder và phụ kiện đồng hồ cao cấp.";
                        heroImageUrl = "/images/shop/banner-accessories.jpg";
                        break;
                    default:
                        heroImageUrl = "/images/shop/banner-default.jpg";
                        break;
                }
            }

            ViewBag.ShopHeroTitle = heroTitle;
            ViewBag.ShopHeroSubtitle = heroSubtitle;
            ViewBag.ShopHeroImage = heroImageUrl;
            ViewBag.ShopHeroLogo = heroLogoUrl;



            // ========== QUERY SẢN PHẨM ==========

            var productsQuery = _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .AsQueryable();

            // Lọc theo danh mục
            if (categoryId.HasValue && categoryId.Value > 0)
            {
                productsQuery = productsQuery.Where(p => p.CategoryId == categoryId.Value);
            }

            // Lọc theo thương hiệu
            if (brandId.HasValue && brandId.Value > 0)
            {
                productsQuery = productsQuery.Where(p => p.BrandId == brandId.Value);
            }

            // Lọc theo từ khoá
            if (!string.IsNullOrWhiteSpace(searchTerm))
            {
                productsQuery = productsQuery.Where(p =>
                    p.Name.Contains(searchTerm) ||
                    p.Description.Contains(searchTerm));
            }

            // Lọc theo giới tính
            if (!string.IsNullOrEmpty(gender))
            {
                productsQuery = productsQuery.Where(p => p.Gender == gender);
            }

            // Lọc theo xuất xứ
            if (!string.IsNullOrEmpty(origin))
            {
                productsQuery = productsQuery.Where(p => p.Origin == origin);
            }

            // Lọc phiên bản giới hạn (số lượng từ 1 đến 5)
            if (limited.HasValue && limited.Value)
            {
                productsQuery = productsQuery.Where(p => p.StockQuantity > 0 && p.StockQuantity <= 5);
            }

            // Lấy danh sách giá trị Giới tính / Xuất xứ cho dropdown
            var gendersList = await _context.Products
                .Where(p => !string.IsNullOrEmpty(p.Gender) && p.Gender != "Đôi")
                .Select(p => p.Gender)
                .Distinct()
                .OrderBy(g => g)
                .ToListAsync();

            var originsList = await _context.Products
                .Where(p => !string.IsNullOrEmpty(p.Origin))
                .Select(p => p.Origin)
                .Distinct()
                .OrderBy(o => o)
                .ToListAsync();

            ViewBag.Genders = gendersList;
            ViewBag.Origins = originsList;

            // Sắp xếp
            switch (sortOrder)
            {
                case "price_asc":
                    productsQuery = productsQuery.OrderBy(p => (p.DiscountedPrice ?? p.Price));
                    break;
                case "price_desc":
                    productsQuery = productsQuery.OrderByDescending(p => (p.DiscountedPrice ?? p.Price));
                    break;
                default:
                    productsQuery = productsQuery.OrderBy(p => p.Name);
                    break;
            }

            var products = await productsQuery.ToListAsync();

            return View(products);
        }



        [HttpPost]
        [ValidateAntiForgeryToken]
        [Authorize] // Chỉ người dùng đã đăng nhập mới được post review
        public async Task<IActionResult> AddReview(int productId, int rating, string comment)
        {
            var product = await _context.Products.FindAsync(productId);
            if (product == null)
            {
                return NotFound();
            }

            var user = await _userManager.GetUserAsync(User);
            if (user == null)
            {
                return Challenge(); // Chuyển đến trang đăng nhập
            }

            var review = new ProductReview
            {
                ProductId = productId,
                UserId = user.Id,
                ReviewerName = user.UserName ?? user.Email,
                Rating = rating,
                Comment = comment,
                ReviewDate = DateTime.Now,
                IsApproved = true
            };

            if (rating < 1 || rating > 5)
            {
                TempData["ReviewError"] = "Vui lòng chọn số sao từ 1 đến 5.";
                return RedirectToAction("Details", new { id = productId });
            }

            _context.ProductReviews.Add(review);
            await _context.SaveChangesAsync();

            TempData["ReviewSuccess"] = "Cảm ơn bạn đã gửi đánh giá!";
            return RedirectToAction("Details", new { id = productId });
        }

        public async Task<IActionResult> Details(int id)
        {
            var product = await _context.Products
                .Include(p => p.Category)
                .Include(p => p.Brand)
                .Include(p => p.ProductImages)
                .FirstOrDefaultAsync(p => p.Id == id);

            if (product == null)
            {
                return NotFound();
            }

            // ... sau khi product != null

            // Lấy danh sách đánh giá cho sản phẩm
            var reviews = await _context.ProductReviews
                .Where(r => r.ProductId == id && r.IsApproved)
                .OrderByDescending(r => r.ReviewDate)
                .ToListAsync();
            ViewBag.ProductReviews = reviews;

            // Xác định user hiện tại có quyền đánh giá không
            bool canReview = false;
            bool hasReviewed = false;

            if (User.Identity != null && User.Identity.IsAuthenticated)
            {
                var userId = _userManager.GetUserId(User); // nếu HomeController chưa có UserManager, tí mình thêm

                if (!string.IsNullOrEmpty(userId))
                {
                    // đã từng mua sản phẩm này?
                    canReview = await _context.Orders
                        .Include(o => o.OrderItems)
                        .AnyAsync(o => o.UserId == userId &&
                                       o.OrderItems.Any(oi => oi.ProductId == id));

                    // đã viết review cho sản phẩm này chưa?
                    hasReviewed = await _context.ProductReviews
                        .AnyAsync(r => r.ProductId == id && r.UserId == userId);
                }
            }

            ViewBag.CanReview = canReview;
            ViewBag.HasReviewed = hasReviewed;



            // ===== Lưu sản phẩm đã xem gần đây vào cookie =====
            string cookieName = "RecentlyViewedProducts";
            string existing = Request.Cookies[cookieName] ?? "";
            var ids = existing
                .Split(',', StringSplitOptions.RemoveEmptyEntries)
                .Select(s => int.TryParse(s, out var x) ? x : (int?)null)
                .Where(x => x.HasValue)
                .Select(x => x!.Value)
                .ToList();

            // Đưa ID hiện tại lên đầu, bỏ trùng, giới hạn 10
            ids.Remove(id);
            ids.Insert(0, id);
            if (ids.Count > 10) ids = ids.Take(10).ToList();

            Response.Cookies.Append(cookieName, string.Join(",", ids),
                new CookieOptions
                {
                    Expires = DateTimeOffset.Now.AddDays(7)
                });

            // ===== Sản phẩm liên quan (cùng Brand hoặc cùng Category) =====
            var relatedProducts = await _context.Products
                .Include(p => p.Brand)
                .Include(p => p.Category)
                .Where(p => p.Id != id &&
                       (p.BrandId == product.BrandId || p.CategoryId == product.CategoryId))
                .OrderByDescending(p => p.CreatedDate)
                .Take(4)
                .ToListAsync();

            ViewBag.RelatedProducts = relatedProducts;

            return View(product);
        }

        public IActionResult Privacy()
        {
            return View();
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
        }
    }
}
