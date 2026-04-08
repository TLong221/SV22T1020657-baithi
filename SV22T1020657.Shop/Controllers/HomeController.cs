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
    public class HomeController : Controller
    {
        private readonly ILogger<HomeController> _logger;

        public HomeController(ILogger<HomeController> logger)
        {
            _logger = logger;
        }

        public IActionResult Index(string searchValue = "", decimal minPrice = 0, decimal maxPrice = 0, int page = 1)
        {
            try
            {
                int pageSize = 20;

                var result = ProductService.ListProducts(page, pageSize, searchValue ?? "", minPrice, maxPrice);

             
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

                ViewBag.SearchValue = searchValue;
                ViewBag.MinPrice = minPrice;
                ViewBag.MaxPrice = maxPrice;
                ViewBag.CurrentPage = page;
                ViewBag.CategoryID = 0;

                return View(mapped);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Lỗi tại HomeController");

                return View(new List<SV22T1020657.Models.Entities.Product>());
            }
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