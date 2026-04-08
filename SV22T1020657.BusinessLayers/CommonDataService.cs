using SV22T1020657.DataLayers.SQLServer;
using SV22T1020657.Models.Catalog;
using SV22T1020657.Models.Common;
using SV22T1020657.Models.Partner;
using System.Collections.Generic;
using System.Linq;

namespace SV22T1020657.BusinessLayers
{
    public static class CommonDataService
    {
        private static readonly string connectionString = Configuration.ConnectionString;

        /// <summary>
        /// Lấy toàn bộ loại hàng
        /// </summary>
        public static List<Category> ListOfCategories(string searchValue = "")
        {
            var repo = new CategoryRepository(connectionString);
            var input = new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 0,
                SearchValue = searchValue
            };
            return repo.ListAsync(input).Result.DataItems.ToList();
        }

        /// <summary>
        /// Lấy toàn bộ nhà cung cấp (Hàm này đang bị thiếu trong code của bạn)
        /// </summary>
        public static List<Supplier> ListOfSuppliers(string searchValue = "")
        {
            var repo = new SupplierRepository(connectionString);
            var input = new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 0,
                SearchValue = searchValue
            };
            return repo.ListAsync(input).Result.DataItems.ToList();
        }

        /// <summary>
        /// Lấy toàn bộ người giao hàng
        /// </summary>
        public static List<Shipper> ListOfShippers(string searchValue = "")
        {
            var repo = new ShipperRepository(connectionString);
            var input = new PaginationSearchInput()
            {
                Page = 1,
                PageSize = 0,
                SearchValue = searchValue
            };
            return repo.ListAsync(input).Result.DataItems.ToList();
        }
        public static async Task<List<CategoryWithCount>> ListCategoriesWithCountAsync()
        {
            var repo = new CategoryRepository(connectionString);
            var data = await repo.ListCategoriesWithCountAsync();
            return data.ToList();
        }
    }
}