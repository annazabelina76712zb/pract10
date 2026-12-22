using ComputerCatalog.Models;

namespace ComputerCatalog.Patterns.Builder;

public interface IPcConfigurationBuilder
{
    void Reset();

    void SetName(string name);

    void SetProcessor(HardwareComponent processor);

    void SetRam(HardwareComponent ram);

    void SetStorage(HardwareComponent storage);

    void SetGraphicsCard(HardwareComponent graphicsCard);


    PcConfiguration Build();
}
