using CatalogApp.Data;
using CatalogApp.Models;
using CatalogApp.Services;

namespace CatalogApp.Checks;

/// <summary>
/// Проверочные сценарии без внешних фреймворков (xUnit/NUnit).
/// Запуск: dotnet run -- --test
///
/// Зачем: показать преподу, что код реально проверяется по требованиям:
/// ошибочный ввод, пустая категория, рекурсивный подсчёт, поиск, фильтр + сумма.
/// </summary>
public static class CatalogChecks
{
    public static int RunAll()
    {
        int passed = 0;
        int failed = 0;

        // Локальная функция: печатает OK/FAIL и считает результат.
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

        // ----- 1. Ошибочный ввод -----
        Check("TryParsePrice: буквы → false",
            !CatalogService.TryParsePrice("abc", out _));

        Check("TryParsePrice: пустая строка → false",
            !CatalogService.TryParsePrice("   ", out _));

        Check("TryParsePrice: отрицательная цена → false",
            !CatalogService.TryParsePrice("-100", out _));

        Check("IsValidPriceRange: min > max → false",
            !CatalogService.IsValidPriceRange(5000m, 1000m));

        Check("IsValidPriceRange: min <= max → true",
            CatalogService.IsValidPriceRange(1000m, 5000m));

        // ----- 2. Пустая категория (0 товаров) -----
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

        // ----- 3. Рекурсивный подсчёт в родительской ветке -----
        // Электроника: 3 (Android) + 2 (iOS) + 3 (Ноутбуки) = 8
        Category? electronics = null;
        foreach (var root in service.RootCategories)
        {
            if (root.Name == "Электроника")
            {
                electronics = root;
                break;
            }
        }

        Check("Электроника: рекурсивный подсчёт = 8",
            electronics != null && service.CountProductsRecursive(electronics) == 8);

        Category? smartphones = electronics?.Children.Find(c => c.Name == "Смартфоны");
        Check("Смартфоны: рекурсивный подсчёт = 5",
            smartphones != null && service.CountProductsRecursive(smartphones) == 5);

        // ----- 4. Поиск по части названия (разный регистр) -----
        var byIphone = service.FindByName("iphone");
        Check("Поиск 'iphone' (нижний регистр): найдено 2",
            byIphone.Count == 2);

        var byIphoneUpper = service.FindByName("IPHONE");
        Check("Поиск 'IPHONE' (верхний регистр): найдено 2",
            byIphoneUpper.Count == 2);

        var byGalaxy = service.FindByName("Galaxy");
        Check("Поиск 'Galaxy': найдено 1",
            byGalaxy.Count == 1 && byGalaxy[0].Name.Contains("Galaxy"));

        // ----- 5. Фильтр по цене и сумма -----
        // 1000..5000: футболка 1290 + джинсы 3490 + юбка 2190 + платье 4590 = 11560
        var (filtered, total) = service.FilterByPrice(1000m, 5000m);
        Check("Фильтр 1000..5000: найдено 4 товара",
            filtered.Count == 4);

        Check("Фильтр 1000..5000: сумма = 11560",
            total == 11560.00m);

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