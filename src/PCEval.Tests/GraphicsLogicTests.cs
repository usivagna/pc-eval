using PCEval.Models;
using PCEval.Services;
using Xunit;

namespace PCEval.Tests;

public class GraphicsLogicTests
{
    [Fact]
    public void Fastest_PicksTheRealGamingChip()
    {
        GpuInfo[] gpus =
        [
            new("Intel(R) Iris(R) Xe Graphics", null),
            new("Microsoft Remote Display Adapter", null),
            new("NVIDIA GeForce RTX 4060 Laptop GPU", 8),
        ];
        Assert.Equal("NVIDIA GeForce RTX 4060 Laptop GPU", GraphicsLogic.Fastest(gpus)!.Name);
    }

    [Fact]
    public void Fastest_OnlyVirtualScreens_IsNull() =>
        Assert.Null(GraphicsLogic.Fastest([new("Microsoft Basic Display Adapter", null), new("DisplayLink USB Device", null)]));

    [Fact]
    public void Rate_UnnamedRadeon_DependsOnTheProcessor()
    {
        string[] slowestFirst =
        [
            "AMD Ryzen 5 7520U with Radeon Graphics",
            "AMD Ryzen 5 5500U with Radeon Graphics",
            "AMD Ryzen Z2 A",
            "AMD Ryzen 7 PRO 6850U with Radeon Graphics",
            "AMD Ryzen Z1 Extreme",
        ];
        var speeds = slowestFirst.Select(cpu => GraphicsLogic.Rate(new GpuInfo("AMD Radeon(TM) Graphics", null), cpu)!.Value).ToList();
        Assert.Equal(speeds.Distinct().Order(), speeds);
    }

    [Fact]
    public void Rate_IntelGraphics_DependsOnTheProcessor()
    {
        string[] slowestFirst = ["Intel(R) N150", "Intel(R) Core(TM) 5 320", "Intel(R) Core(TM) Ultra 7 155U", "Intel(R) Core(TM) Ultra 7 355"];
        var speeds = slowestFirst.Select(cpu => GraphicsLogic.Rate(new GpuInfo("Intel(R) Graphics", null), cpu)!.Value).ToList();
        Assert.Equal(speeds.Distinct().Order(), speeds);
    }

    [Theory]
    [InlineData("NVIDIA GeForce GTX 860M", "AMD Radeon(TM) 860M Graphics")]            // same number, very different chips
    [InlineData("NVIDIA GeForce RTX 4070 Laptop GPU", "NVIDIA GeForce RTX 4070")]      // laptop and desktop
    [InlineData("NVIDIA GeForce RTX 2080 with Max-Q Design", "NVIDIA GeForce RTX 2080")]
    [InlineData("Radeon RX550/550 Series", "Radeon (TM) RX 480 Graphics")]
    [InlineData("AMD Radeon(TM) RX Vega 10 Graphics", "Radeon RX Vega")]               // built-in Vega and the gaming card
    [InlineData("AMD Radeon 530", "AMD Radeon (TM) R9 390 Series")]
    public void Rate_LookalikeNames_AreToldApart(string slower, string faster) =>
        Assert.True(GraphicsLogic.Rate(new GpuInfo(slower, 4)) < GraphicsLogic.Rate(new GpuInfo(faster, 4)));

    [Fact]
    public void Rate_UnknownCard_UsesItsMemory_OtherwiseStaysUnknown()
    {
        Assert.NotNull(GraphicsLogic.Rate(new GpuInfo("Brand New Graphics 1", 12)));
        Assert.Null(GraphicsLogic.Rate(new GpuInfo("Brand New Graphics 1", null)));
    }

    [Theory]
    [InlineData("NVIDIA GeForce RTX 4060 Laptop GPU", true)]
    [InlineData("AMD Radeon RX 7700S", true)]
    [InlineData("Intel(R) Arc(TM) A370M Graphics", true)]
    [InlineData("AMD Radeon (TM) R9 390 Series", true)]
    [InlineData("Radeon RX550/550 Series", true)]
    [InlineData("AMD Radeon(TM) 780M Graphics", false)]
    [InlineData("NVIDIA RTX Spark N1X", false)]
    [InlineData("AMD Radeon(TM) R7 Graphics", false)]
    [InlineData("Intel(R) Arc(TM) 140V GPU (16GB)", false)]
    [InlineData("Intel(R) Arc(TM) B390 GPU", false)]
    [InlineData("AMD Radeon(TM) RX Vega 10 Graphics", false)]
    public void IsSeparateCard_TellsCardsFromBuiltIn(string name, bool expected) =>
        Assert.Equal(expected, GraphicsLogic.IsSeparateCard(name));
}
