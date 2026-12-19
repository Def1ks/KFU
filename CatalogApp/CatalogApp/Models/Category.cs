/// Узел дерева
namespace CatalogApp.Models;

public class Category
{
    public string Name { get; set; } = string.Empty;

    // Товары «свои», без учёта подкатегорий.
    public List<Product> Products { get; set; } = new();

    // Вложенные подкатегории. Пустой список = лист дерева (базовый случай рекурсии).
    public List<Category> Children { get; set; } = new();

    public Category(string name)
    {
        Name = name;
    }
}