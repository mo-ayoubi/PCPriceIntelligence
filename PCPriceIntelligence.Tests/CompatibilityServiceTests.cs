using Domain.Entities;
using Domain.Enums;
using web.Services;

namespace PCPriceIntelligence.Tests;

public class CompatibilityServiceTests
{
    private readonly CompatibilityService _service = new();

    private static Component Ram(string type, int modules = 2, int capacity = 32) => new()
    {
        Type = ComponentType.RAM,
        RAMSpec = new RAMSpecification { Type = type, ModuleCount = modules, Capacity = capacity }
    };

    private static Component Board(string memoryType, string formFactor = "ATX", int? slots = 4) => new()
    {
        Type = ComponentType.Motherboard,
        MotherboardSpec = new MotherboardSpec { MemoryType = memoryType, FormFactor = formFactor, MemorySlots = slots }
    };

    private static Component Case(string formFactor, int? maxGpuLength = null) => new()
    {
        Type = ComponentType.Case,
        CaseSpec = new CaseSpecification { FormFactor = formFactor, MaxGPULengthMM = maxGpuLength }
    };

    private static Component Cpu(int tdp) => new()
    {
        Type = ComponentType.CPU,
        CPUSpec = new CPUSpecification { TDP = tdp }
    };

    private static Component Gpu(int? tdp = null, int? lengthMm = null) => new()
    {
        Type = ComponentType.GPU,
        GPUSpec = new GPUSpecification { MemoryType = "GDDR6", TDP = tdp, LengthMM = lengthMm }
    };

    private static Component Psu(int wattage) => new()
    {
        Type = ComponentType.PSU,
        PSUSpec = new PSUSpecification { Wattage = wattage }
    };

    [Fact]
    public void EmptySelection_IsCompatible()
    {
        var result = _service.RunPreCompatibilityChecks(new Dictionary<ComponentType, Component>());

        Assert.True(result.Compatible);
        Assert.Empty(result.Errors);
    }

    [Fact]
    public void RamTypeMismatch_IsReported()
    {
        var result = _service.RunPreCompatibilityChecks(new Dictionary<ComponentType, Component>
        {
            [ComponentType.RAM] = Ram("DDR4"),
            [ComponentType.Motherboard] = Board("DDR5")
        });

        Assert.False(result.Compatible);
        Assert.Contains("RAM type does not match motherboard.", result.Errors);
    }

    [Fact]
    public void RamModulesExceedingSlots_IsReported()
    {
        var result = _service.RunPreCompatibilityChecks(new Dictionary<ComponentType, Component>
        {
            [ComponentType.RAM] = Ram("DDR5", modules: 4),
            [ComponentType.Motherboard] = Board("DDR5", slots: 2)
        });

        Assert.Contains("RAM module count exceeds motherboard slots.", result.Errors);
    }

    [Fact]
    public void WeakPsu_IsReportedWithEstimatedLoad()
    {
        // Estimated load = CPU TDP + 1.5 x GPU TDP + 100 W baseline = 120 + 450 + 100 = 670 W
        var result = _service.RunPreCompatibilityChecks(new Dictionary<ComponentType, Component>
        {
            [ComponentType.CPU] = Cpu(120),
            [ComponentType.GPU] = Gpu(tdp: 300),
            [ComponentType.PSU] = Psu(550)
        });

        Assert.False(result.Compatible);
        Assert.Contains("PSU wattage insufficient: 550W < recommended ~670W", result.Errors);
    }

    [Fact]
    public void SufficientPsu_IsCompatible()
    {
        var result = _service.RunPreCompatibilityChecks(new Dictionary<ComponentType, Component>
        {
            [ComponentType.CPU] = Cpu(120),
            [ComponentType.GPU] = Gpu(tdp: 300),
            [ComponentType.PSU] = Psu(750)
        });

        Assert.True(result.Compatible);
    }

    [Fact]
    public void GpuLongerThanCaseAllows_IsReported()
    {
        var result = _service.RunPreCompatibilityChecks(new Dictionary<ComponentType, Component>
        {
            [ComponentType.GPU] = Gpu(lengthMm: 340),
            [ComponentType.Case] = Case("ATX Midi Tower", maxGpuLength: 330)
        });

        Assert.Contains("GPU is too long for the selected case.", result.Errors);
    }

    [Fact]
    public void AtxBoardInMiniItxCase_IsReported()
    {
        var result = _service.RunPreCompatibilityChecks(new Dictionary<ComponentType, Component>
        {
            [ComponentType.Motherboard] = Board("DDR5", formFactor: "ATX"),
            [ComponentType.Case] = Case("Mini-ITX")
        });

        Assert.Contains("Motherboard form factor (ATX) is not supported by the case.", result.Errors);
    }

    [Fact]
    public void MicroAtxBoardInAtxCase_IsCompatible()
    {
        var result = _service.RunPreCompatibilityChecks(new Dictionary<ComponentType, Component>
        {
            [ComponentType.Motherboard] = Board("DDR5", formFactor: "Micro-ATX"),
            [ComponentType.Case] = Case("ATX Midi Tower")
        });

        Assert.True(result.Compatible);
    }
}
