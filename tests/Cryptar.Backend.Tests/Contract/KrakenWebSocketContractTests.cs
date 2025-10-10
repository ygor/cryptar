namespace Cryptar.Backend.Tests.Contract;

using Cryptar.Backend.Exchanges;
using Cryptar.Backend.Tests.Helpers;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

/// <summary>
/// Explicit contract validation tests for Kraken WebSocket v2 API.
/// These tests validate adherence to the documented contract specification in:
/// specs/001-show-realtime-arbitrage/contracts/exchange-websocket-formats.md
/// 
/// Contract Requirements Tested:
/// 1. Message Structure: channel, type, data array
/// 2. Field Types: bid/ask as JSON numbers (not strings)
/// 3. Trading Pair Format: Slash separator in updates (BTC/EUR from Kraken v2)
/// 4. Validation Rules: ask >= bid, positive prices
/// 5. Negative Cases: Invalid/missing fields rejected
/// </summary>
public class KrakenWebSocketContractTests
{
    private readonly KrakenWebSocketClient _client;

    public KrakenWebSocketContractTests()
    {
        _client = new KrakenWebSocketClient(NullLogger<KrakenWebSocketClient>.Instance);
    }

    #region Meta-Test: Validate Contract Specification Examples

    /// <summary>
    /// META-TEST: Validates that the canonical example from the contract specification
    /// parses correctly. This ensures the spec itself is accurate.
    /// 
    /// Reference: specs/001-show-realtime-arbitrage/contracts/examples/kraken/valid-ticker-minimal.json
    /// </summary>
    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Kraken")]
    [Trait("Type", "MetaTest")]
    public void MetaTest_ContractExampleFile_ValidTickerMinimal_MustParseSuccessfully()
    {
        // Load the EXACT example from the contract specification file
        // If this test fails, the spec file itself is wrong
        var canonicalExample = ContractExamples.LoadKraken("valid-ticker-minimal.json");

        var result = _client.ParseMessage(canonicalExample);

        result.Should().NotBeNull("canonical example from spec file must parse successfully");
        result!.Exchange.Should().Be("Kraken");
        result.TradingPair.Should().Be("BTC/EUR", "Kraken v2 uses BTC/EUR");
        result.BidPrice.Should().Be(50000.00m);
        result.AskPrice.Should().Be(50005.00m);
    }

    /// <summary>
    /// COMPREHENSIVE CONTRACT TEST: Validates all contract examples at once.
    /// This test ensures that every example in the spec directory matches expected behavior.
    /// </summary>
    [Theory]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Kraken")]
    [Trait("Type", "Comprehensive")]
    [InlineData("valid-ticker-minimal.json", true)]
    [InlineData("valid-ticker-snapshot.json", true)]
    [InlineData("invalid-missing-channel.json", false)]
    [InlineData("invalid-wrong-channel.json", false)]
    [InlineData("invalid-bid-zero.json", false)]
    [InlineData("invalid-ask-less-than-bid.json", false)]
    public void Contract_AllKrakenExamples_MustMatchExpectedBehavior(string filename, bool shouldParse)
    {
        // Load JSON from contract example file
        var json = ContractExamples.LoadKraken(filename);
        
        // Parse the message
        var result = _client.ParseMessage(json);
        
        // Verify expected behavior based on filename convention
        if (shouldParse)
        {
            result.Should().NotBeNull($"contract example '{filename}' should parse successfully per spec");
        }
        else
        {
            result.Should().BeNull($"contract example '{filename}' should be rejected per spec");
        }
    }

    #endregion

    #region Contract Requirement 1: Message Structure

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Kraken")]
    public void Contract_KrakenTickerMessage_MustHaveChannelField()
    {
        // Contract: Ticker messages MUST have "channel": "ticker"
        // Reference: exchange-websocket-formats.md - "Canonical Test Examples - Invalid: Missing Channel"
        var messageWithoutChannel = @"{
            ""type"": ""update"",
            ""data"": [{""symbol"": ""BTC/EUR"", ""bid"": 50000.00, ""ask"": 50005.00}]
        }";

        var result = _client.ParseMessage(messageWithoutChannel);

        result.Should().BeNull("messages without 'channel' field must be rejected per contract");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Kraken")]
    public void Contract_KrakenTickerMessage_ChannelMustEqualTicker()
    {
        // Contract: channel field MUST equal "ticker"
        // Reference: exchange-websocket-formats.md - "Canonical Test Examples - Invalid: Wrong Channel"
        var messageWithWrongChannel = @"{
            ""channel"": ""heartbeat"",
            ""type"": ""update"",
            ""data"": [{""symbol"": ""BTC/EUR"", ""bid"": 50000.00, ""ask"": 50005.00}]
        }";

        var result = _client.ParseMessage(messageWithWrongChannel);

        result.Should().BeNull("messages with channel != 'ticker' must be rejected per contract");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Kraken")]
    public void Contract_KrakenTickerMessage_MustHaveTypeField()
    {
        // Contract: Ticker messages MUST have "type": "snapshot" or "update"
        var messageWithoutType = @"{
            ""channel"": ""ticker"",
            ""data"": [{""symbol"": ""BTC/EUR"", ""bid"": 50000.00, ""ask"": 50005.00}]
        }";

        var result = _client.ParseMessage(messageWithoutType);

        result.Should().BeNull("messages without 'type' field must be rejected");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Kraken")]
    public void Contract_KrakenTickerMessage_TypeMustBeUpdateOrSnapshot()
    {
        // Contract: type field MUST equal "update" or "snapshot"
        var messageWithWrongType = @"{
            ""channel"": ""ticker"",
            ""type"": ""heartbeat"",
            ""data"": [{""symbol"": ""BTC/EUR"", ""bid"": 50000.00, ""ask"": 50005.00}]
        }";

        var result = _client.ParseMessage(messageWithWrongType);

        result.Should().BeNull("messages with type != 'update' or 'snapshot' must be rejected");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Kraken")]
    public void Contract_KrakenTickerMessage_MustHaveDataArray()
    {
        // Contract: data MUST be an array (even for single update)
        var messageWithoutData = @"{
            ""channel"": ""ticker"",
            ""type"": ""update""
        }";

        var result = _client.ParseMessage(messageWithoutData);

        result.Should().BeNull("messages without 'data' array must be rejected");
    }

    #endregion

    #region Contract Requirement 2: Field Types

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Kraken")]
    public void Contract_KrakenPrices_MustBeJsonNumbers_NotStrings()
    {
        // Contract: Kraken sends prices as JSON numbers, NOT strings
        var messageWithStringPrices = @"{
            ""channel"": ""ticker"",
            ""type"": ""update"",
            ""data"": [{""symbol"": ""BTC/EUR"", ""bid"": ""50000.00"", ""ask"": ""50005.00""}]
        }";

        // This should fail to parse because bid/ask are strings
        var result = _client.ParseMessage(messageWithStringPrices);

        // Note: Current implementation uses GetDecimal() which may throw or return 0
        // Contract expectation: Should handle gracefully or be explicit about type requirement
        result.Should().BeNull("prices as strings violate Kraken contract (must be JSON numbers)");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Kraken")]
    public void Contract_KrakenSymbol_MustHaveSlashSeparator()
    {
        // Contract: Symbol in ticker updates uses slash separator (BTC/EUR from Kraken v2)
        var validMessage = @"{
            ""channel"": ""ticker"",
            ""type"": ""update"",
            ""data"": [{""symbol"": ""BTC/EUR"", ""bid"": 50000.00, ""ask"": 50005.00}]
        }";

        var result = _client.ParseMessage(validMessage);

        result.Should().NotBeNull("valid message must parse");
        result!.TradingPair.Should().Be("BTC/EUR", "trading pair must use slash separator");
    }

    #endregion

    #region Contract Requirement 3: Validation Rules

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Kraken")]
    public void Contract_KrakenBidPrice_MustBePositive()
    {
        // Contract: bid must be a positive number
        var messageWithZeroBid = @"{
            ""channel"": ""ticker"",
            ""type"": ""update"",
            ""data"": [{""symbol"": ""BTC/EUR"", ""bid"": 0.00, ""ask"": 50005.00}]
        }";

        var result = _client.ParseMessage(messageWithZeroBid);

        // Contract: Zero or negative prices should be rejected
        result.Should().BeNull("messages with zero bid price must be rejected per contract");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Kraken")]
    public void Contract_KrakenAskPrice_MustBePositive()
    {
        // Contract: ask must be a positive number
        var messageWithZeroAsk = @"{
            ""channel"": ""ticker"",
            ""type"": ""update"",
            ""data"": [{""symbol"": ""BTC/EUR"", ""bid"": 50000.00, ""ask"": 0.00}]
        }";

        var result = _client.ParseMessage(messageWithZeroAsk);

        // Contract: Zero or negative prices should be rejected
        result.Should().BeNull("messages with zero ask price must be rejected per contract");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Kraken")]
    public void Contract_KrakenAskPrice_MustBeGreaterThanOrEqualToBid()
    {
        // Contract: ask must be >= bid (market invariant)
        var messageWithInvertedPrices = @"{
            ""channel"": ""ticker"",
            ""type"": ""update"",
            ""data"": [{""symbol"": ""BTC/EUR"", ""bid"": 50005.00, ""ask"": 50000.00}]
        }";

        var result = _client.ParseMessage(messageWithInvertedPrices);

        // Contract: Inverted prices (ask < bid) violate market rules
        result.Should().BeNull("messages with inverted prices (ask < bid) must be rejected per contract");
    }

    #endregion

    #region Contract Requirement 4: Complete Valid Message

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Kraken")]
    public void Contract_KrakenValidMessage_MustParseSuccessfully()
    {
        // Contract: A complete, valid Kraken v2 ticker message
        var validKrakenMessage = @"{
            ""channel"": ""ticker"",
            ""type"": ""update"",
            ""data"": [
                {
                    ""symbol"": ""BTC/EUR"",
                    ""bid"": 85432.10,
                    ""ask"": 85437.50
                }
            ]
        }";

        var result = _client.ParseMessage(validKrakenMessage);

        // Assert ALL contract requirements
        result.Should().NotBeNull("valid contract-compliant message must parse");
        result!.Exchange.Should().Be("Kraken", "exchange name per contract");
        result.TradingPair.Should().Be("BTC/EUR", "trading pair with slash separator per contract");
        result.BidPrice.Should().Be(85432.10m, "bid price as JSON number per contract");
        result.AskPrice.Should().Be(85437.50m, "ask price as JSON number per contract");
        result.BidPrice.Should().BePositive("bid must be positive per contract");
        result.AskPrice.Should().BePositive("ask must be positive per contract");
        result.AskPrice.Should().BeGreaterThanOrEqualTo(result.BidPrice, "ask >= bid per contract");
        result.Timestamp.Should().BeCloseTo(DateTimeOffset.UtcNow, TimeSpan.FromSeconds(5), 
            "timestamp should be recent");
    }

    #endregion

    #region Contract Requirement 5: Edge Cases

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Kraken")]
    public void Contract_KrakenEmptyDataArray_ShouldReturnNull()
    {
        // Contract: data array can be empty (no updates)
        var messageWithEmptyData = @"{
            ""channel"": ""ticker"",
            ""type"": ""update"",
            ""data"": []
        }";

        var result = _client.ParseMessage(messageWithEmptyData);

        result.Should().BeNull("empty data array has no updates to parse");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Kraken")]
    public void Contract_KrakenMalformedJson_ShouldReturnNull()
    {
        // Contract: Malformed JSON should be handled gracefully
        var malformedJson = @"{
            ""channel"": ""ticker"",
            ""type"": ""update"",
            ""data"": [
                {
                    ""symbol"": ""BTC/EUR"",
                    ""bid"": 50000.00,
                    ""ask"": 50005.00
                }
            // Missing closing braces
        ";

        var result = _client.ParseMessage(malformedJson);

        result.Should().BeNull("malformed JSON must be rejected gracefully");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Kraken")]
    public void Contract_KrakenMissingSymbolField_ShouldReturnNull()
    {
        // Contract: symbol field is required in data array
        var messageWithoutSymbol = @"{
            ""channel"": ""ticker"",
            ""type"": ""update"",
            ""data"": [{""bid"": 50000.00, ""ask"": 50005.00}]
        }";

        var result = _client.ParseMessage(messageWithoutSymbol);

        result.Should().BeNull("messages without 'symbol' field must be rejected");
    }

    #endregion
}

