namespace Cryptar.Backend.Tests.Helpers;

using Cryptar.Backend.Services;
using Microsoft.Extensions.Logging.Abstractions;

/// <summary>
/// Helper methods for creating test instances
/// </summary>
public static class TestHelpers
{
    /// <summary>
    /// Creates a mock CostCalculationService for testing
    /// </summary>
    public static CostCalculationService CreateMockCostCalculationService()
    {
        return new CostCalculationService(NullLogger<CostCalculationService>.Instance);
    }
}

