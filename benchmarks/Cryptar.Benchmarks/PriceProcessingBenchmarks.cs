namespace Cryptar.Benchmarks;

using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;
using Cryptar.Backend.Hubs;
using Cryptar.Backend.Models;
using Cryptar.Backend.Services;
using Cryptar.Shared.DTOs;
using Microsoft.AspNetCore.SignalR;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

[MemoryDiagnoser]
[Orderer(SummaryOrderPolicy.FastestToSlowest)]
[RankColumn]
public class PriceProcessingBenchmarks
{
    private PriceAggregationService _aggregationService = null!;
    private OpportunityDetectionService _detectionService = null!;
    private PriceUpdateDto _krakenUpdate = null!;
    private PriceUpdateDto _coinbaseUpdate = null!;
    private PriceFeed _feed = null!;

    [GlobalSetup]
    public void Setup()
    {
        // Setup mocks for services
        var mockHubContext = new Mock<IHubContext<ArbitrageHub>>();
        var mockClients = new Mock<IHubClients>();
        var mockClientProxy = new Mock<IClientProxy>();
        mockClients.Setup(c => c.All).Returns(mockClientProxy.Object);
        mockHubContext.Setup(h => h.Clients).Returns(mockClients.Object);

        var orderbookAggregation = new OrderbookAggregationService(NullLogger<OrderbookAggregationService>.Instance);
        var costCalc = new CostCalculationService(NullLogger<CostCalculationService>.Instance);

        _aggregationService = new PriceAggregationService(NullLogger<PriceAggregationService>.Instance, mockHubContext.Object);
        _detectionService = new OpportunityDetectionService(NullLogger<OpportunityDetectionService>.Instance, orderbookAggregation, costCalc);

        _krakenUpdate = new PriceUpdateDto
        {
            Exchange = "Kraken",
            TradingPair = "BTC/EUR",
            BidPrice = 50000.00m,
            AskPrice = 50005.00m,
            Timestamp = DateTimeOffset.UtcNow
        };

        _coinbaseUpdate = new PriceUpdateDto
        {
            Exchange = "Coinbase",
            TradingPair = "BTC/EUR",
            BidPrice = 50150.00m,
            AskPrice = 50155.00m,
            Timestamp = DateTimeOffset.UtcNow
        };

        _feed = new PriceFeed();
        _feed.UpdatePrice(_krakenUpdate);
        _feed.UpdatePrice(_coinbaseUpdate);
    }

    [Benchmark]
    [BenchmarkCategory("Ingestion")]
    public async Task PriceUpdate_Kraken()
    {
        await _aggregationService.UpdatePriceAsync(_krakenUpdate);
    }

    [Benchmark]
    [BenchmarkCategory("Ingestion")]
    public async Task PriceUpdate_Coinbase()
    {
        await _aggregationService.UpdatePriceAsync(_coinbaseUpdate);
    }

    [Benchmark]
    [BenchmarkCategory("Calculation")]
    public decimal CalculateSpread()
    {
        // Calculate spread: buy at Kraken ask, sell at Coinbase bid
        return ArbitrageOpportunityDto.CalculateSpreadPercent(
            _feed.KrakenPrice!.AskPrice,
            _feed.CoinbasePrice!.BidPrice);
    }

    [Benchmark]
    [BenchmarkCategory("Calculation")]
    public async Task<int> DetectOpportunity()
    {
        var results = await _detectionService.DetectOpportunityAsync(_feed);
        return results.Count;
    }

    [Benchmark]
    [BenchmarkCategory("Validation")]
    public bool ValidatePriceUpdate()
    {
        return _krakenUpdate.IsValid();
    }

    [Benchmark]
    [BenchmarkCategory("Validation")]
    public bool CheckStaleness()
    {
        return _krakenUpdate.IsStale(DateTimeOffset.UtcNow);
    }

    [Benchmark]
    [BenchmarkCategory("Calculation")]
    public decimal CalculateFees()
    {
        return ExchangeFees.Kraken.CalculateTakerFee(50000m) + ExchangeFees.Coinbase.CalculateTakerFee(50155m);
    }

    [Benchmark]
    [BenchmarkCategory("FullPipeline")]
    public async Task<int> EndToEnd_PriceToOpportunity()
    {
        await _aggregationService.UpdatePriceAsync(_krakenUpdate);
        await _aggregationService.UpdatePriceAsync(_coinbaseUpdate);
        var feed = _aggregationService.GetPriceFeed("BTC/EUR");
        var results = await _detectionService.DetectOpportunityAsync(feed!);
        return results.Count;
    }
}

