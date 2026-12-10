using CatalogApp.Data;
using CatalogApp.Models;
using CatalogApp.Services;

namespace CatalogApp.Checks;

/// <summary>
/// Простые проверочные сценарии. Запускаются одной командой:
///   dotnet run -- --test
/// Без внешних тестовых фреймворков — чтобы всё работало из коробки.
/// </summary>
public static class CatalogChecks
{
    public static int RunAll()
    {
        int passed = 0;
        int failed = 0;

        void Check(string name, bool condition)
        {
            if (condition)
            {
                Console.WriteLine($"[OK] {name}");
                passed++;
            }
            else
            {
                Console.WriteLine($"[FAIL] {name}");
                failed++;
            }
        }

        Console.WriteLine("=== Проверочные сценарии ===\n");

        var data = SampleData.Create();
        var service = new CatalogService(data);

        // --- 1. Ошибочный ввод ---
        // Не число
        Check("TryParsePrice: буквы → false",
            !CatalogService.TryParsePrice("abc", out _));

        // Пустая строка
        Check("TryParsePrice: пустая строка → false",
            !CatalogService.TryParsePrice("   ", out _));

        // Отрицательная цена
        Check("TryParsePrice: отрицательная цена → false",
            !CatalogService.TryParsePrice("-100", out _));

        // min > max
        Check("IsValidPriceRange: min > max → false",
            !CatalogService.IsValidPriceRange(5000m, 1000m));

        // Нормальный диапазон
        Check("IsValidPriceRange: min <= max → true",
            CatalogService.IsValidPriceRange(1000m, 5000m));

        // --- 2. Пустая категория (0 товаров) ---
        Category? empty = null;
        foreach (var root in service.RootCategories)
        {
            if (root.Name == "Пустая категория")
            {
                empty = root;
                break;
            }
        }

        Check("Пустая категория найдена", empty != null);
        if (empty != null)
        {
            Check("Пустая категория: 0 товаров в ветке",
                service.CountProductsRecursive(empty) == 0);
        }

        // --- 3. Рекурсивный подсчёт в родительской ветке ---
        Category? electronics = null;
        foreach (var root in service.RootCategories)
        {
            if (root.Name == "Электроника")
            {
                electronics = root;
                break;
            }
        }

        // Электроника: 3 Android + 2 iOS + 3 ноутбука = 8
        Check("Электроника: рекурсивный подсчёт = 8",
            electronics != null && service.CountProductsRecursive(electronics) == 8);

        // Смартфоны (2 уровень): 3 + 2 = 5
        Category? smartphones = electronics?.Children.Find(c => c.Name == "Смартфоны");
        Check("Смартфоны: рекурсивный подсчёт = 5",
            smartphones != null && service.CountProductsRecursive(smartphones) == 5);

        // --- 4. Поиск по части названия в разном регистре ---
        var byIphone = service.FindByName("iphone");
        Check("Поиск 'iphone' (нижний регистр): найдено 2",
            byIphone.Count == 2);

        var byIphoneUpper = service.FindByName("IPHONE");
        Check("Поиск 'IPHONE' (верхний регистр): найдено 2",
            byIphoneUpper.Count == 2);

        var byGalaxy = service.FindByName("Galaxy");
        Check("Поиск 'Galaxy': найдено 1",
            byGalaxy.Count == 1 && byGalaxy[0].Name.Contains("Galaxy"));

        // --- 5. Фильтрация по цене и сумма ---
        // Товары от 1000 до 5000: футболка 1290, джинсы 3490, юбка 2190, платье 4590
        var (filtered, total) = service.FilterByPrice(1000m, 5000m);
        Check("Фильтр 1000..5000: найдено 4 товара",
            filtered.Count == 4);

        // 1290 + 3490 + 2190 + 4590 = 11560
        Check("Фильтр 1000..5000: сумма = 11560",
            total == 11560.00m);

        // Узкий диапазон: только MacBook
        var (macbooks, macSum) = service.FilterByPrice(90000m, 100000m);
        Check("Фильтр 90000..100000: 1 товар (MacBook)",
            macbooks.Count == 1 && macbooks[0].Name.Contains("MacBook"));
        Check("Фильтр 90000..100000: сумма = 99990",
            macSum == 99990.00m);

        Console.WriteLine();
        Console.WriteLine($"Итого: {passed} OK, {failed} FAIL");
        return failed == 0 ? 0 : 1;
    }
}
