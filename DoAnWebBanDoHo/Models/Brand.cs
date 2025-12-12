using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace DoAnWebBanDoHo.Models
{
    public class Brand
    {
        public int Id { get; set; }

        [Required, StringLength(100)]
        [Display(Name = "Thương hiệu")]
        public string Name { get; set; }

        [StringLength(100)]
        [Display(Name = "Quốc gia")]
        public string? Country { get; set; }

        [StringLength(500)]
        [Display(Name = "Mô tả")]
        public string? Description { get; set; }

        [StringLength(300)]
        [Display(Name = "Logo / Ảnh")]
        public string? LogoUrl { get; set; }

        // Navigation: 1 thương hiệu có nhiều sản phẩm
        public ICollection<Product>? Products { get; set; }
    }
}