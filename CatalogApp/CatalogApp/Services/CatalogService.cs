/// Бизнес логика
using CatalogApp.Models;

namespace CatalogApp.Services;

public class CatalogService
{
    // Корневые категории (верхний уровень дерева). readonly — список задаётся один раз в конструкторе.
    private readonly List<Category> _rootCategories;

    public CatalogService(List<Category> rootCategories)
    {
        _rootCategories = rootCategories;
    }

    // Даём снаружи только чтение, чтобы случайно не поменяли дерево извне.
    public IReadOnlyList<Category> RootCategories => _rootCategories;

    // РЕКУРСИЯ №1: подсчёт товаров в ветке
    public int CountProductsRecursive(Category category)
    {
        // Сначала считаем товары именно этой категории (не детей).
        int count = category.Products.Count;

        //  БАЗОВЫЙ СЛУЧАЙ 
        // Если дочерних категорий нет — дальше идти некуда, возвращаем count.
        // Без этого условия рекурсия бы не остановилась.
        if (category.Children.Count == 0)
            return count;

        //  РЕКУРСИВНЫЙ ШАГ 
        // Для каждой подкатегории вызываем тот же метод.
        // Результат (число товаров в подветке) прибавляем к своему count.
        foreach (var child in category.Children)
        {
            count += CountProductsRecursive(child);
        }

        return count;
    }

    // РЕКУРСИЯ №2: вывод дерева
    public void PrintCategory(Category category, int level, Action<string> writeLine)
    {
        // Отступ: на каждый уровень — 2 пробела. level=0 → без отступа, level=1 → 2 пробела и т.д.
        string indent = new string(' ', level * 2);

        // Количество товаров во всей ветке (свои + все вложенные) — через рекурсивный подсчёт.
        int totalInBranch = CountProductsRecursive(category);
        writeLine($"{indent}- {category.Name} (товаров в ветке: {totalInBranch})");

        // Свои товары этой категории (это не рекурсия, просто цикл по списку).
        foreach (var product in category.Products)
        {
            writeLine($"{indent}  * {product.Name} — {product.Price:F2} руб.");
        }

        //  БАЗОВЫЙ СЛУЧАЙ 
        // Нет подкатегорий — рекурсию дальше не запускаем.
        if (category.Children.Count == 0)
            return;

        //  РЕКУРСИВНЫЙ ШАГ 
        // Печатаем каждую дочернюю категорию, увеличивая level на 1 (глубже = больше отступ).
        foreach (var child in category.Children)
        {
            PrintCategory(child, level + 1, writeLine);
        }
    }

    /// Точка входа для вывода всего дерева: обходим корневые категории с level = 0.
    public void PrintTree(Action<string> writeLine)
    {
        foreach (var root in _rootCategories)
        {
            PrintCategory(root, 0, writeLine);
        }
    }

    // Поиск по названию
    public List<Product> FindByName(string namePart)
    {
        var result = new List<Product>();

        // Ранний выход: пустой запрос — сразу пустой список, без обхода дерева.
        if (string.IsNullOrWhiteSpace(namePart))
            return result;

        // Приводим к нижнему регистру один раз, чтобы сравнивать одинаково.
        string needle = namePart.Trim().ToLowerInvariant();

        foreach (var root in _rootCategories)
        {
            CollectByName(root, needle, result);
        }

        return result;
    }

    /// Рекурсивный обход дерева при поиске.
    private void CollectByName(Category category, string needleLower, List<Product> result)
    {
        foreach (var product in category.Products)
        {
            // ToLowerInvariant — чтобы регистр не мешал (Invariant = без зависимости от локали).
            if (product.Name.ToLowerInvariant().Contains(needleLower))
                result.Add(product);
        }

        // Базовый случай
        if (category.Children.Count == 0)
            return;

        // Рекурсивный шаг
        foreach (var child in category.Children)
        {
            CollectByName(child, needleLower, result);
        }
    }

    // Фильтр по цене + сумма
    public (List<Product> Products, decimal TotalSum) FilterByPrice(decimal minPrice, decimal maxPrice)
    {
        var result = new List<Product>();
        decimal sum = 0m; // 

        foreach (var root in _rootCategories)
        {
            CollectByPrice(root, minPrice, maxPrice, result, ref sum);
        }

        return (result, sum);
    }

    /// Рекурсивный обход при фильтре по цене.
    private void CollectByPrice(
        Category category,
        decimal minPrice,
        decimal maxPrice,
        List<Product> result,
        ref decimal sum)
    {
        foreach (var product in category.Products)
        {
            // Включительные границы: цена от min до max включительно.
            if (product.Price >= minPrice && product.Price <= maxPrice)
            {
                result.Add(product);
                sum += product.Price;
            }
        }

        // Базовый случай
        if (category.Children.Count == 0)
            return;

        // Рекурсивный шаг
        foreach (var child in category.Children)
        {
            CollectByPrice(child, minPrice, maxPrice, result, ref sum);
        }
    }

    // Валидация ввода 
    public static bool TryParsePrice(string? input, out decimal price)
    {
        price = 0m;

        if (string.IsNullOrWhiteSpace(input))
            return false;

        if (!decimal.TryParse(input.Trim(), out price))
            return false;

        // Отрицательные цены отсекаем отдельно.
        if (price < 0)
            return false;

        return true;
    }

    /// Проверка диапазона: min не должен быть больше max.
    public static bool IsValidPriceRange(decimal minPrice, decimal maxPrice)
    {
        return minPrice <= maxPrice;
    }
}