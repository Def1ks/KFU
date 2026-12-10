namespace CatalogApp.Models;

/// <summary>
/// Категория с товарами и вложенными подкатегориями.
/// Дерево строится через список Children.
/// </summary>
public class Category
{
    public string Name { get; set; } = string.Empty;
    public List<Product> Products { get; set; } = new();
    public List<Category> Children { get; set; } = new();

    public Category(string name)
    {
        Name = name;
    }
}
