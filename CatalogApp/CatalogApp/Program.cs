using CatalogApp.Checks;
using CatalogApp.Data;
using CatalogApp.Services;

// Program.cs — только ввод/вывод 

// Режим автопроверок: dotnet run -- --test
// Если передали аргумент --test, запускаем сценарии и сразу выходим.
if (args.Length > 0 && args[0] == "--test")
{
    int exitCode = CatalogChecks.RunAll();
    Environment.Exit(exitCode);
}

// --- Обычный интерактивный режим ---

// Данные создаём один раз при старте (в памяти, без файлов и БД).
var roots = SampleData.Create();
var catalog = new CatalogService(roots);

Console.WriteLine("=== Каталог категорий и товаров ===");
Console.WriteLine();

// Цикл меню, пока пользователь не выберет «0 — Выход».
bool running = true;
while (running)
{
    PrintMenu();
    string? choice = Console.ReadLine()?.Trim();

    switch (choice)
    {
        case "1":
            ShowTree(catalog);
            break;
        case "2":
            SearchByName(catalog);
            break;
        case "3":
            FilterByPrice(catalog);
            break;
        case "0":
            running = false;
            Console.WriteLine("Выход.");
            break;
        default:
            // Любой другой ввод — не падаем, просто сообщаем.
            Console.WriteLine("Неизвестная команда. Введите 0–3.");
            break;
    }

    Console.WriteLine();
}

static void PrintMenu()
{
    Console.WriteLine("1 — Показать дерево категорий (с подсчётом товаров в ветках)");
    Console.WriteLine("2 — Поиск товаров по части названия");
    Console.WriteLine("3 — Фильтр по диапазону цены и сумма");
    Console.WriteLine("0 — Выход");
    Console.Write("Выбор: ");
}

static void ShowTree(CatalogService catalog)
{
    Console.WriteLine();
    Console.WriteLine("--- Дерево категорий ---");
    catalog.PrintTree(Console.WriteLine);
}

static void SearchByName(CatalogService catalog)
{
    Console.Write("Часть названия (без учёта регистра): ");
    string? part = Console.ReadLine();

    // Ранний выход: пустой запрос не отправляем в сервис.
    if (string.IsNullOrWhiteSpace(part))
    {
        Console.WriteLine("Пустой запрос — ничего не ищем.");
        return;
    }

    var found = catalog.FindByName(part);
    Console.WriteLine($"Найдено: {found.Count}");

    foreach (var p in found)
    {
        // :F2 — два знака после запятой (копейки).
        Console.WriteLine($"  * {p.Name} — {p.Price:F2} руб.");
    }
}

static void FilterByPrice(CatalogService catalog)
{
    Console.Write("Минимальная цена: ");
    string? minRaw = Console.ReadLine();
    Console.Write("Максимальная цена: ");
    string? maxRaw = Console.ReadLine();

    // Проверка min: не число / пусто / отрицательное → сообщение и выход из метода.
    if (!CatalogService.TryParsePrice(minRaw, out decimal minPrice))
    {
        Console.WriteLine("Ошибка: минимальная цена должна быть неотрицательным числом.");
        return;
    }

    // То же для max.
    if (!CatalogService.TryParsePrice(maxRaw, out decimal maxPrice))
    {
        Console.WriteLine("Ошибка: максимальная цена должна быть неотрицательным числом.");
        return;
    }

    // min > max — отдельная проверка (числа уже корректные, но диапазон бессмысленный).
    if (!CatalogService.IsValidPriceRange(minPrice, maxPrice))
    {
        Console.WriteLine("Ошибка: min не может быть больше max.");
        return;
    }

    // Здесь ввод уже валидный — можно вызывать бизнес-логику.
    var (products, total) = catalog.FilterByPrice(minPrice, maxPrice);
    Console.WriteLine($"Найдено позиций: {products.Count}");
    Console.WriteLine($"Общая стоимость: {total:F2} руб.");

    foreach (var p in products)
    {
        Console.WriteLine($"  * {p.Name} — {p.Price:F2} руб.");
    }
}