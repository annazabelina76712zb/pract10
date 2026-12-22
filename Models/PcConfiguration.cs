using ComputerCatalog.Patterns.Prototype;

namespace ComputerCatalog.Models;

/// <summary>
/// Конфигурация компьютера — продукт, создаваемый Builder'ом и клонируемый Prototype'ом.
/// </summary>
public sealed class PcConfiguration : IPrototype<PcConfiguration>
{
    public const int MaxNameLength = 100;

    internal PcConfiguration(
        Guid id,
        string name,
        HardwareComponent processor,
        HardwareComponent ram,
        HardwareComponent storage,
        HardwareComponent graphicsCard,
        DateTime createdAt)
    {
        if (id == Guid.Empty)
        {
            throw new ArgumentException("Идентификатор конфигурации не может быть пустым.", nameof(id));
        }

        Id = id;
        Name = NormalizeName(name);
        Processor = processor ?? throw new ArgumentNullException(nameof(processor));
        Ram = ram ?? throw new ArgumentNullException(nameof(ram));
        Storage = storage ?? throw new ArgumentNullException(nameof(storage));
        GraphicsCard = graphicsCard ?? throw new ArgumentNullException(nameof(graphicsCard));
        CreatedAt = createdAt;
    }

    /// <summary>Уникальный идентификатор конфигурации в каталоге.</summary>
    public Guid Id { get; private set; }

    /// <summary>Название конфигурации, заданное пользователем.</summary>
    public string Name { get; private set; }

    public HardwareComponent Processor { get; private set; }

    public HardwareComponent Ram { get; private set; }

    public HardwareComponent Storage { get; private set; }

    public HardwareComponent GraphicsCard { get; private set; }

    public DateTime CreatedAt { get; private set; }

    /// <summary>Суммарная ориентировочная стоимость всех комплектующих.</summary>
    public decimal TotalPrice => Processor.Price + Ram.Price + Storage.Price + GraphicsCard.Price;

    /// <summary>Проверяет и нормализует название конфигурации.</summary>
    public static string NormalizeName(string? name)
    {
        var normalized = (name ?? string.Empty).Trim();

        if (normalized.Length == 0)
        {
            throw new ArgumentException("Название конфигурации не может быть пустым.");
        }

        if (normalized.Length > MaxNameLength)
        {
            throw new ArgumentException($"Название конфигурации не должно превышать {MaxNameLength} символов.");
        }

        return normalized;
    }

    /// <summary>
    /// Prototype: создаёт независимую копию конфигурации.
    /// Копируются все комплектующие (глубокое копирование), присваиваются новые Id и дата создания,
    /// а название получает приставку «Копия — ». Исходный объект не изменяется.
    /// </summary>
    public PcConfiguration Clone()
    {
        var copyName = "Копия — " + Name;
        if (copyName.Length > MaxNameLength)
        {
            copyName = copyName[..MaxNameLength];
        }

        return new PcConfiguration(
            Guid.NewGuid(),
            copyName,
            Processor.Clone(),
            Ram.Clone(),
            Storage.Clone(),
            GraphicsCard.Clone(),
            DateTime.Now);
    }

    /// <summary>Переименовывает конфигурацию (используется для задания уникального имени копии).</summary>
    public void Rename(string newName) => Name = NormalizeName(newName);

    /// <summary>
    /// Применяет характеристики из другой конфигурации (результата работы Builder'а),
    /// сохраняя идентификатор и дату создания текущего объекта.
    /// Комплектующие копируются, чтобы объекты не разделялись между конфигурациями.
    /// </summary>
    public void ApplyFrom(PcConfiguration source)
    {
        ArgumentNullException.ThrowIfNull(source);

        Name = source.Name;
        Processor = source.Processor.Clone();
        Ram = source.Ram.Clone();
        Storage = source.Storage.Clone();
        GraphicsCard = source.GraphicsCard.Clone();
    }

    public override string ToString() => Name;
}
