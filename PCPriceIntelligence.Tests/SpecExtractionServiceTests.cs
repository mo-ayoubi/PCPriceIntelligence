using System.Globalization;
using Microsoft.Extensions.Logging.Abstractions;
using web.Services;

namespace PCPriceIntelligence.Tests;

public class SpecExtractionServiceTests
{
    private readonly SpecExtractionService _service = new(NullLogger<SpecExtractionService>.Instance);

    // ---------- CPU ----------

    [Fact]
    public void ExtractCPUSpec_ParsesCoresThreadsAndClockRange()
    {
        var spec = _service.ExtractCPUSpec("AMD Ryzen 7 7800X3D, 8C/16T, 4.20-5.00GHz, boxed ohne Kühler");

        Assert.NotNull(spec);
        Assert.Equal(8, spec.Cores);
        Assert.Equal(16, spec.Threads);
        Assert.Equal(4.20m, spec.BaseClock);
        Assert.Equal(5.00m, spec.BoostClock);
    }

    [Fact]
    public void ExtractCPUSpec_ParsesHybridCoreCount()
    {
        var spec = _service.ExtractCPUSpec("Intel Core i5-14600K, 14C/20T, 3.50-5.30GHz, boxed ohne Kühler");

        Assert.NotNull(spec);
        Assert.Equal(14, spec.Cores);
        Assert.Equal(20, spec.Threads);
        Assert.Equal(3.50m, spec.BaseClock);
        Assert.Equal(5.30m, spec.BoostClock);
    }

    [Fact]
    public void ExtractCPUSpec_SingleClockAndExplicitTdp()
    {
        var spec = _service.ExtractCPUSpec("AMD Ryzen 5 5600, 6-Core, 3.50GHz, 65W");

        Assert.NotNull(spec);
        Assert.Equal(6, spec.Cores);
        Assert.Equal(12, spec.Threads);
        Assert.Equal(3.50m, spec.BaseClock);
        Assert.Equal(3.50m, spec.BoostClock);
        Assert.Equal(65, spec.TDP);
    }

    [Fact]
    public void ExtractCPUSpec_EstimatesTdpFromCoreCount_WhenNotInName()
    {
        var spec = _service.ExtractCPUSpec("AMD Ryzen 9 7950X, 16C/32T, 4.50-5.70GHz, boxed ohne Kühler");

        Assert.NotNull(spec);
        Assert.Equal(125, spec.TDP);
    }

    [Fact]
    public void ExtractCPUSpec_ReturnsNull_WhenNoCoreCount()
    {
        Assert.Null(_service.ExtractCPUSpec("Prozessor ohne Angaben"));
    }

    [Fact]
    public void ExtractCPUSpec_IsCultureIndependent()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            var spec = _service.ExtractCPUSpec("AMD Ryzen 7 7800X3D, 8C/16T, 4.20-5.00GHz");

            Assert.NotNull(spec);
            Assert.Equal(4.20m, spec.BaseClock);
            Assert.Equal(5.00m, spec.BoostClock);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }

    // ---------- RAM ----------

    [Fact]
    public void ExtractRAMSpec_ParsesKitWithTimings()
    {
        var spec = _service.ExtractRAMSpec("Kingston FURY Beast DIMM Kit 32GB, DDR5-6000, CL36-38-38, on-die ECC");

        Assert.NotNull(spec);
        Assert.Equal(32, spec.Capacity);
        Assert.Equal("DDR5", spec.Type);
        Assert.Equal(6000, spec.Speed);
        Assert.Equal(2, spec.ModuleCount);
        Assert.Equal("CL36-38-38", spec.Timings);
    }

    [Fact]
    public void ExtractRAMSpec_ReadsModuleCountFromModuleNotation()
    {
        var spec = _service.ExtractRAMSpec("Corsair Vengeance LPX DIMM Kit 64GB (4x16GB), DDR4-3200, CL16-20-20-38");

        Assert.NotNull(spec);
        Assert.Equal(64, spec.Capacity);
        Assert.Equal("DDR4", spec.Type);
        Assert.Equal(3200, spec.Speed);
        Assert.Equal(4, spec.ModuleCount);
        Assert.Equal("CL16-20-20-38", spec.Timings);
    }

    [Fact]
    public void ExtractRAMSpec_SingleModule()
    {
        var spec = _service.ExtractRAMSpec("Crucial DIMM 16GB, DDR4-3200, CL22-22-22");

        Assert.NotNull(spec);
        Assert.Equal(16, spec.Capacity);
        Assert.Equal(1, spec.ModuleCount);
    }

    [Fact]
    public void ExtractRAMSpec_ReturnsNull_WhenNoCapacity()
    {
        Assert.Null(_service.ExtractRAMSpec("Arbeitsspeicher DDR5-6000"));
    }

    // ---------- Storage ----------

    [Fact]
    public void ExtractStorageSpec_ConvertsTerabytesAndDetectsM2PcieGen()
    {
        var spec = _service.ExtractStorageSpec("Samsung SSD 990 PRO 2TB, M.2 2280 / M-Key / PCIe 4.0 x4");

        Assert.NotNull(spec);
        Assert.Equal(2000, spec.Capacity);
        Assert.Equal("M.2 SSD", spec.Type);
        Assert.Equal("PCIe 4.0", spec.Interface);
    }

    [Fact]
    public void ExtractStorageSpec_DetectsNvme()
    {
        var spec = _service.ExtractStorageSpec("WD_BLACK SN850X NVMe SSD 1TB, M.2 2280 / M-Key / PCIe 4.0 x4");

        Assert.NotNull(spec);
        Assert.Equal(1000, spec.Capacity);
        Assert.Equal("NVMe SSD", spec.Type);
    }

    [Fact]
    public void ExtractStorageSpec_DetectsSata()
    {
        var spec = _service.ExtractStorageSpec("Crucial MX500 SSD 500GB, SATA");

        Assert.NotNull(spec);
        Assert.Equal(500, spec.Capacity);
        Assert.Equal("SATA SSD", spec.Type);
        Assert.Equal("SATA", spec.Interface);
    }

    [Fact]
    public void ExtractStorageSpec_ParsesDecimalCapacity_IndependentOfCulture()
    {
        var original = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentCulture = new CultureInfo("de-DE");
            var spec = _service.ExtractStorageSpec("Samsung SSD PM893 1.92TB, SATA");

            Assert.NotNull(spec);
            Assert.Equal(1920, spec.Capacity);
        }
        finally
        {
            CultureInfo.CurrentCulture = original;
        }
    }
}
