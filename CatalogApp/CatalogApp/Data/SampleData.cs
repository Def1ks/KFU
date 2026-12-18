/// Стартовые данные
using CatalogApp.Models;

namespace CatalogApp.Data;

/// <summary>
/// Стартовые данные каталога. Всё в памяти (List), без файлов и базы данных.
/// </summary>
public static class SampleData
{
    public static List<Category> Create()
    {
        // --- Создаём узлы по уровням ---

        // Уровень 1 (корни)
        var electronics = new Category("Электроника");
        var clothing = new Category("Одежда");
        var emptyCategory = new Category("Пустая категория"); // специально без товаров и детей

        // Уровень 2
        var smartphones = new Category("Смартфоны");
        var laptops = new Category("Ноутбуки");
        var men = new Category("Мужская");
        var women = new Category("Женская");

        // Уровень 3
        var android = new Category("Android");
        var ios = new Category("iOS");

        // --- Товары (цены — decimal, суффикс m) ---
        // m = decimal literal, чтобы не было double и ошибок с деньгами.

        android.Products.Add(new Product("Samsung Galaxy A54", 28990.00m));
        android.Products.Add(new Product("Xiaomi Redmi Note 13", 15990.50m));
        android.Products.Add(new Product("Google Pixel 8", 54990.00m));

        ios.Products.Add(new Product("iPhone 15", 79990.00m));
        ios.Products.Add(new Product("iPhone SE", 39990.00m));

        laptops.Products.Add(new Product("Lenovo IdeaPad", 45990.00m));
        laptops.Products.Add(new Product("ASUS VivoBook", 52990.00m));
        laptops.Products.Add(new Product("MacBook Air", 99990.00m));

        men.Products.Add(new Product("Футболка мужская", 1290.00m));
        men.Products.Add(new Product("Джинсы мужские", 3490.00m));

        women.Products.Add(new Product("Платье летнее", 4590.00m));
        women.Products.Add(new Product("Юбка", 2190.00m));

        // --- Связываем дерево: родитель.Children.Add(ребёнок) ---
        // Электроника → Смартфоны → Android / iOS  (вот тут 3 уровня)
        smartphones.Children.Add(android);
        smartphones.Children.Add(ios);

        electronics.Children.Add(smartphones);
        electronics.Children.Add(laptops);

        clothing.Children.Add(men);
        clothing.Children.Add(women);

        // Пустая категория в Children никого не добавляем — она остаётся листом с 0 товаров.

        // Возвращаем только корни; всё остальное доступно через Children.
        return new List<Category> { electronics, clothing, emptyCategory };
    }
}