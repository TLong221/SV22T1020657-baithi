using Dapper;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using SV22T1020657.Admin.AppCodes;
using SV22T1020657.BusinessLayers;
using SV22T1020657.DataLayers;
using SV22T1020657.DataLayers.SQLServer;
using SV22T1020657.Models.Catalog;
using SV22T1020657.Models.Common;

namespace SV22T1020657.Admin.Controllers
{
    [Authorize]
    public class ProductController : Controller
    {
        private const string PRODUCT_SEARCH = "ProductSearchInput";

        /// <summary>
        /// Trang chủ: Hiển thị form tìm kiếm và thiết lập session mặc định
        /// </summary>
        public IActionResult Index()
        {
 
            var input = ApplicationContext.GetSessionData<ProductSearchInput>(PRODUCT_SEARCH);
            if (input == null)
            {
                input = new ProductSearchInput()
                {
                    Page = 1,
                    PageSize = ApplicationContext.PageSize,
                    SearchValue = "",
                    CategoryID = 0,
                    SupplierID = 0,
                    MinPrice = 0,
                    MaxPrice = 0
                };
            }
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);



            ViewBag.Categories = SV22T1020657.BusinessLayers.CommonDataService.ListOfCategories("");

            ViewBag.Suppliers = SV22T1020657.BusinessLayers.CommonDataService.ListOfSuppliers("");

            return View(input);
        }

        /// <summary>
        /// Thực hiện tìm kiếm (AJAX)
        /// </summary>
        public async Task<IActionResult> Search(ProductSearchInput input)
        {
            var result = await CatalogDataService.ListProductsAsync(input);
            ApplicationContext.SetSessionData(PRODUCT_SEARCH, input);
            return PartialView("Search", result);
        }

        /// <summary>
        /// Form thêm mới mặt hàng
        /// </summary>
        public async Task<IActionResult> Create()
        {
            ViewBag.Title = "Bổ sung mặt hàng";

            
            ViewBag.Categories = await CatalogDataService.ListCategoriesAsync();
            ViewBag.Suppliers = await CatalogDataService.ListSuppliersAsync();

            var model = new Product() { ProductID = 0, Photo = "noproduct.png" };
            return View("Edit", model);
        }

        /// <summary>
        /// Form cập nhật thông tin mặt hàng (bao gồm hiển thị list ảnh và thuộc tính)
        /// </summary>
        public async Task<IActionResult> Edit(int id)
        {
            ViewBag.Title = "Cập nhật thông tin mặt hàng";
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null)
                return RedirectToAction("Index");

         
            ViewBag.Categories = await CatalogDataService.ListCategoriesAsync();
            ViewBag.Suppliers = await CatalogDataService.ListSuppliersAsync();

            return View(model);
        }

        /// <summary>
        /// Lưu dữ liệu mặt hàng (Thêm hoặc Cập nhật)
        /// </summary>
        [HttpPost]
        public async Task<IActionResult> SaveData(Product data, IFormFile? uploadPhoto, bool IsDeletePhoto = false) // Sửa deletePhoto thành IsDeletePhoto
        {
            try
            {

                var oldProduct = data.ProductID > 0 ? await CatalogDataService.GetProductAsync(data.ProductID) : null;
                string folderPath = Path.Combine(ApplicationContext.WWWRootPath, "images/products");

                if (uploadPhoto != null)
                {
                    
                    var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                    if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);
                    var filePath = Path.Combine(folderPath, fileName);
                    using (var stream = new FileStream(filePath, FileMode.Create))
                    {
                        await uploadPhoto.CopyToAsync(stream);
                    }
                    data.Photo = fileName;
                }
                else if (IsDeletePhoto)
                {
                   
                    data.Photo = "noproduct.png"; 
                }
                else
                {
                   
                    data.Photo = oldProduct != null ? oldProduct.Photo : "noproduct.png";
                }

                if (data.ProductID == 0)
                {
                    await CatalogDataService.AddProductAsync(data);
                    return RedirectToAction("Index");
                }
                else
                {
                   
                    await CatalogDataService.UpdateProductAsync(data);
                    return RedirectToAction("Index");
                }
            }
            catch (Exception ex)
            {
                // Xử lý lỗi...
                return View("Edit", data);
            }
        }

        /// <summary>
        /// Xóa mặt hàng
        /// </summary>
        public async Task<IActionResult> Delete(int id)
        {
            if (Request.Method == "POST")
            {
                await CatalogDataService.DeleteProductAsync(id);
                return RedirectToAction("Index");
            }
            var model = await CatalogDataService.GetProductAsync(id);
            if (model == null) return RedirectToAction("Index");
            return View(model);
        }

        

        public IActionResult CreatePhoto(int id)
        {
            ViewBag.Title = "Bổ sung hình ảnh";
            var model = new ProductPhoto() { PhotoID = 0, ProductID = id, DisplayOrder = 1 };
            return View("EditPhoto", model);
        }

        public async Task<IActionResult> EditPhoto(int id, long photoId)
        {
            ViewBag.Title = "Cập nhật hình ảnh";
            var model = await CatalogDataService.GetPhotoAsync(photoId);
            if (model == null) return RedirectToAction("Edit", new { id });
            return View("EditPhoto", model);
        }

        [HttpPost]
        public async Task<IActionResult> SavePhoto(ProductPhoto data, IFormFile? uploadPhoto)
        {
            if (uploadPhoto != null)
            {
          
                if (data.PhotoID > 0)
                {
                    var oldData = await CatalogDataService.GetPhotoAsync(data.PhotoID);
                    if (oldData != null && !string.IsNullOrEmpty(oldData.Photo))
                    {
                        var oldFilePath = Path.Combine(ApplicationContext.WWWRootPath, "images/products", oldData.Photo);
                        if (System.IO.File.Exists(oldFilePath)) System.IO.File.Delete(oldFilePath);
                    }
                }

                var fileName = $"{Guid.NewGuid()}{Path.GetExtension(uploadPhoto.FileName)}";
                var folderPath = Path.Combine(ApplicationContext.WWWRootPath, "images/products");
                if (!Directory.Exists(folderPath)) Directory.CreateDirectory(folderPath);

                var filePath = Path.Combine(folderPath, fileName);
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await uploadPhoto.CopyToAsync(stream);
                }
                data.Photo = fileName;
            }

            // Kiểm tra dữ liệu (Giữ nguyên)
            if (data.DisplayOrder < 1)
                ModelState.AddModelError(nameof(data.DisplayOrder), "Thứ tự hiển thị phải >= 1");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.PhotoID == 0 ? "Bổ sung hình ảnh" : "Thay đổi hình ảnh";
                return View("EditPhoto", data);
            }

            if (data.PhotoID == 0) await CatalogDataService.AddPhotoAsync(data);
            else await CatalogDataService.UpdatePhotoAsync(data);

            return RedirectToAction("Edit", new { id = data.ProductID });
        }

        public async Task<IActionResult> DeletePhoto(int id, long photoId)
        {
            var photoData = await CatalogDataService.GetPhotoAsync(photoId);
            if (photoData != null && !string.IsNullOrEmpty(photoData.Photo))
            {
                try
                {
                    var filePath = Path.Combine(ApplicationContext.WWWRootPath, "images/products", photoData.Photo);
                    if (System.IO.File.Exists(filePath))
                    {
                      
                        if (photoData.Photo != "noproduct.png")
                            System.IO.File.Delete(filePath);
                    }
                }
                catch {  }
            }

            await CatalogDataService.DeletePhotoAsync(photoId);
            return RedirectToAction("Edit", new { id });
        }



        public async Task<IActionResult> CreateAttribute(int id) // id là ProductID
        {
            ViewBag.Title = "Bổ sung thuộc tính cho mặt hàng";
            var model = new ProductAttribute()
            {
                AttributeID = 0,
                ProductID = id,
                DisplayOrder = 1
            };
            return View("EditAttribute", model); // Phải trả về View EditAttribute
        }

        public async Task<IActionResult> EditAttribute(int id, long attributeId)
        {
            ViewBag.Title = "Cập nhật thuộc tính mặt hàng";
            var model = await CatalogDataService.GetAttributeAsync(attributeId);
            if (model == null) return RedirectToAction("Edit", new { id });

            return View("EditAttribute", model); // Phải trả về View EditAttribute
        }


        [HttpPost]
        public async Task<IActionResult> SaveAttribute(ProductAttribute data)
        {
            if (string.IsNullOrWhiteSpace(data.AttributeName))
                ModelState.AddModelError(nameof(data.AttributeName), "Tên thuộc tính không được để trống");

            if (string.IsNullOrWhiteSpace(data.AttributeValue))
                ModelState.AddModelError(nameof(data.AttributeValue), "Giá trị thuộc tính không được để trống");

            if (!ModelState.IsValid)
            {
                ViewBag.Title = data.AttributeID == 0 ? "Bổ sung thuộc tính" : "Cập nhật thuộc tính";
                return View("EditAttribute", data);
            }

            if (data.AttributeID == 0) await CatalogDataService.AddAttributeAsync(data);
            else await CatalogDataService.UpdateAttributeAsync(data);

            return RedirectToAction("Edit", new { id = data.ProductID });
        }
        public async Task<IActionResult> DeleteAttribute(int id, long attributeId)
        {
            await CatalogDataService.DeleteAttributeAsync(attributeId);
            return RedirectToAction("Edit", new { id });
        }
    }
}