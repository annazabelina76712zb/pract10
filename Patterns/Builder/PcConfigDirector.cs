using ComputerCatalog.Models;

namespace ComputerCatalog.Patterns.Builder;


public sealed class PcConfigDirector
{
    private readonly IPcConfigurationBuilder _builder;

    public PcConfigDirector(IPcConfigurationBuilder builder)
    {
        _builder = builder ?? throw new ArgumentNullException(nameof(builder));
    }


    public PcConfiguration Build(
        string name,
        HardwareComponent processor,
        HardwareComponent ram,
        HardwareComponent storage,
        HardwareComponent graphicsCard)
    {
        _builder.Reset();
        _builder.SetName(name);
        _builder.SetProcessor(processor);
        _builder.SetRam(ram);
        _builder.SetStorage(storage);
        _builder.SetGraphicsCard(graphicsCard);
        return _builder.Build();
    }
}
