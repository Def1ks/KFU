using CatalogApp.Models;

namespace CatalogApp.Services;

/// <summary>
/// Бизнес-логика каталога. Не читает и не пишет в консоль —
/// только работает с данными и возвращает результаты.
/// </summary>
public class CatalogService
{
    private readonly List<Category> _rootCategories;

    public CatalogService(List<Category> rootCategories)
    {
        _rootCategories = rootCategories;
    }

    public IReadOnlyList<Category> RootCategories => _rootCategories;

    /// <summary>
    /// Рекурсивный подсчёт товаров в ветке:
    /// свои товары + все товары из вложенных подкатегорий.
    ///
    /// Базовый случай: у категории нет дочерних — возвращаем только Products.Count.
    /// Рекурсивный шаг: для каждой дочерней вызываем CountProductsRecursive и суммируем.
    /// На каждом уровне стека свои category и локальная переменная count.
    /// </summary>
    public int CountProductsRecursive(Category category)
    {
        // Свои товары
        int count = category.Products.Count;

        // Базовый случай: нет дочерних категорий — рекурсия останавливается
        if (category.Children.Count == 0)
            return count;

        // Рекурсивный шаг: обходим каждую подкатегорию
        foreach (var child in category.Children)
        {
            count += CountProductsRecursive(child);
        }

        return count;
    }

    /// <summary>
    /// Собирает строки дерева категорий.
    /// level — глубина (для отступов). Передаём Action, чтобы не писать в Console здесь.
    /// Базовый случай тот же: Children.Count == 0 — дальше не идём.
    /// </summary>
    public void PrintCategory(Category category, int level, Action<string> writeLine)
    {
        string indent = new string(' ', level * 2);
        int totalInBranch = CountProductsRecursive(category);
        writeLine($"{indent}- {category.Name} (товаров в ветке: {totalInBranch})");

        // Свои товары (не рекурсия, просто вывод)
        foreach (var product in category.Products)
        {
            writeLine($"{indent}  * {product.Name} — {product.Price:F2} руб.");
        }

        // Базовый случай: дочерних нет — выходим
        if (category.Children.Count == 0)
            return;

        // Рекурсивный шаг: печатаем каждую подкатегорию с level + 1
        foreach (var child in category.Children)
        {
            PrintCategory(child, level + 1, writeLine);
        }
    }

    /// <summary>
    /// Выводит всё дерево, начиная с корней.
    /// </summary>
    public void PrintTree(Action<string> writeLine)
    {
        foreach (var root in _rootCategories)
        {
            PrintCategory(root, 0, writeLine);
        }
    }

    /// <summary>
    /// Поиск товаров по части названия без учёта регистра.
    /// Обходит всё дерево рекурсивно.
    /// </summary>
    public List<Product> FindByName(string namePart)
    {
        var result = new List<Product>();
        if (string.IsNullOrWhiteSpace(namePart))
            return result;

        string needle = namePart.Trim().ToLowerInvariant();

        foreach (var root in _rootCategories)
        {
            CollectByName(root, needle, result);
        }

        return result;
    }

    /// <summary>
    /// Рекурсивный обход для поиска по имени.
    /// </summary>
    private void CollectByName(Category category, string needleLower, List<Product> result)
    {
        foreach (var product in category.Products)
        {
            if (product.Name.ToLowerInvariant().Contains(needleLower))
                result.Add(product);
        }

        // Базовый случай: нет детей — выходим
        if (category.Children.Count == 0)
            return;

        foreach (var child in category.Children)
        {
            CollectByName(child, needleLower, result);
        }
    }

    /// <summary>
    /// Фильтр по диапазону цены [minPrice; maxPrice].
    /// Возвращает найденные товары и их суммарную стоимость.
    /// </summary>
    public (List<Product> Products, decimal TotalSum) FilterByPrice(decimal minPrice, decimal maxPrice)
    {
        var result = new List<Product>();
        decimal sum = 0m;

        foreach (var root in _rootCategories)
        {
            CollectByPrice(root, minPrice, maxPrice, result, ref sum);
        }

        return (result, sum);
    }

    private void CollectByPrice(
        Category category,
        decimal minPrice,
        decimal maxPrice,
        List<Product> result,
        ref decimal sum)
    {
        foreach (var product in category.Products)
        {
            if (product.Price >= minPrice && product.Price <= maxPrice)
            {
                result.Add(product);
                sum += product.Price;
            }
        }

        if (category.Children.Count == 0)
            return;

        foreach (var child in category.Children)
        {
            CollectByPrice(child, minPrice, maxPrice, result, ref sum);
        }
    }

    /// <summary>
    /// Парсит строку в decimal-цену.
    /// false — пустая строка, буквы, отрицательное число и т.п.
    /// </summary>
    public static bool TryParsePrice(string? input, out decimal price)
    {
        price = 0m;

        if (string.IsNullOrWhiteSpace(input))
            return false;

        if (!decimal.TryParse(input.Trim(), out price))
            return false;

        // Отрицательные цены не допускаем
        if (price < 0)
            return false;

        return true;
    }

    /// <summary>
    /// Проверяет диапазон: min и max уже распарсены, min не должен быть больше max.
    /// </summary>
    public static bool IsValidPriceRange(decimal minPrice, decimal maxPrice)
    {
        return minPrice <= maxPrice;
    }
}
