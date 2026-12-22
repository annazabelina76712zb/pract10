using ComputerCatalog.Patterns.Prototype;

namespace ComputerCatalog.Models;

/// <summary>
/// Комплектующее (процессор, модуль памяти, накопитель или видеокарта).
/// Объект неизменяемый: после создания его нельзя модифицировать, только заменить другим.
/// </summary>
public sealed class HardwareComponent : IPrototype<HardwareComponent>
{
    public HardwareComponent(string name, decimal price)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название комплектующего не может быть пустым.");
        }

        if (price < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(price), "Стоимость комплектующего не может быть отрицательной.");
        }

        Name = name.Trim();
        Price = price;
    }

    /// <summary>Наименование характеристики, например «16 ГБ DDR4».</summary>
    public string Name { get; }

    /// <summary>Ориентировочная стоимость в рублях.</summary>
    public decimal Price { get; }

    /// <summary>Отображаемая строка для выпадающего списка.</summary>
    public string DisplayName => $"{Name} · {Price:N0} ₽";

    /// <summary>
    /// Prototype: создаёт новый экземпляр комплектующего.
    /// Благодаря этому копия конфигурации не разделяет объекты комплектующих с оригиналом.
    /// </summary>
    public HardwareComponent Clone() => new(Name, Price);

    public override string ToString() => DisplayName;
}
