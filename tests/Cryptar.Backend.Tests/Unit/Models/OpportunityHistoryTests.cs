namespace Cryptar.Backend.Tests.Unit.Models;

using System;
using System.Linq;
using Cryptar.Backend.Models;
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Xunit;

public class OpportunityHistoryTests
{
    [Fact]
    public void OpportunityHistory_ShouldInitializeWithCorrectCapacity()
    {
        // Arrange
        var capacity = 10;

        // Act
        var history = new OpportunityHistory(capacity);

        // Assert
        history.Capacity.Should().Be(capacity);
        history.Count.Should().Be(0);
    }

    [Fact]
    public void Add_ShouldStoreOpportunity_WhenHistoryIsNotFull()
    {
        // Arrange
        var history = new OpportunityHistory(10);
        var opportunity = CreateTestOpportunity();

        // Act
        history.Add(opportunity);

        // Assert
        history.Count.Should().Be(1);
        history.GetAll().Should().Contain(opportunity);
    }

    [Fact]
    public void Add_ShouldMaintainInsertionOrder()
    {
        // Arrange
        var history = new OpportunityHistory(10);
        var opp1 = CreateTestOpportunity(buyPrice: 50000.00m);
        var opp2 = CreateTestOpportunity(buyPrice: 51000.00m);
        var opp3 = CreateTestOpportunity(buyPrice: 52000.00m);

        // Act
        history.Add(opp1);
        history.Add(opp2);
        history.Add(opp3);

        // Assert
        var all = history.GetAll().ToList();
        all.Should().HaveCount(3);
        // Most recent first (opp3, opp2, opp1)
        all[0].BuyPrice.Should().Be(52000.00m);
        all[1].BuyPrice.Should().Be(51000.00m);
        all[2].BuyPrice.Should().Be(50000.00m);
    }

    [Fact]
    public void Add_ShouldEvictOldestEntry_WhenCapacityExceeded()
    {
        // Arrange
        var history = new OpportunityHistory(3);
        var opp1 = CreateTestOpportunity(buyPrice: 50000.00m);
        var opp2 = CreateTestOpportunity(buyPrice: 51000.00m);
        var opp3 = CreateTestOpportunity(buyPrice: 52000.00m);
        var opp4 = CreateTestOpportunity(buyPrice: 53000.00m);

        // Act
        history.Add(opp1);
        history.Add(opp2);
        history.Add(opp3);
        history.Add(opp4); // Should evict opp1

        // Assert
        var all = history.GetAll().ToList();
        all.Should().HaveCount(3);
        all.Should().NotContain(opp1, "oldest entry should be evicted");
        // Most recent first (opp4, opp3, opp2)
        all[0].BuyPrice.Should().Be(53000.00m);
        all[1].BuyPrice.Should().Be(52000.00m);
        all[2].BuyPrice.Should().Be(51000.00m);
    }

    [Fact]
    public void Add_ShouldMaintainLast10Opportunities_WhenMoreThan10Added()
    {
        // Arrange
        var history = new OpportunityHistory(10);

        // Act
        for (int i = 0; i < 15; i++)
        {
            history.Add(CreateTestOpportunity(buyPrice: 50000.00m + i));
        }

        // Assert
        history.Count.Should().Be(10);
        var all = history.GetAll().ToList();
        all.Should().HaveCount(10);
        // Should contain opportunities 5-14 (last 10), most recent first
        all[0].BuyPrice.Should().Be(50014.00m); // Most recent (index 14)
        all[9].BuyPrice.Should().Be(50005.00m); // Oldest remaining (index 5)
    }

    [Fact]
    public void GetAll_ShouldReturnMostRecentFirst()
    {
        // Arrange
        var history = new OpportunityHistory(10);
        var opp1 = CreateTestOpportunity(detectedAt: DateTimeOffset.UtcNow.AddMinutes(-3));
        var opp2 = CreateTestOpportunity(detectedAt: DateTimeOffset.UtcNow.AddMinutes(-2));
        var opp3 = CreateTestOpportunity(detectedAt: DateTimeOffset.UtcNow.AddMinutes(-1));

        history.Add(opp1);
        history.Add(opp2);
        history.Add(opp3);

        // Act
        var all = history.GetAll().ToList();

        // Assert
        all.Should().HaveCount(3);
        all[0].Should().Be(opp3, "most recent should be first");
        all[1].Should().Be(opp2);
        all[2].Should().Be(opp1, "oldest should be last");
    }

    [Fact]
    public void GetLatest_ShouldReturnMostRecentOpportunity()
    {
        // Arrange
        var history = new OpportunityHistory(10);
        var opp1 = CreateTestOpportunity(buyPrice: 50000.00m);
        var opp2 = CreateTestOpportunity(buyPrice: 51000.00m);
        var opp3 = CreateTestOpportunity(buyPrice: 52000.00m);

        history.Add(opp1);
        history.Add(opp2);
        history.Add(opp3);

        // Act
        var latest = history.GetLatest();

        // Assert
        latest.Should().Be(opp3);
    }

    [Fact]
    public void GetLatest_ShouldReturnNull_WhenHistoryIsEmpty()
    {
        // Arrange
        var history = new OpportunityHistory(10);

        // Act
        var latest = history.GetLatest();

        // Assert
        latest.Should().BeNull();
    }

    [Fact]
    public void Clear_ShouldRemoveAllOpportunities()
    {
        // Arrange
        var history = new OpportunityHistory(10);
        history.Add(CreateTestOpportunity());
        history.Add(CreateTestOpportunity());
        history.Add(CreateTestOpportunity());

        // Act
        history.Clear();

        // Assert
        history.Count.Should().Be(0);
        history.GetAll().Should().BeEmpty();
    }

    [Fact]
    public async System.Threading.Tasks.Task IsThreadSafe_ShouldHandleConcurrentAdds()
    {
        // Arrange
        var history = new OpportunityHistory(100);
        var tasks = Enumerable.Range(0, 50)
            .Select(i => System.Threading.Tasks.Task.Run(() =>
            {
                history.Add(CreateTestOpportunity(buyPrice: 50000.00m + i));
            }))
            .ToArray();

        // Act
        await System.Threading.Tasks.Task.WhenAll(tasks);

        // Assert
        history.Count.Should().Be(50, "all opportunities should be added");
    }

    #region Phase 3.7: Continuous Stream Enhancement Tests

    [Fact]
    public void Add_ShouldStoreViableComparisons()
    {
        // Arrange
        var history = new OpportunityHistory(10);
        var viable = CreateTestOpportunity(
            buyPrice: 50000.00m,
            viabilityStatus: ViabilityStatus.Viable
        );

        // Act
        history.Add(viable);

        // Assert
        history.Count.Should().Be(1);
        history.GetAll().First().ViabilityStatus.Should().Be(ViabilityStatus.Viable);
    }

    [Fact]
    public void Add_ShouldStoreNonViableComparisons()
    {
        // Arrange
        var history = new OpportunityHistory(10);
        var nonViable = CreateTestOpportunity(
            buyPrice: 50000.00m,
            viabilityStatus: ViabilityStatus.NonViable
        );

        // Act
        history.Add(nonViable);

        // Assert
        history.Count.Should().Be(1);
        history.GetAll().First().ViabilityStatus.Should().Be(ViabilityStatus.NonViable);
    }

    [Fact]
    public void Add_ShouldStoreLossComparisons()
    {
        // Arrange
        var history = new OpportunityHistory(10);
        var loss = CreateTestOpportunity(
            buyPrice: 50000.00m,
            viabilityStatus: ViabilityStatus.Loss
        );

        // Act
        history.Add(loss);

        // Assert
        history.Count.Should().Be(1);
        history.GetAll().First().ViabilityStatus.Should().Be(ViabilityStatus.Loss);
    }

    [Fact]
    public void Add_ShouldStoreAllViabilityStatuses_InMixedScenario()
    {
        // Arrange: Phase 3.7 - history stores ALL comparisons regardless of viability
        var history = new OpportunityHistory(10);
        var viable = CreateTestOpportunity(buyPrice: 50000.00m, viabilityStatus: ViabilityStatus.Viable);
        var nonViable = CreateTestOpportunity(buyPrice: 51000.00m, viabilityStatus: ViabilityStatus.NonViable);
        var loss = CreateTestOpportunity(buyPrice: 52000.00m, viabilityStatus: ViabilityStatus.Loss);

        // Act
        history.Add(viable);
        history.Add(nonViable);
        history.Add(loss);

        // Assert
        var all = history.GetAll().ToList();
        all.Should().HaveCount(3, "all viability statuses should be stored");
        all[0].ViabilityStatus.Should().Be(ViabilityStatus.Loss, "most recent");
        all[1].ViabilityStatus.Should().Be(ViabilityStatus.NonViable);
        all[2].ViabilityStatus.Should().Be(ViabilityStatus.Viable, "oldest");
    }

    #endregion

    private static ArbitrageOpportunityDto CreateTestOpportunity(
        decimal buyPrice = 50000.00m,
        DateTimeOffset? detectedAt = null,
        ViabilityStatus viabilityStatus = ViabilityStatus.Viable)
    {
        return new ArbitrageOpportunityDto
        {
            Id = Guid.NewGuid(),
            BuyExchange = "Kraken",
            SellExchange = "Coinbase",
            TradingPair = "BTC/EUR",
            BuyPrice = buyPrice,
            SellPrice = buyPrice + 500.00m,
            SpreadPercent = 1.00m,
            EstimatedProfitPercent = 0.14m,
            DetectedAt = detectedAt ?? DateTimeOffset.UtcNow,
            ViabilityStatus = viabilityStatus
        };
    }
}

