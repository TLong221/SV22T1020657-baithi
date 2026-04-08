using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SV22T1020657.BusinessLayers;
using SV22T1020657.Shop.Models;
using System.Diagnostics;
using System.Linq;
using SV22T1020657.DataLayers.SQLServer; 
using SV22T1020657.Models.Catalog;      

namespace SV22T1020657.Shop.Controllers
{
    [Authorize]
    public class ProductController : Controller
    {
        private readonly ILogger<ProductController> _logger;

        public ProductController(ILogger<ProductController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index(int categoryID = 0, string searchValue = "", decimal minPrice = 0, decimal maxPrice = 0, int page = 1)
        {
            try
            {
                int pageSize = 20;
                searchValue = searchValue ?? "";

                var result = ProductService.ListProducts(page, pageSize, searchValue, minPrice, maxPrice, categoryID);

                var mapped = result.Select(p => new SV22T1020657.Models.Entities.Product
                {
                    ProductId = p.ProductID,
                    ProductName = p.ProductName,
                    Photo = p.Photo,
                    Price = p.Price
                }).ToList();

                var repo = new CategoryRepository(Configuration.ConnectionString);
                var categories = repo.ListCategoriesWithCountAsync().Result;

                ViewBag.CategoriesWithCount = categories;
                ViewBag.CategoryID = categoryID;
                ViewBag.SearchValue = searchValue;

                ViewBag.MinPrice = minPrice > 0 ? minPrice : (decimal?)null;
                ViewBag.MaxPrice = maxPrice > 0 ? maxPrice : (decimal?)null;

                ViewBag.CurrentPage = page;

                return View(mapped);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi khi tải danh sách sản phẩm");
                return View(new List<SV22T1020657.Models.Entities.Product>());
            }
        }

        public IActionResult Details(int id)
        {
            var p = ProductService.GetProduct(id);

            if (p == null)
                return RedirectToAction("Index");

            var product = new SV22T1020657.Models.Entities.Product
            {
                ProductId = p.ProductID,
                ProductName = p.ProductName,
                Photo = p.Photo,
                Price = p.Price
            };

      
            var repo = new CategoryRepository(Configuration.ConnectionString);
            var categories = repo.ListCategoriesWithCountAsync().Result;

            ViewBag.CategoriesWithCount = categories;

            return View(product);
        }

        [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
        public IActionResult Error()
        {
            return View(new ErrorViewModel
            {
                RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier
            });
        }
    }
}