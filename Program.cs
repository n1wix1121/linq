using StoreAnalytics.Data;
using StoreAnalytics.Models;
using StoreAnalytics.Services;

List<Category> categories = TestDataFactory.CreateCategories();
List<Supplier> suppliers = TestDataFactory.CreateSuppliers();
List<Product> products = TestDataFactory.CreateProducts();
List<Order> orders = TestDataFactory.CreateOrders();

StoreAnalyticsReport report = StoreAnalyticsService.BuildReport(
    categories,
    suppliers,
    products,
    orders,
    minPrice: null,
    maxPrice: null,
    categoryId: null,
    searchText: null,
    pageNumber: 1,
    pageSize: 5);

PrintReport(report);

StoreAnalyticsReport page2 = StoreAnalyticsService.BuildReport(
    categories,
    suppliers,
    products,
    orders,
    minPrice: null,
    maxPrice: null,
    categoryId: null,
    searchText: null,
    pageNumber: 2,
    pageSize: 5);

Console.WriteLine();
Console.WriteLine("CatalogPage (страница 2):");

foreach (ProductCatalogItem item in page2.CatalogPage)
{
    Console.WriteLine($"{item.Id} | {item.Name}");
}

StoreAnalyticsReport filtered = StoreAnalyticsService.BuildReport(
    categories,
    suppliers,
    products,
    orders,
    minPrice: 25000m,
    maxPrice: 52000m,
    categoryId: 1,
    searchText: "ноут",
    pageNumber: 1,
    pageSize: 10);

Console.WriteLine();
Console.WriteLine("CatalogPage (категория 1, цена 25000-52000, поиск 'ноут'):");

foreach (ProductCatalogItem item in filtered.CatalogPage)
{
    Console.WriteLine($"{item.Id} | {item.Name}");
}

Console.WriteLine();
Console.WriteLine("Отложенное выполнение:");

IEnumerable<Product> deferredQuery = products.Where(p => p.IsActive);

Console.WriteLine($"До добавления товара: {deferredQuery.Count()}");

products.Add(new Product(21, "Новый ноутбук", 1, 1, 70000m, 4, true, new DateTime(2026, 3, 1)));

Console.WriteLine($"После добавления товара: {deferredQuery.Count()}");

List<Product> snapshot = deferredQuery.ToList();

products.Add(new Product(22, "Ещё один ноутбук", 1, 1, 71000m, 2, true, new DateTime(2026, 3, 2)));

Console.WriteLine($"Снимок остался: {snapshot.Count}");

IQueryable<Product> queryable = products.AsQueryable().Where(p => p.IsActive);

Console.WriteLine();
Console.WriteLine($"IQueryable.Count(): {queryable.Count()}");
Console.WriteLine("AsQueryable() над List<Product> не создаёт SQL-запрос и не переносит обработку в базу.");
Console.WriteLine("AsEnumerable() переключает обработку на LINQ to Objects в памяти.");
// deferredQuery ещё смотрит на products, поэтому вырос до 20. snapshot был
// снят через ToList() до добавления товара 22, поэтому остался 19.
Console.WriteLine("Разница deferredQuery и snapshot после мутации исходного списка:");
Console.WriteLine($"deferredQuery: {deferredQuery.Count()}, snapshot: {snapshot.Count}");

var priceGroups = products
    .GroupBy(p => new
    {
        p.CategoryId,
        LowerBound = decimal.Floor(p.Price / 500m) * 500m
    })
    .OrderBy(g => g.Key.CategoryId)
    .ThenBy(g => g.Key.LowerBound)
    .Select(g => new
    {
        g.Key.CategoryId,
        g.Key.LowerBound,
        UpperBound = g.Key.LowerBound + 500m,
        Count = g.Count()
    })
    .ToList();

Console.WriteLine();
Console.WriteLine("Группировка по категории и диапазону цен (шаг 500):");

foreach (var group in priceGroups)
{
    Console.WriteLine($"категория {group.CategoryId}: {group.LowerBound:F0} - {group.UpperBound:F0} => {group.Count}");
}

static void PrintReport(StoreAnalyticsReport report)
{
    Console.WriteLine($"TotalProducts: {report.TotalProducts}");
    Console.WriteLine($"ActiveProducts: {report.ActiveProducts}");
    Console.WriteLine($"OutOfStockProducts: {report.OutOfStockProducts}");
    Console.WriteLine($"TotalStockValue: {report.TotalStockValue:F2}");
    Console.WriteLine($"AverageActiveProductPrice: {report.AverageActiveProductPrice?.ToString("F2") ?? "null"}");

    Console.WriteLine();
    Console.WriteLine("CatalogPage (страница 1, 5 товаров):");

    foreach (ProductCatalogItem item in report.CatalogPage)
    {
        Console.WriteLine($"{item.Id} | {item.Name} | {item.CategoryName} | {item.SupplierName} | {item.Price:F2} | {item.PriceWithTax:F2} | {item.StockStatus}");
    }

    Console.WriteLine();
    Console.WriteLine("Categories:");

    foreach (CategoryStockReport category in report.Categories)
    {
        Console.WriteLine($"{category.CategoryName} | товаров {category.ProductCount} | активных {category.ActiveProductCount} | в наличии {category.InStockProductCount} | остаток {category.TotalStockQuantity} | стоимость {category.TotalStockValue:F2} | средняя {category.AveragePrice?.ToString("F2") ?? "null"} | min {category.MinPrice?.ToString("F2") ?? "null"} | max {category.MaxPrice?.ToString("F2") ?? "null"}");
    }

    Console.WriteLine();
    Console.WriteLine("TopSellingProducts:");

    foreach (ProductSalesReport sale in report.TopSellingProducts)
    {
        Console.WriteLine($"{sale.ProductId} | {sale.ProductName} | шт {sale.TotalQuantity} | заказов {sale.OrdersCount} | выручка {sale.Revenue:F2}");
    }
}
