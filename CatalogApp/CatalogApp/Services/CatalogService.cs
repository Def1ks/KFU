/// Бизнес логика
using CatalogApp.Models;

namespace CatalogApp.Services;

/// <summary>
/// Он только считает, ищет и фильтрует данные.
/// Вывод на экран делает Program.cs — так разделена ответственность (I/O отдельно от логики).
/// </summary>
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
    /// <summary>
    /// Считает товары в категории вместе со всеми вложенными подкатегориями.
    /// 1) Базовый случай — когда у категории нет детей (Children.Count == 0).
    ///    Тогда просто возвращаем число своих товаров. Рекурсия здесь останавливается.
    /// 2) Рекурсивный шаг — для каждой дочерней категории вызываем этот же метод
    ///    и прибавляем результат к своему count.
    /// 3) Стек вызовов: у каждого вызова свои локальные переменные (category, count).
    ///    Они не пересекаются с другими вызовами. Когда доходим до листа дерева,
    ///    стек начинает «сворачиваться» обратно, и числа суммируются вверх.
    ///
    /// Пример: Электроника → Смартфоны → Android
    ///   Count(Электроника)
    ///     → Count(Смартфоны)
    ///         → Count(Android)  // базовый случай: 3
    ///         → Count(iOS)      // базовый случай: 2
    ///     → Count(Ноутбуки)     // базовый случай: 3
    ///   Итого: 3+2+3 = 8
    /// </summary>
    public int CountProductsRecursive(Category category)
    {
        // Сначала считаем товары именно этой категории (не детей).
        int count = category.Products.Count;

        // === БАЗОВЫЙ СЛУЧАЙ ===
        // Если дочерних категорий нет — дальше идти некуда, возвращаем count.
        // Без этого условия рекурсия бы не остановилась.
        if (category.Children.Count == 0)
            return count;

        // === РЕКУРСИВНЫЙ ШАГ ===
        // Для каждой подкатегории вызываем тот же метод.
        // Результат (число товаров в подветке) прибавляем к своему count.
        foreach (var child in category.Children)
        {
            count += CountProductsRecursive(child);
        }

        return count;
    }

    // РЕКУРСИЯ №2: вывод дерева
    /// <summary>
    /// Печатает одну категорию и рекурсивно все её подкатегории.
    ///
    /// Параметры:
    /// - category — текущий узел дерева;
    /// - level    — глубина (0 = корень). Нужен, чтобы сделать отступ и показать вложенность;
    /// - writeLine — делегат Action&lt;string&gt;. Сервис не пишет в Console сам:
    ///   снаружи передаём Console.WriteLine (или любой другой способ вывода).
    ///   Так логика остаётся независимой от консоли.
    ///
    /// Базовый случай и рекурсивный шаг — те же, что в CountProductsRecursive:
    /// нет детей → выходим; есть дети → вызываем PrintCategory для каждого с level + 1.
    /// </summary>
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

        // === БАЗОВЫЙ СЛУЧАЙ ===
        // Нет подкатегорий — рекурсию дальше не запускаем.
        if (category.Children.Count == 0)
            return;

        // === РЕКУРСИВНЫЙ ШАГ ===
        // Печатаем каждую дочернюю категорию, увеличивая level на 1 (глубже = больше отступ).
        foreach (var child in category.Children)
        {
            PrintCategory(child, level + 1, writeLine);
        }
    }

    /// <summary>
    /// Точка входа для вывода всего дерева: обходим корневые категории с level = 0.
    /// </summary>
    public void PrintTree(Action<string> writeLine)
    {
        foreach (var root in _rootCategories)
        {
            PrintCategory(root, 0, writeLine);
        }
    }

    // Поиск по названию
    /// <summary>
    /// Ищет товары по части названия без учёта регистра.
    /// Пример: "iphone", "IPHONE", "iPhOnE" — найдут одни и те же товары.
    /// </summary>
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

    /// <summary>
    /// Рекурсивный обход дерева при поиске.
    /// Сначала проверяем товары текущей категории, потом уходим в детей.
    /// Базовый случай: Children.Count == 0 — выходим.
    /// </summary>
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
    /// <summary>
    /// Находит товары в диапазоне [minPrice; maxPrice] и считает их общую стоимость.
    /// Возвращает кортеж (список товаров, сумма) — удобно, не нужны out-параметры.
    /// </summary>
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

    /// <summary>
    /// Рекурсивный обход при фильтре по цене.
    /// ref sum — чтобы все вызовы писали в одну и ту же переменную суммы.
    /// </summary>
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
    /// <summary>
    /// Пытается разобрать строку как цену.
    /// Возвращает false, если:
    /// - строка пустая или из пробелов;
    /// - это не число (буквы, мусор);
    /// - число отрицательное (цена не может быть &lt; 0).
    ///
    /// </summary>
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

    /// <summary>
    /// Проверка диапазона: min не должен быть больше max.
    /// Вынесено отдельно, чтобы не дублировать условие в Program и в проверках.
    /// </summary>
    public static bool IsValidPriceRange(decimal minPrice, decimal maxPrice)
    {
        return minPrice <= maxPrice;
    }
}