using StoreAnalytics.Models;

namespace StoreAnalytics.Services;

public static class StoreAnalyticsService
{
    public static StoreAnalyticsReport BuildReport(
        IEnumerable<Category> categories,
        IEnumerable<Supplier> suppliers,
        IEnumerable<Product> products,
        IEnumerable<Order> orders,
        decimal? minPrice,
        decimal? maxPrice,
        int? categoryId,
        string? searchText,
        int pageNumber,
        int pageSize)
    {
        ArgumentNullException.ThrowIfNull(categories);
        ArgumentNullException.ThrowIfNull(suppliers);
        ArgumentNullException.ThrowIfNull(products);
        ArgumentNullException.ThrowIfNull(orders);

        if (pageNumber < 1)
            throw new ArgumentOutOfRangeException(nameof(pageNumber), "Номер страницы должен быть положительным.");

        if (pageSize < 1)
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Размер страницы должен быть положительным.");

        if (minPrice.HasValue && maxPrice.HasValue && minPrice > maxPrice)
            throw new ArgumentException("Минимальная цена не может быть больше максимальной.");

        List<Product> productList = products.ToList();
        List<Category> categoryList = categories.ToList();
        List<Supplier> supplierList = suppliers.ToList();
        List<Order> orderList = orders.ToList();

        foreach (Product product in productList)
        {
            if (product.Price < 0)
                throw new ArgumentException($"Товар «{product.Name}» имеет отрицательную цену.");

            if (product.StockQuantity < 0)
                throw new ArgumentException($"Товар «{product.Name}» имеет отрицательный остаток.");
        }

        foreach (Order order in orderList)
        {
            foreach (OrderItem item in order.Items)
            {
                if (item.Quantity <= 0)
                    throw new ArgumentException($"В заказе {order.Id} количество товара должно быть положительным.");

                if (item.UnitPrice < 0)
                    throw new ArgumentException($"В заказе {order.Id} цена товара не может быть отрицательной.");
            }
        }

        // AsQueryable() над List<Product> даёт IQueryable<Product>, но это не SQL.
        // Запрос всё равно выполняется в памяти через LINQ to Objects, просто через
        // провайдер и дерево выражений. В базу он не уходит, провайдер другой нужен.
        IQueryable<Product> activeQuery = productList.AsQueryable().Where(p => p.IsActive);

        // AsEnumerable() возвращает обычный IEnumerable<Product> — это уже чистый
        // LINQ to Objects. Минус в том, что провайдер БД (если бы он был) больше
        // не смог бы перевести выражение в SQL, всё считается на клиенте.
        IEnumerable<Product> activeEnumerable = activeQuery.AsEnumerable();

        // Any() — true, товар с остатком 0 есть (Ноутбук ASUS).
        bool hasOutOfStockProducts = productList.Any(p => p.StockQuantity == 0);

        // All() — true, все цены неотрицательные (негатив отсекается ещё валидацией выше).
        bool allPricesAreValid = productList.All(p => p.Price >= 0);

        // FirstOrDefault() — null, товаров дороже 100000 в тестовых данных нет.
        Product? firstExpensiveProduct = productList.FirstOrDefault(p => p.Price > 100000m);

        // Single() — категория с Id = 1 ровно одна, это «Ноутбуки».
        Category firstCategory = categoryList.Single(c => c.Id == 1);

        // Пока просто гасим предупреждения о неиспользуемых переменных.
        _ = hasOutOfStockProducts;
        _ = allPricesAreValid;
        _ = firstExpensiveProduct;
        _ = firstCategory;
        _ = activeQuery;
        _ = activeEnumerable;

        int totalProducts = productList.Count;
        int activeProducts = productList.Count(p => p.IsActive);
        int outOfStockProducts = productList.Count(p => p.StockQuantity == 0);
        decimal totalStockValue = productList.Sum(p => p.Price * p.StockQuantity);

        decimal? averageActiveProductPrice = productList
            .Where(p => p.IsActive)
            .Select(p => (decimal?)p.Price)
            .Average();

        IEnumerable<Product> filteredProducts = productList;

        filteredProducts = filteredProducts.Where(p => p.IsActive);

        if (minPrice.HasValue)
            filteredProducts = filteredProducts.Where(p => p.Price >= minPrice.Value);

        if (maxPrice.HasValue)
            filteredProducts = filteredProducts.Where(p => p.Price <= maxPrice.Value);

        if (categoryId.HasValue)
            filteredProducts = filteredProducts.Where(p => p.CategoryId == categoryId.Value);

        if (!string.IsNullOrWhiteSpace(searchText))
            filteredProducts = filteredProducts.Where(p => p.Name.Contains(searchText, StringComparison.OrdinalIgnoreCase));

        filteredProducts = filteredProducts.Where(p => p.StockQuantity > 0);

        // OrderBy нужен до Skip/Take, потому что они берут по позиции. Без сортировки
        // порядок не гарантирован и страницы могут дублировать или пропускать товары.
        // ThenBy(Id) фиксирует порядок, когда цена и название совпадают — иначе два
        // одинаковых товара могли бы поменяться местами между вызовами.
        // ToList() до фильтров/сортировки/пагинации был бы хуже: материализовал бы
        // весь набор и отсечь лишнее до пагинации уже не получилось бы.
        List<ProductCatalogItem> catalogPage = (
            from product in filteredProducts
            join category in categoryList on product.CategoryId equals category.Id into categoryGroup
            from category in categoryGroup.DefaultIfEmpty()
            join supplier in supplierList on product.SupplierId equals supplier.Id into supplierGroup
            from supplier in supplierGroup.DefaultIfEmpty()
            let categoryName = category is null ? "Неизвестная категория" : category.Name
            let supplierName = supplier is null ? "Не указан" : supplier.Name
            let stockStatus = product.StockQuantity == 0
                ? "Нет в наличии"
                : product.StockQuantity <= 5
                    ? "Мало осталось"
                    : "В наличии"
            select new ProductCatalogItem(
                product.Id,
                product.Name,
                categoryName,
                supplierName,
                product.Price,
                decimal.Round(product.Price * 1.2m, 2, MidpointRounding.AwayFromZero),
                stockStatus,
                product.IsActive))
            .OrderBy(item => item.Price)
            .ThenBy(item => item.Name)
            .ThenBy(item => item.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToList();

        // SelectMany, а не Select: Select дал бы коллекцию коллекций (заказ -> его строки),
        // а SelectMany сразу разворачивает всё в плоскую последовательность строк заказов.
        // Distinct() нужен, чтобы считать именно уникальные заказы, а не строки:
        // один товар может встречаться в нескольких заказах (или несколькими строками).
        // Обычный Join не добавит товар, которого нет ни в одном заказе, поэтому
        // непроданные товары в рейтинг не попадают — для них нужно левое соединение.
        IEnumerable<OrderLine> salesLines = orderList.SelectMany(order =>
            order.Items.Select(item => new OrderLine(
                order.Id,
                order.CreatedAt,
                item.ProductId,
                item.Quantity,
                item.UnitPrice,
                item.Quantity * item.UnitPrice)));

        List<CategoryStockReport> categoriesReport = (
            from category in categoryList
            join product in productList on category.Id equals product.CategoryId into productGroup
            let categoryProducts = productGroup.ToList()
            select new CategoryStockReport(
                category.Name,
                categoryProducts.Count,
                categoryProducts.Count(p => p.IsActive),
                categoryProducts.Count(p => p.StockQuantity > 0),
                categoryProducts.Sum(p => p.StockQuantity),
                categoryProducts.Sum(p => p.Price * p.StockQuantity),
                categoryProducts.Select(p => (decimal?)p.Price).Average(),
                categoryProducts.Select(p => (decimal?)p.Price).Min(),
                categoryProducts.Select(p => (decimal?)p.Price).Max()))
            .OrderBy(report => report.CategoryName)
            .ToList();

        List<ProductSalesReport> topSellingProducts = salesLines
            .Join(
                productList,
                line => line.ProductId,
                product => product.Id,
                (line, product) => new { line, product })
            .GroupBy(x => new { x.product.Id, x.product.Name })
            .Select(g => new ProductSalesReport(
                g.Key.Id,
                g.Key.Name,
                g.Sum(x => x.line.Quantity),
                g.Select(x => x.line.OrderId).Distinct().Count(),
                g.Sum(x => x.line.LineTotal)))
            .OrderByDescending(s => s.Revenue)
            .ThenByDescending(s => s.TotalQuantity)
            .ThenBy(s => s.ProductName)
            .ThenBy(s => s.ProductId)
            .Take(5)
            .ToList();

        return new StoreAnalyticsReport(
            totalProducts,
            activeProducts,
            outOfStockProducts,
            totalStockValue,
            averageActiveProductPrice,
            catalogPage,
            categoriesReport,
            topSellingProducts);
    }

    private sealed record OrderLine(
        int OrderId,
        DateTime OrderDate,
        int ProductId,
        int Quantity,
        decimal UnitPrice,
        decimal LineTotal);
}
