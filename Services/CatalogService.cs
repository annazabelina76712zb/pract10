using System.Collections.ObjectModel;
using System.IO;
using System.Text;
using System.Text.Encodings.Web;
using System.Text.Json;
using ComputerCatalog.Data;
using ComputerCatalog.Models;
using ComputerCatalog.Patterns.Builder;

namespace ComputerCatalog.Services;

/// <summary>
/// Каталог конфигураций. Объединяет применение паттернов Builder и Prototype
/// с прикладными операциями: добавление, изменение, дублирование, удаление, сохранение и загрузка.
/// </summary>
public sealed class CatalogService
{
    private const int FileFormatVersion = 1;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly PcConfigDirector _director;

    public CatalogService(PcConfigDirector director)
    {
        _director = director ?? throw new ArgumentNullException(nameof(director));
    }

    /// <summary>Текущее содержимое каталога (наблюдаемая коллекция для привязки к ListView).</summary>
    public ObservableCollection<PcConfiguration> Configurations { get; } = new();

    /// <summary>
    /// Добавляет новую конфигурацию. Объект создаётся Builder'ом через Director.
    /// </summary>
    public PcConfiguration Add(
        string name,
        HardwareComponent processor,
        HardwareComponent ram,
        HardwareComponent storage,
        HardwareComponent graphicsCard)
    {
        // Builder: пошаговое создание нового объекта.
        var configuration = _director.Build(name, processor, ram, storage, graphicsCard);
        Configurations.Add(configuration);
        return configuration;
    }

    /// <summary>
    /// Изменяет характеристики существующей конфигурации.
    /// Новая версия характеристик собирается тем же Builder'ом и применяется к выбранному объекту.
    /// </summary>
    public void Update(
        PcConfiguration target,
        string name,
        HardwareComponent processor,
        HardwareComponent ram,
        HardwareComponent storage,
        HardwareComponent graphicsCard)
    {
        ArgumentNullException.ThrowIfNull(target);

        if (!Configurations.Contains(target))
        {
            throw new InvalidOperationException("Изменяемая конфигурация не найдена в каталоге.");
        }

        var rebuilt = _director.Build(name, processor, ram, storage, graphicsCard);
        target.ApplyFrom(rebuilt);
    }

    /// <summary>
    /// Дублирует выбранную конфигурацию.
    /// Prototype: source.Clone() создаёт независимую копию, после чего копия добавляется в каталог.
    /// </summary>
    public PcConfiguration Duplicate(PcConfiguration source)
    {
        ArgumentNullException.ThrowIfNull(source);

        if (!Configurations.Contains(source))
        {
            throw new InvalidOperationException("Дублируемая конфигурация не найдена в каталоге.");
        }

        var copy = source.Clone();
        copy.Rename(MakeUniqueCopyName(source.Name));
        Configurations.Add(copy);
        return copy;
    }

    /// <summary>Удаляет конфигурацию из каталога.</summary>
    public bool Remove(PcConfiguration configuration) => Configurations.Remove(configuration);

    /// <summary>Заполняет пустой каталог двумя демонстрационными конфигурациями.</summary>
    public void SeedDemoData()
    {
        if (Configurations.Count > 0)
        {
            return;
        }

        Add(
            "Офисный ПК",
            HardwareOptions.Processors[1],
            HardwareOptions.Rams[1],
            HardwareOptions.Storages[1],
            HardwareOptions.GraphicsCards[0]);

        Add(
            "Игровой ПК",
            HardwareOptions.Processors[4],
            HardwareOptions.Rams[4],
            HardwareOptions.Storages[2],
            HardwareOptions.GraphicsCards[3]);
    }

    /// <summary>Сохраняет каталог в JSON-файл.</summary>
    public void SaveToFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Не указан путь для сохранения файла.", nameof(path));
        }

        var fileModel = new CatalogFileDto
        {
            Version = FileFormatVersion,
            Configurations = Configurations.Select(ToDto).ToList(),
        };

        var json = JsonSerializer.Serialize(fileModel, JsonOptions);
        File.WriteAllText(path, json, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
    }

    /// <summary>
    /// Загружает каталог из JSON-файла. Файл сначала полностью проверяется,
    /// и только потом заменяет текущее содержимое каталога.
    /// </summary>
    public void LoadFromFile(string path)
    {
        if (string.IsNullOrWhiteSpace(path))
        {
            throw new ArgumentException("Не указан путь к загружаемому файлу.", nameof(path));
        }

        var json = File.ReadAllText(path, Encoding.UTF8);

        CatalogFileDto? fileModel;
        try
        {
            fileModel = JsonSerializer.Deserialize<CatalogFileDto>(json, JsonOptions);
        }
        catch (JsonException ex)
        {
            throw new InvalidDataException("Файл не является корректным JSON-файлом каталога.", ex);
        }

        if (fileModel?.Configurations is null)
        {
            throw new InvalidDataException("В файле отсутствует список конфигураций.");
        }

        var loaded = new List<PcConfiguration>();
        var usedIds = new HashSet<Guid>();

        for (var i = 0; i < fileModel.Configurations.Count; i++)
        {
            var configuration = FromDto(fileModel.Configurations[i], i + 1);

            // Дубли идентификаторов в файле недопустимы — заменяем на новый.
            if (configuration.Id == Guid.Empty || !usedIds.Add(configuration.Id))
            {
                configuration = new PcConfiguration(
                    Guid.NewGuid(),
                    configuration.Name,
                    configuration.Processor,
                    configuration.Ram,
                    configuration.Storage,
                    configuration.GraphicsCard,
                    configuration.CreatedAt);

                usedIds.Add(configuration.Id);
            }

            loaded.Add(configuration);
        }

        Configurations.Clear();
        foreach (var configuration in loaded)
        {
            Configurations.Add(configuration);
        }
    }

    private string MakeUniqueCopyName(string sourceName)
    {
        const string prefix = "Копия — ";

        var baseName = prefix + sourceName;
        if (baseName.Length > PcConfiguration.MaxNameLength)
        {
            baseName = baseName[..PcConfiguration.MaxNameLength];
        }

        if (!NameExists(baseName))
        {
            return baseName;
        }

        for (var number = 2; ; number++)
        {
            var suffix = $" ({number})";
            var stemLength = Math.Min(baseName.Length, PcConfiguration.MaxNameLength - suffix.Length);
            var candidate = baseName[..stemLength] + suffix;

            if (!NameExists(candidate))
            {
                return candidate;
            }
        }
    }

    private bool NameExists(string name) =>
        Configurations.Any(c => string.Equals(c.Name, name, StringComparison.OrdinalIgnoreCase));

    private static ConfigurationDto ToDto(PcConfiguration configuration) => new()
    {
        Id = configuration.Id,
        Name = configuration.Name,
        Processor = ToDto(configuration.Processor),
        Ram = ToDto(configuration.Ram),
        Storage = ToDto(configuration.Storage),
        GraphicsCard = ToDto(configuration.GraphicsCard),
        CreatedAt = configuration.CreatedAt,
    };

    private static ComponentDto ToDto(HardwareComponent component) => new()
    {
        Name = component.Name,
        Price = component.Price,
    };

    private static PcConfiguration FromDto(ConfigurationDto? dto, int number)
    {
        if (dto is null)
        {
            throw new InvalidDataException($"Конфигурация № {number} отсутствует в файле.");
        }

        try
        {
            var name = PcConfiguration.NormalizeName(dto.Name);
            var processor = FromComponentDto(dto.Processor, "процессор", number);
            var ram = FromComponentDto(dto.Ram, "оперативная память", number);
            var storage = FromComponentDto(dto.Storage, "накопитель", number);
            var graphicsCard = FromComponentDto(dto.GraphicsCard, "видеокарта", number);

            var id = dto.Id == Guid.Empty ? Guid.NewGuid() : dto.Id;
            var createdAt = dto.CreatedAt == default ? DateTime.Now : dto.CreatedAt;

            return new PcConfiguration(id, name, processor, ram, storage, graphicsCard, createdAt);
        }
        catch (ArgumentException ex)
        {
            throw new InvalidDataException($"Некорректные данные конфигурации № {number}: {ex.Message}", ex);
        }
    }

    private static HardwareComponent FromComponentDto(ComponentDto? dto, string title, int number)
    {
        if (dto is null)
        {
            throw new InvalidDataException($"Конфигурация № {number}: не указано поле «{title}».");
        }

        if (string.IsNullOrWhiteSpace(dto.Name))
        {
            throw new InvalidDataException($"Конфигурация № {number}: пустое название в поле «{title}».");
        }

        if (dto.Price < 0)
        {
            throw new InvalidDataException($"Конфигурация № {number}: отрицательная стоимость в поле «{title}».");
        }

        return new HardwareComponent(dto.Name, dto.Price);
    }

    private sealed class CatalogFileDto
    {
        public int Version { get; set; }

        public List<ConfigurationDto>? Configurations { get; set; }
    }

    private sealed class ConfigurationDto
    {
        public Guid Id { get; set; }

        public string? Name { get; set; }

        public ComponentDto? Processor { get; set; }

        public ComponentDto? Ram { get; set; }

        public ComponentDto? Storage { get; set; }

        public ComponentDto? GraphicsCard { get; set; }

        public DateTime CreatedAt { get; set; }
    }

    private sealed class ComponentDto
    {
        public string? Name { get; set; }

        public decimal Price { get; set; }
    }
}
