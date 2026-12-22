using ComputerCatalog.Models;

namespace ComputerCatalog.Data;

/// <summary>
/// Справочник доступных комплектующих для выпадающих списков.
/// </summary>
public static class HardwareOptions
{
    public static IReadOnlyList<HardwareComponent> Processors { get; } = new List<HardwareComponent>
    {
        new("Intel Core i3-12100F", 7_500),
        new("Intel Core i5-12400F", 11_500),
        new("AMD Ryzen 5 5600", 9_000),
        new("AMD Ryzen 5 7500F", 15_500),
        new("Intel Core i5-13600KF", 24_000),
        new("AMD Ryzen 7 7800X3D", 36_000),
    }.AsReadOnly();

    public static IReadOnlyList<HardwareComponent> Rams { get; } = new List<HardwareComponent>
    {
        new("8 ГБ DDR4", 2_500),
        new("16 ГБ DDR4", 4_500),
        new("32 ГБ DDR4", 8_500),
        new("16 ГБ DDR5", 6_500),
        new("32 ГБ DDR5", 12_500),
        new("64 ГБ DDR5", 24_000),
    }.AsReadOnly();

    public static IReadOnlyList<HardwareComponent> Storages { get; } = new List<HardwareComponent>
    {
        new("SSD 512 ГБ SATA", 3_500),
        new("SSD 1 ТБ NVMe", 6_500),
        new("SSD 2 ТБ NVMe", 12_500),
        new("HDD 1 ТБ", 4_000),
        new("HDD 2 ТБ", 6_000),
        new("SSD 4 ТБ NVMe", 26_000),
    }.AsReadOnly();

    public static IReadOnlyList<HardwareComponent> GraphicsCards { get; } = new List<HardwareComponent>
    {
        new("Без дискретной видеокарты", 0),
        new("GeForce RTX 3050 8 ГБ", 20_000),
        new("GeForce RTX 4060 8 ГБ", 32_000),
        new("GeForce RTX 4070 Super 12 ГБ", 65_000),
        new("Radeon RX 6600 8 ГБ", 19_000),
        new("Radeon RX 7800 XT 16 ГБ", 60_000),
    }.AsReadOnly();
}
