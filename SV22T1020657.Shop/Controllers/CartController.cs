using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using SV22T1020657.BusinessLayers;
using SV22T1020657.Models.Entities;
using System.Linq;

namespace SV22T1020657.Shop.Controllers
{
    public class CartController : Controller
    {
        private List<CartItem> GetCart()
        {
            var session = HttpContext.Session.GetString("Cart");
            if (!string.IsNullOrEmpty(session))
                return JsonSerializer.Deserialize<List<CartItem>>(session) ?? new List<CartItem>();

            return new List<CartItem>();
        }

        private void SaveCart(List<CartItem> cart)
        {
            HttpContext.Session.SetString("Cart", JsonSerializer.Serialize(cart));
        }

        [HttpPost]
        public IActionResult AddToCart(int productId, int quantity)
        {
            var cart = GetCart();

            var product = ProductService.GetProduct(productId); 

            if (product == null)
                return Json(new { success = false });

            var item = cart.FirstOrDefault(p => p.ProductId == productId);

            if (item != null)
            {
                item.Quantity += quantity;
            }
            else
            {
                cart.Add(new CartItem
                {
                    ProductId = product.ProductID,
                    ProductName = product.ProductName,
                    Photo = product.Photo,
                    Price = product.Price,
                    Quantity = quantity
                });
            }

            SaveCart(cart);

            return Json(new
            {
                success = true,
                count = cart.Sum(x => x.Quantity)
            });
        }

        [HttpGet]
        public IActionResult GetCartCount()
        {
            var cart = GetCart();
            return Json(cart.Sum(x => x.Quantity));
        }

        public IActionResult Index()
        {
            var cart = GetCart();
            return View(cart);
        }

        public IActionResult Remove(int id)
        {
            var cart = GetCart();
            cart.RemoveAll(p => p.ProductId == id);
            SaveCart(cart);
            return RedirectToAction("Index");
        }
        [HttpPost]
        public IActionResult UpdateQuantity(int productId, int quantity)
        {
            var cart = GetCart();

            var item = cart.FirstOrDefault(p => p.ProductId == productId);
            if (item == null)
                return Json(new { success = false });

            if (quantity <= 0)
            {
                cart.RemoveAll(p => p.ProductId == productId);
            }
            else
            {
                item.Quantity = quantity;
            }

            SaveCart(cart);

            return Json(new
            {
                success = true,
                total = cart.Sum(x => x.Price * x.Quantity),
                count = cart.Sum(x => x.Quantity)
            });
        }
        [HttpPost]
        public IActionResult ClearCart()
        {
            var cart = GetCart();
            cart.Clear();
            SaveCart(cart);
            return Json(new { success = true, cartCount = 0 });
        }
    }
}