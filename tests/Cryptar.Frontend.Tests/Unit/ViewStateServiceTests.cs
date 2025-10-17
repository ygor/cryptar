namespace Cryptar.Frontend.Tests.Unit;

using System;
using Cryptar.Frontend.Models;
using Cryptar.Frontend.Services;
using Cryptar.Shared.DTOs;
using FluentAssertions;
using Xunit;

/// <summary>
/// Unit tests for ViewStateService (Feature 002 - Phase 4 - T040).
/// Tests state transitions, event notifications, and filter persistence.
/// </summary>
public class ViewStateServiceTests
{
    [Fact]
    public void Constructor_ShouldInitializeWithDefaultState()
    {
        // Act
        var service = new ViewStateService();

        // Assert
        service.CurrentState.Should().NotBeNull();
        service.CurrentState.ActiveView.Should().Be("Best");
        service.CurrentState.PageNumber.Should().Be(1);
        service.CurrentState.PageSize.Should().Be(20);
    }

    [Fact]
    public void SetActiveView_ShouldUpdateActiveView()
    {
        // Arrange
        var service = new ViewStateService();

        // Act
        service.SetActiveView("ByPair");

        // Assert
        service.CurrentState.ActiveView.Should().Be("ByPair");
    }

    [Theory]
    [InlineData("Best")]
    [InlineData("ByPair")]
    [InlineData("ByExchange")]
    public void SetActiveView_ShouldAcceptValidViewNames(string viewName)
    {
        // Arrange
        var service = new ViewStateService();

        // Act
        service.SetActiveView(viewName);

        // Assert
        service.CurrentState.ActiveView.Should().Be(viewName);
    }

    [Theory]
    [InlineData("")]
    [InlineData(null)]
    [InlineData("InvalidView")]
    public void SetActiveView_ShouldThrow_WhenInvalidViewName(string? invalidViewName)
    {
        // Arrange
        var service = new ViewStateService();

        // Act & Assert
        var act = () => service.SetActiveView(invalidViewName!);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void SetActiveView_ShouldResetPageNumber()
    {
        // Arrange
        var service = new ViewStateService();
        service.SetPagination(5); // Go to page 5

        // Act
        service.SetActiveView("ByPair");

        // Assert
        service.CurrentState.PageNumber.Should().Be(1, "page number should reset when changing views");
    }

    [Fact]
    public void SetActiveView_ShouldTriggerStateChangedEvent()
    {
        // Arrange
        var service = new ViewStateService();
        ViewState? capturedState = null;
        int eventCount = 0;

        service.OnStateChanged += state =>
        {
            capturedState = state;
            eventCount++;
        };

        // Act
        service.SetActiveView("ByExchange");

        // Assert
        eventCount.Should().Be(1, "event should fire once");
        capturedState.Should().NotBeNull();
        capturedState!.ActiveView.Should().Be("ByExchange");
    }

    [Fact]
    public void ApplyFilters_ShouldUpdateFilters()
    {
        // Arrange
        var service = new ViewStateService();
        var newFilter = new OpportunityFilter
        {
            SelectedPairs = new System.Collections.Generic.HashSet<string> { "BTC/EUR" },
            MinProfitThreshold = 1.5m
        };

        // Act
        service.ApplyFilters(newFilter);

        // Assert
        service.CurrentState.Filters.Should().Be(newFilter);
    }

    [Fact]
    public void ApplyFilters_ShouldResetPageNumber()
    {
        // Arrange
        var service = new ViewStateService();
        service.SetPagination(3);
        var newFilter = new OpportunityFilter();

        // Act
        service.ApplyFilters(newFilter);

        // Assert
        service.CurrentState.PageNumber.Should().Be(1, "page number should reset when filters change");
    }

    [Fact]
    public void ApplyFilters_ShouldThrow_WhenFiltersAreNull()
    {
        // Arrange
        var service = new ViewStateService();

        // Act & Assert
        var act = () => service.ApplyFilters(null!);
        act.Should().Throw<ArgumentNullException>();
    }

    [Fact]
    public void ApplyFilters_ShouldTriggerStateChangedEvent()
    {
        // Arrange
        var service = new ViewStateService();
        int eventCount = 0;
        service.OnStateChanged += _ => eventCount++;

        var newFilter = new OpportunityFilter();

        // Act
        service.ApplyFilters(newFilter);

        // Assert
        eventCount.Should().Be(1);
    }

    [Fact]
    public void SetSorting_ShouldUpdateSortCriteria()
    {
        // Arrange
        var service = new ViewStateService();

        // Act
        service.SetSorting("Spread", "Asc");

        // Assert
        service.CurrentState.Filters.SortBy.Should().Be("Spread");
        service.CurrentState.Filters.SortDirection.Should().Be("Asc");
    }

    [Theory]
    [InlineData("", "Desc")]
    [InlineData(null, "Desc")]
    [InlineData("NetProfit", "")]
    [InlineData("NetProfit", null)]
    public void SetSorting_ShouldThrow_WhenInvalidParameters(string? sortBy, string? sortDirection)
    {
        // Arrange
        var service = new ViewStateService();

        // Act & Assert
        var act = () => service.SetSorting(sortBy!, sortDirection!);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void SetSorting_ShouldTriggerStateChangedEvent()
    {
        // Arrange
        var service = new ViewStateService();
        int eventCount = 0;
        service.OnStateChanged += _ => eventCount++;

        // Act
        service.SetSorting("Timestamp", "Asc");

        // Assert
        eventCount.Should().Be(1);
    }

    [Fact]
    public void SetPagination_ShouldUpdatePageNumber()
    {
        // Arrange
        var service = new ViewStateService();

        // Act
        service.SetPagination(5);

        // Assert
        service.CurrentState.PageNumber.Should().Be(5);
        service.CurrentState.PageSize.Should().Be(20, "page size should remain default");
    }

    [Fact]
    public void SetPagination_ShouldUpdatePageSize_WhenProvided()
    {
        // Arrange
        var service = new ViewStateService();

        // Act
        service.SetPagination(2, 50);

        // Assert
        service.CurrentState.PageNumber.Should().Be(2);
        service.CurrentState.PageSize.Should().Be(50);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SetPagination_ShouldThrow_WhenInvalidPageNumber(int invalidPageNumber)
    {
        // Arrange
        var service = new ViewStateService();

        // Act & Assert
        var act = () => service.SetPagination(invalidPageNumber);
        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void SetPagination_ShouldThrow_WhenInvalidPageSize(int invalidPageSize)
    {
        // Arrange
        var service = new ViewStateService();

        // Act & Assert
        var act = () => service.SetPagination(1, invalidPageSize);
        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void SetPagination_ShouldTriggerStateChangedEvent()
    {
        // Arrange
        var service = new ViewStateService();
        int eventCount = 0;
        service.OnStateChanged += _ => eventCount++;

        // Act
        service.SetPagination(3);

        // Assert
        eventCount.Should().Be(1);
    }

    [Fact]
    public void SetSelectedTradingPair_ShouldUpdateSelection()
    {
        // Arrange
        var service = new ViewStateService();

        // Act
        service.SetSelectedTradingPair("BTC/EUR");

        // Assert
        service.CurrentState.SelectedTradingPair.Should().Be("BTC/EUR");
    }

    [Fact]
    public void SetSelectedTradingPair_ShouldAllowNull()
    {
        // Arrange
        var service = new ViewStateService();
        service.SetSelectedTradingPair("BTC/EUR");

        // Act
        service.SetSelectedTradingPair(null);

        // Assert
        service.CurrentState.SelectedTradingPair.Should().BeNull();
    }

    [Fact]
    public void SetSelectedExchangeCombination_ShouldUpdateSelection()
    {
        // Arrange
        var service = new ViewStateService();

        // Act
        service.SetSelectedExchangeCombination("Kraken↔Coinbase");

        // Assert
        service.CurrentState.SelectedExchangeCombination.Should().Be("Kraken↔Coinbase");
    }

    [Fact]
    public void SetSelectedExchangeCombination_ShouldAllowNull()
    {
        // Arrange
        var service = new ViewStateService();
        service.SetSelectedExchangeCombination("Kraken↔Coinbase");

        // Act
        service.SetSelectedExchangeCombination(null);

        // Assert
        service.CurrentState.SelectedExchangeCombination.Should().BeNull();
    }

    [Fact]
    public void Reset_ShouldResetToDefaultState()
    {
        // Arrange
        var service = new ViewStateService();
        service.SetActiveView("ByPair");
        service.SetPagination(5, 50);
        service.SetSelectedTradingPair("BTC/EUR");
        service.ApplyFilters(new OpportunityFilter { MinProfitThreshold = 2.0m });

        // Act
        service.Reset();

        // Assert
        service.CurrentState.ActiveView.Should().Be("Best");
        service.CurrentState.PageNumber.Should().Be(1);
        service.CurrentState.PageSize.Should().Be(20);
        service.CurrentState.SelectedTradingPair.Should().BeNull();
        service.CurrentState.Filters.MinProfitThreshold.Should().Be(-2m); // Updated default
    }

    [Fact]
    public void Reset_ShouldTriggerStateChangedEvent()
    {
        // Arrange
        var service = new ViewStateService();
        int eventCount = 0;
        service.OnStateChanged += _ => eventCount++;

        // Act
        service.Reset();

        // Assert
        eventCount.Should().Be(1);
    }

    [Fact]
    public void StateChanges_ShouldPreserveFiltersDuringViewSwitch()
    {
        // Arrange
        var service = new ViewStateService();
        var filter = new OpportunityFilter
        {
            SelectedPairs = new System.Collections.Generic.HashSet<string> { "BTC/EUR" },
            MinProfitThreshold = 1.5m
        };
        service.ApplyFilters(filter);

        // Act
        service.SetActiveView("ByPair");

        // Assert
        service.CurrentState.Filters.SelectedPairs.Should().Contain("BTC/EUR", "filters should persist during view switch");
        service.CurrentState.Filters.MinProfitThreshold.Should().Be(1.5m);
    }

    [Fact]
    public void MultipleSubscribers_ShouldAllReceiveNotifications()
    {
        // Arrange
        var service = new ViewStateService();
        int subscriber1Count = 0;
        int subscriber2Count = 0;
        int subscriber3Count = 0;

        service.OnStateChanged += _ => subscriber1Count++;
        service.OnStateChanged += _ => subscriber2Count++;
        service.OnStateChanged += _ => subscriber3Count++;

        // Act
        service.SetActiveView("ByPair");

        // Assert
        subscriber1Count.Should().Be(1);
        subscriber2Count.Should().Be(1);
        subscriber3Count.Should().Be(1);
    }
}

