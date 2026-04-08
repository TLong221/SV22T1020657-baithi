using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using SV22T1020657.DataLayers.Interfaces;
using SV22T1020657.Models;
using SV22T1020657.Models.Common;
using SV22T1020657.Models.Entities;
using SV22T1020657.Models.Sales;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;


using SalesOrder = SV22T1020657.Models.Sales.Order;
using SalesOrderDetail = SV22T1020657.Models.Sales.OrderDetail;
using SalesStatus = SV22T1020657.Models.Sales.OrderStatusEnum;

public class OrderController : Controller
{
    private readonly IOrderRepository _orderRepository;

    public OrderController(IOrderRepository orderRepository)
    {
        _orderRepository = orderRepository;
    }

    /// <summary>
    /// Xử lý đặt mua hàng từ giỏ hàng
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken] 
    public async Task<IActionResult> Create(string address, string phone)
    {
      
        var cart = HttpContext.Session.GetObjectFromJson<List<CartItem>>("Cart");
        if (cart == null || !cart.Any())
        {
            TempData["ErrorMessage"] = "Giỏ hàng trống, vui lòng chọn sản phẩm trước khi đặt hàng.";
            return RedirectToAction("Index", "Cart");
        }

        
        string userIdStr = HttpContext.Session.GetString("UserId") ?? "";
        if (string.IsNullOrEmpty(userIdStr))
        {
            return RedirectToAction("Login", "Account");
        }

        
        if (string.IsNullOrWhiteSpace(address) || string.IsNullOrWhiteSpace(phone))
        {
            TempData["ErrorMessage"] = "Vui lòng nhập đầy đủ Địa chỉ và Số điện thoại nhận hàng.";
            return RedirectToAction("Index", "Cart");
        }

        try
        {
            int customerId = int.Parse(userIdStr);

           
            var salesOrder = new SalesOrder
            {
                OrderTime = DateTime.Now,
                CustomerID = customerId,
                DeliveryProvince = "",
                DeliveryAddress = $"{address} (SĐT: {phone})", 
                Status = (SalesStatus)1 
            };

           
            int orderId = await _orderRepository.AddAsync(salesOrder);

            if (orderId > 0)
            {
               
                foreach (var item in cart)
                {
                    var detail = new SalesOrderDetail
                    {
                        OrderID = orderId,
                        ProductID = item.ProductId,
                        Quantity = item.Quantity,
                        SalePrice = item.Price
                    };
                    await _orderRepository.AddDetailAsync(detail);
                }

                
                HttpContext.Session.Remove("Cart");
                TempData["SuccessMessage"] = "Chúc mừng! Đơn hàng của bạn đã được tiếp nhận.";
                return RedirectToAction("MyOrders");
            }
            else
            {
                TempData["ErrorMessage"] = "Hệ thống không thể tạo đơn hàng. Vui lòng thử lại sau.";
            }
        }
        catch (Exception ex)
        {
         
            TempData["ErrorMessage"] = "Lỗi xác thực khách hàng: " + ex.Message;
        }

        return RedirectToAction("Index", "Cart");
    }

    /// <summary>
    /// Trang danh sách đơn hàng đã mua của khách hàng
    /// </summary>
    public async Task<IActionResult> MyOrders()
    {
        string userIdStr = HttpContext.Session.GetString("UserId") ?? "";
        if (string.IsNullOrEmpty(userIdStr))
            return RedirectToAction("Login", "Account");

        int currentUserId = int.Parse(userIdStr);

      
        var input = new OrderSearchInput { Page = 1, PageSize = 100, SearchValue = "" };
        var result = await _orderRepository.ListAsync(input);

        var myDataItems = result.DataItems
                                .Where(x => x.CustomerID == currentUserId)
                                .OrderByDescending(x => x.OrderTime)
                                .ToList();

        foreach (var item in myDataItems)
        {
            var details = await _orderRepository.ListDetailsAsync(item.OrderID);
            ViewData["Details_" + item.OrderID] = details;
        }

        return View(myDataItems);
    }

    /// <summary>
    /// Xem chi tiết cụ thể một đơn hàng 
    /// </summary>
    public async Task<IActionResult> Details(int id)
    {
        var order = await _orderRepository.GetAsync(id);
        if (order == null) return NotFound();

        string userIdStr = HttpContext.Session.GetString("UserId") ?? "";
        if (string.IsNullOrEmpty(userIdStr) || order.CustomerID != int.Parse(userIdStr))
        {
            return RedirectToAction("Login", "Account");
        }

        ViewBag.OrderDetails = await _orderRepository.ListDetailsAsync(id);
        return View(order);
    }
    /// <summary>
    /// 
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> History()
    {
        string userIdStr = HttpContext.Session.GetString("UserId") ?? "";
        if (string.IsNullOrEmpty(userIdStr))
            return RedirectToAction("Login", "Account");

        int currentUserId = int.Parse(userIdStr);

        var input = new OrderSearchInput { Page = 1, PageSize = 100, SearchValue = "" };
        var result = await _orderRepository.ListAsync(input);

        var myDataItems = result.DataItems
                                .Where(x => x.CustomerID == currentUserId)
                                .OrderByDescending(x => x.OrderTime)
                                .ToList();

      
        foreach (var item in myDataItems)
        {
            var details = await _orderRepository.ListDetailsAsync(item.OrderID);
            ViewData["Details_" + item.OrderID] = details;
        }

        
        return View(myDataItems);
    }
}