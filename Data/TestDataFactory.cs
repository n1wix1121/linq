using StoreAnalytics.Models;

namespace StoreAnalytics.Data;

public static class TestDataFactory
{
    public static List<Category> CreateCategories()
    {
        return
        [
            new(1, "Ноутбуки"),
            new(2, "Смартфоны"),
            new(3, "Аксессуары"),
            new(4, "Мониторы"),
            new(5, "Планшеты"),
            new(6, "Умный дом")
        ];
    }

    public static List<Supplier> CreateSuppliers()
    {
        return
        [
            new(1, "ТехноМир", 4.5m),
            new(2, "Электрон-Плюс", 4.2m),
            new(3, "ГаджетСтор", 3.9m),
            new(4, "МегаДиск", 4.7m),
            new(5, "СмартЛайн", 4.1m),
            new(6, "БезТоваров", 3.0m)
        ];
    }

    public static List<Product> CreateProducts()
    {
        return
        [
            new(1, "Ноутбук Acer", 1, 1, 45000m, 10, true, new DateTime(2026, 1, 1)),
            new(2, "Ноутбук Lenovo", 1, 2, 52000m, 5, true, new DateTime(2026, 1, 2)),
            new(3, "Ноутбук HP", 1, 1, 52000m, 3, true, new DateTime(2026, 1, 3)),
            new(4, "Ноутбук ASUS", 1, null, 48000m, 0, true, new DateTime(2026, 1, 4)),
            new(5, "Смартфон Samsung", 2, 3, 30000m, 15, true, new DateTime(2026, 1, 5)),
            new(6, "Смартфон Xiaomi", 2, 2, 20000m, 20, true, new DateTime(2026, 1, 6)),
            new(7, "Смартфон Apple", 2, 4, 90000m, 4, true, new DateTime(2026, 1, 7)),
            new(8, "Смартфон Realme", 2, 3, 15000m, 0, false, new DateTime(2026, 1, 8)),
            new(9, "Мышь Logitech", 3, 5, 2500m, 50, true, new DateTime(2026, 1, 9)),
            new(10, "Клавиатура Defender", 3, 5, 2500m, 30, true, new DateTime(2026, 1, 10)),
            new(11, "Коврик", 3, 1, 500m, 100, true, new DateTime(2026, 1, 11)),
            new(12, "Наушники Sony", 3, 3, 12000m, 8, true, new DateTime(2026, 1, 12)),
            new(13, "Монитор LG", 4, 2, 25000m, 6, true, new DateTime(2026, 1, 13)),
            new(14, "Монитор Dell", 4, 4, 35000m, 2, true, new DateTime(2026, 1, 14)),
            new(15, "Монитор Samsung", 4, 1, 25000m, 0, true, new DateTime(2026, 1, 15)),
            new(16, "Планшет Samsung", 5, 3, 28000m, 7, true, new DateTime(2026, 1, 16)),
            new(17, "Планшет Huawei", 5, 2, 22000m, 5, true, new DateTime(2026, 1, 17)),
            new(18, "Планшет Lenovo", 5, null, 18000m, 3, false, new DateTime(2026, 1, 18)),
            new(19, "Веб-камера", 3, 5, 3500m, 12, true, new DateTime(2026, 1, 19)),
            new(20, "Колонка JBL", 3, 3, 8000m, 9, true, new DateTime(2026, 1, 20))
        ];
    }

    public static List<Order> CreateOrders()
    {
        return
        [
            new(1, 101, new DateTime(2026, 2, 1), [new(1, 1, 45000m), new(9, 2, 2500m)]),
            new(2, 102, new DateTime(2026, 2, 2), [new(2, 1, 52000m), new(10, 1, 2500m)]),
            new(3, 103, new DateTime(2026, 2, 3), [new(5, 2, 30000m), new(12, 1, 12000m)]),
            new(4, 104, new DateTime(2026, 2, 4), [new(6, 3, 20000m), new(1, 1, 45000m)]),
            new(5, 105, new DateTime(2026, 2, 5), [new(7, 1, 90000m), new(11, 5, 500m)]),
            new(6, 106, new DateTime(2026, 2, 6), [new(13, 1, 25000m), new(9, 1, 2500m), new(19, 1, 3500m)]),
            new(7, 107, new DateTime(2026, 2, 7), [new(16, 1, 28000m), new(6, 1, 20000m)]),
            new(8, 108, new DateTime(2026, 2, 8), [new(10, 2, 2500m), new(12, 1, 12000m), new(20, 1, 8000m)])
        ];
    }
}
