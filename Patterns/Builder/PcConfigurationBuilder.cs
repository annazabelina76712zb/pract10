using ComputerCatalog.Models;

namespace ComputerCatalog.Patterns.Builder;

public sealed class PcConfigurationBuilder : IPcConfigurationBuilder
{
    private string? _name;
    private HardwareComponent? _processor;
    private HardwareComponent? _ram;
    private HardwareComponent? _storage;
    private HardwareComponent? _graphicsCard;

    public void Reset()
    {
        _name = null;
        _processor = null;
        _ram = null;
        _storage = null;
        _graphicsCard = null;
    }

    public void SetName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new ArgumentException("Название конфигурации не может быть пустым.");
        }

        _name = name.Trim();
    }

    public void SetProcessor(HardwareComponent processor) =>
        _processor = processor ?? throw new ArgumentNullException(nameof(processor), "Не выбран процессор.");

    public void SetRam(HardwareComponent ram) =>
        _ram = ram ?? throw new ArgumentNullException(nameof(ram), "Не выбран объём оперативной памяти.");

    public void SetStorage(HardwareComponent storage) =>
        _storage = storage ?? throw new ArgumentNullException(nameof(storage), "Не выбран накопитель.");

    public void SetGraphicsCard(HardwareComponent graphicsCard) =>
        _graphicsCard = graphicsCard ?? throw new ArgumentNullException(nameof(graphicsCard), "Не выбрана видеокарта.");

    public PcConfiguration Build()
    {
        if (_name is null)
        {
            throw new InvalidOperationException("Не задано название конфигурации.");
        }

        if (_processor is null)
        {
            throw new InvalidOperationException("Не выбран процессор.");
        }

        if (_ram is null)
        {
            throw new InvalidOperationException("Не выбран объём оперативной памяти.");
        }

        if (_storage is null)
        {
            throw new InvalidOperationException("Не выбран накопитель.");
        }

        if (_graphicsCard is null)
        {
            throw new InvalidOperationException("Не выбрана видеокарта.");
        }

        var configuration = new PcConfiguration(
            Guid.NewGuid(),
            _name,
            _processor,
            _ram,
            _storage,
            _graphicsCard,
            DateTime.Now);

   
        Reset();
        return configuration;
    }
}
