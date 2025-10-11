namespace Cryptar.Backend.Tests.Contract;

using System;
using System.Text.Json;
using Cryptar.Backend.Tests.Helpers;
using FluentAssertions;
using Xunit;

/// <summary>
/// Contract tests for Bitvavo WebSocket v2 API ticker messages.
/// These tests verify adherence to the Bitvavo API specification.
/// 
/// Contract files location: contracts/bitvavo/v2/websocket/ticker/
/// Contract specification: specs/002-multi-exchange-multi-pair/contracts/bitvavo/websocket/ticker/README.md
/// 
/// All tests load JSON from contract files (single source of truth).
/// NEVER hard-code JSON in tests - always use ContractExamples.LoadBitvavo().
/// </summary>
public class BitvvoWebSocketContractTests
{
    private const string ContractPath = "v2/websocket/ticker";

    [Fact]
    public void ValidTickerBtcEur_ShouldParseSuccessfully()
    {
        // Arrange - Load from contract file
        var json = ContractExamples.LoadBitvavo("valid-ticker-btc-eur.json");

        // Act
        var parseResult = TryParseBitvavoTickerMessage(json);

        // Assert
        parseResult.Success.Should().BeTrue(
            "valid-ticker-btc-eur.json should parse successfully per Bitvavo contract");
        parseResult.Event.Should().Be("ticker");
        parseResult.Market.Should().Be("BTC-EUR");
        parseResult.Bid.Should().BeGreaterThan(0);
        parseResult.Ask.Should().BeGreaterThan(0);
        parseResult.Ask.Should().BeGreaterThanOrEqualTo(parseResult.Bid, "ask must be >= bid");
        parseResult.Timestamp.Should().NotBe(0);
    }

    [Fact]
    public void ValidTickerEthUsd_ShouldParseSuccessfully()
    {
        // Arrange - Load from contract file
        var json = ContractExamples.LoadBitvavo("valid-ticker-eth-usd.json");

        // Act
        var parseResult = TryParseBitvavoTickerMessage(json);

        // Assert
        parseResult.Success.Should().BeTrue(
            "valid-ticker-eth-usd.json should parse successfully per Bitvavo contract");
        parseResult.Event.Should().Be("ticker");
        parseResult.Market.Should().Be("ETH-USD");
        parseResult.Bid.Should().BeGreaterThan(0);
        parseResult.Ask.Should().BeGreaterThan(0);
        parseResult.Ask.Should().BeGreaterThanOrEqualTo(parseResult.Bid, "ask must be >= bid");
        parseResult.Timestamp.Should().NotBe(0);
    }

    [Fact]
    public void ValidTickerMinimal_ShouldParseSuccessfully()
    {
        // Arrange - Load from contract file
        var json = ContractExamples.LoadBitvavo("valid-ticker-minimal.json");

        // Act
        var parseResult = TryParseBitvavoTickerMessage(json);

        // Assert
        parseResult.Success.Should().BeTrue(
            "valid-ticker-minimal.json should parse successfully per Bitvavo contract");
        parseResult.Event.Should().Be("ticker");
        parseResult.Market.Should().NotBeNullOrEmpty();
        parseResult.Bid.Should().BeGreaterThan(0);
        parseResult.Ask.Should().BeGreaterThan(0);
        parseResult.Timestamp.Should().NotBe(0);
    }

    [Fact]
    public void InvalidMissingTimestamp_ShouldBeRejected()
    {
        // Arrange - Load from contract file
        var json = ContractExamples.LoadBitvavo("invalid-missing-timestamp.json");

        // Act
        var parseResult = TryParseBitvavoTickerMessage(json);

        // Assert
        parseResult.Success.Should().BeFalse(
            "invalid-missing-timestamp.json should be rejected per Bitvavo contract");
    }

    [Fact]
    public void InvalidBidZero_ShouldBeRejected()
    {
        // Arrange - Load from contract file
        var json = ContractExamples.LoadBitvavo("invalid-bid-zero.json");

        // Act
        var parseResult = TryParseBitvavoTickerMessage(json);

        // Assert
        parseResult.Success.Should().BeFalse(
            "invalid-bid-zero.json should be rejected per Bitvavo contract (bid must be > 0)");
    }

    [Fact]
    public void InvalidAskLessThanBid_ShouldBeRejected()
    {
        // Arrange - Load from contract file
        var json = ContractExamples.LoadBitvavo("invalid-ask-less-than-bid.json");

        // Act
        var parseResult = TryParseBitvavoTickerMessage(json);

        // Assert
        parseResult.Success.Should().BeFalse(
            "invalid-ask-less-than-bid.json should be rejected per Bitvavo contract (ask must be >= bid)");
    }

    [Fact]
    public void ContractInvariants_ShouldBeEnforced()
    {
        // Arrange - Load all valid examples
        var validExamples = ContractExamples.GetAllBitvavoExamples()
            .Where(f => f.StartsWith("valid-"))
            .ToList();

        validExamples.Should().NotBeEmpty("at least one valid example must exist");

        // Act & Assert - All valid examples must satisfy contract invariants
        foreach (var filename in validExamples)
        {
            var json = ContractExamples.LoadBitvavo(filename);
            var parseResult = TryParseBitvavoTickerMessage(json);

            parseResult.Success.Should().BeTrue($"{filename} should parse successfully");

            // Contract invariants (from spec):
            // 1. event field must equal "ticker"
            parseResult.Event.Should().Be("ticker", $"{filename}: event field must be 'ticker'");

            // 2. market field must be hyphen-separated (e.g., "BTC-EUR")
            parseResult.Market.Should().Contain("-", $"{filename}: market must be hyphen-separated");

            // 3. timestamp must be valid Unix milliseconds (reasonable range check)
            // Note: Contract examples may have old timestamps - staleness is a runtime concern, not a contract format concern
            parseResult.Timestamp.Should().BeGreaterThan(0, $"{filename}: timestamp must be positive Unix milliseconds");
            parseResult.Timestamp.Should().BeLessThan(DateTimeOffset.MaxValue.ToUnixTimeMilliseconds(),
                $"{filename}: timestamp must be valid Unix milliseconds");

            // 4. bid and ask must be > 0
            parseResult.Bid.Should().BeGreaterThan(0, $"{filename}: bid must be > 0");
            parseResult.Ask.Should().BeGreaterThan(0, $"{filename}: ask must be > 0");

            // 5. ask must be >= bid (market convention)
            parseResult.Ask.Should().BeGreaterThanOrEqualTo(parseResult.Bid,
                $"{filename}: ask must be >= bid");
        }
    }

    #region Helper Methods (Will be replaced by BitvvoWebSocketClient implementation)

    /// <summary>
    /// Temporary parsing method for TDD.
    /// This will be replaced by BitvvoWebSocketClient.ParseTickerMessage() in T010.
    /// </summary>
    private BitvavoTickerParseResult TryParseBitvavoTickerMessage(string json)
    {
        try
        {
            using var doc = JsonDocument.Parse(json);
            var root = doc.RootElement;

            // Extract fields according to Bitvavo contract
            if (!root.TryGetProperty("event", out var eventElement))
                return new BitvavoTickerParseResult { Success = false };

            if (eventElement.GetString() != "ticker")
                return new BitvavoTickerParseResult { Success = false };

            if (!root.TryGetProperty("market", out var marketElement))
                return new BitvavoTickerParseResult { Success = false };

            if (!root.TryGetProperty("timestamp", out var timestampElement))
                return new BitvavoTickerParseResult { Success = false };

            if (!root.TryGetProperty("bestBid", out var bidElement))
                return new BitvavoTickerParseResult { Success = false };

            if (!root.TryGetProperty("bestAsk", out var askElement))
                return new BitvavoTickerParseResult { Success = false };

            // Parse numeric values (handle both string and number formats)
            decimal bid = ParseDecimal(bidElement);
            decimal ask = ParseDecimal(askElement);
            long timestamp = timestampElement.GetInt64();

            // Validate contract invariants
            if (bid <= 0) return new BitvavoTickerParseResult { Success = false };
            if (ask <= 0) return new BitvavoTickerParseResult { Success = false };
            if (ask < bid) return new BitvavoTickerParseResult { Success = false };

            return new BitvavoTickerParseResult
            {
                Success = true,
                Event = eventElement.GetString() ?? "",
                Market = marketElement.GetString() ?? "",
                Bid = bid,
                Ask = ask,
                Timestamp = timestamp
            };
        }
        catch
        {
            return new BitvavoTickerParseResult { Success = false };
        }
    }

    private decimal ParseDecimal(JsonElement element)
    {
        if (element.ValueKind == JsonValueKind.Number)
            return element.GetDecimal();
        if (element.ValueKind == JsonValueKind.String)
            return decimal.Parse(element.GetString() ?? "0");
        return 0;
    }

    private class BitvavoTickerParseResult
    {
        public bool Success { get; set; }
        public string Event { get; set; } = "";
        public string Market { get; set; } = "";
        public decimal Bid { get; set; }
        public decimal Ask { get; set; }
        public long Timestamp { get; set; }
    }

    #endregion
}

