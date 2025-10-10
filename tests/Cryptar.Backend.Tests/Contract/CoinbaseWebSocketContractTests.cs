namespace Cryptar.Backend.Tests.Contract;

using Cryptar.Backend.Exchanges;
using Cryptar.Backend.Tests.Helpers;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

/// <summary>
/// Explicit contract validation tests for Coinbase WebSocket API.
/// These tests validate adherence to the documented contract specification in:
/// specs/001-show-realtime-arbitrage/contracts/exchange-websocket-formats.md
/// 
/// Contract Requirements Tested:
/// 1. Message Structure: type, product_id, best_bid, best_ask
/// 2. Field Types: best_bid/best_ask as JSON strings (requires parsing)
/// 3. Trading Pair Format: Hyphen separator in messages (BTC-EUR)
/// 4. Decimal Parsing: Must use InvariantCulture
/// 5. Validation Rules: ask >= bid, positive prices
/// 6. Negative Cases: Invalid/missing fields rejected
/// </summary>
public class CoinbaseWebSocketContractTests
{
    private readonly CoinbaseWebSocketClient _client;

    public CoinbaseWebSocketContractTests()
    {
        _client = new CoinbaseWebSocketClient(NullLogger<CoinbaseWebSocketClient>.Instance);
    }

    #region Meta-Test: Validate Contract Specification Examples

    /// <summary>
    /// META-TEST: Validates that the canonical example from the contract specification
    /// parses correctly. This ensures the spec itself is accurate.
    /// 
    /// Reference: specs/001-show-realtime-arbitrage/contracts/examples/coinbase/valid-ticker-minimal.json
    /// </summary>
    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    [Trait("Type", "MetaTest")]
    public void MetaTest_ContractExampleFile_ValidTickerMinimal_MustParseSuccessfully()
    {
        // Load the EXACT example from the contract specification file
        // If this test fails, the spec file itself is wrong
        var canonicalExample = ContractExamples.LoadCoinbase("valid-ticker-minimal.json");

        var result = _client.ParseMessage(canonicalExample);

        result.Should().NotBeNull("canonical example from spec file must parse successfully");
        result!.Exchange.Should().Be("Coinbase");
        result.TradingPair.Should().Be("BTC/EUR", "BTC-EUR from Coinbase converts to BTC/EUR internally");
        result.BidPrice.Should().Be(50100.00m);
        result.AskPrice.Should().Be(50105.00m);
    }

    /// <summary>
    /// COMPREHENSIVE CONTRACT TEST: Validates all contract examples at once.
    /// This test ensures that every example in the spec directory matches expected behavior.
    /// </summary>
    [Theory]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    [Trait("Type", "Comprehensive")]
    [InlineData("valid-ticker-minimal.json", true)]
    [InlineData("invalid-wrong-type.json", false)]
    [InlineData("invalid-empty-product-id.json", false)]
    [InlineData("invalid-bid-zero.json", false)]
    [InlineData("invalid-ask-less-than-bid.json", false)]
    public void Contract_AllCoinbaseExamples_MustMatchExpectedBehavior(string filename, bool shouldParse)
    {
        // Load JSON from contract example file
        var json = ContractExamples.LoadCoinbase(filename);
        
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
    [Trait("Exchange", "Coinbase")]
    public void Contract_CoinbaseTickerMessage_MustHaveTypeField()
    {
        // Contract: Ticker messages MUST have "type": "ticker"
        var messageWithoutType = @"{
            ""product_id"": ""BTC-EUR"",
            ""best_bid"": ""50100.00"",
            ""best_ask"": ""50105.00""
        }";

        var result = _client.ParseMessage(messageWithoutType);

        result.Should().BeNull("messages without 'type' field must be rejected");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    public void Contract_CoinbaseTickerMessage_TypeMustEqualTicker()
    {
        // Contract: type field MUST equal "ticker"
        var messageWithWrongType = @"{
            ""type"": ""heartbeat"",
            ""product_id"": ""BTC-EUR"",
            ""best_bid"": ""50100.00"",
            ""best_ask"": ""50105.00""
        }";

        var result = _client.ParseMessage(messageWithWrongType);

        result.Should().BeNull("messages with type != 'ticker' must be rejected");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    public void Contract_CoinbaseTickerMessage_MustHaveProductId()
    {
        // Contract: Ticker messages MUST have product_id field
        var messageWithoutProductId = @"{
            ""type"": ""ticker"",
            ""best_bid"": ""50100.00"",
            ""best_ask"": ""50105.00""
        }";

        var result = _client.ParseMessage(messageWithoutProductId);

        result.Should().BeNull("messages without 'product_id' field must be rejected");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    public void Contract_CoinbaseTickerMessage_MustHaveBestBid()
    {
        // Contract: Ticker messages MUST have best_bid field
        var messageWithoutBestBid = @"{
            ""type"": ""ticker"",
            ""product_id"": ""BTC-EUR"",
            ""best_ask"": ""50105.00""
        }";

        var result = _client.ParseMessage(messageWithoutBestBid);

        result.Should().BeNull("messages without 'best_bid' field must be rejected");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    public void Contract_CoinbaseTickerMessage_MustHaveBestAsk()
    {
        // Contract: Ticker messages MUST have best_ask field
        var messageWithoutBestAsk = @"{
            ""type"": ""ticker"",
            ""product_id"": ""BTC-EUR"",
            ""best_bid"": ""50100.00""
        }";

        var result = _client.ParseMessage(messageWithoutBestAsk);

        result.Should().BeNull("messages without 'best_ask' field must be rejected");
    }

    #endregion

    #region Contract Requirement 2: Field Types

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    public void Contract_CoinbasePrices_MustBeJsonStrings_NotNumbers()
    {
        // Contract: Coinbase sends prices as JSON strings, NOT numbers
        var messageWithNumberPrices = @"{
            ""type"": ""ticker"",
            ""product_id"": ""BTC-EUR"",
            ""best_bid"": 50100.00,
            ""best_ask"": 50105.00
        }";

        // This should fail to parse because bid/ask are numbers
        var result = _client.ParseMessage(messageWithNumberPrices);

        // Contract expectation: Should handle gracefully or be explicit about type requirement
        result.Should().BeNull("prices as numbers violate Coinbase contract (must be JSON strings)");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    public void Contract_CoinbaseProductId_MustHaveHyphenSeparator()
    {
        // Contract: product_id uses hyphen separator (BTC-EUR)
        var validMessage = @"{
            ""type"": ""ticker"",
            ""product_id"": ""BTC-EUR"",
            ""best_bid"": ""50100.00"",
            ""best_ask"": ""50105.00""
        }";

        var result = _client.ParseMessage(validMessage);

        result.Should().NotBeNull("valid message must parse");
        result!.TradingPair.Should().Be("BTC/EUR", "product_id hyphen must be converted to slash");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    public void Contract_CoinbaseProductId_WithSlashSeparator_ShouldConvertToSlash()
    {
        // Contract: Even if product_id has slash, should handle gracefully
        var messageWithSlash = @"{
            ""type"": ""ticker"",
            ""product_id"": ""BTC/EUR"",
            ""best_bid"": ""50100.00"",
            ""best_ask"": ""50105.00""
        }";

        var result = _client.ParseMessage(messageWithSlash);

        if (result != null)
        {
            result.TradingPair.Should().Be("BTC/EUR", "slash separator should be preserved");
        }
    }

    #endregion

    #region Contract Requirement 3: Decimal Parsing (InvariantCulture)

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    public void Contract_CoinbasePrices_MustParseWithInvariantCulture()
    {
        // Contract: Prices must be parsed with InvariantCulture (dot as decimal separator)
        var messageWithDotSeparator = @"{
            ""type"": ""ticker"",
            ""product_id"": ""BTC-EUR"",
            ""best_bid"": ""50100.50"",
            ""best_ask"": ""50105.75""
        }";

        var result = _client.ParseMessage(messageWithDotSeparator);

        result.Should().NotBeNull("prices with dot separator must parse");
        result!.BidPrice.Should().Be(50100.50m, "bid price must parse decimals correctly");
        result.AskPrice.Should().Be(50105.75m, "ask price must parse decimals correctly");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    public void Contract_CoinbasePrices_NonNumericStrings_ShouldBeRejected()
    {
        // Contract: Non-parseable price strings should be rejected
        var messageWithInvalidPrices = @"{
            ""type"": ""ticker"",
            ""product_id"": ""BTC-EUR"",
            ""best_bid"": ""invalid"",
            ""best_ask"": ""50105.00""
        }";

        var result = _client.ParseMessage(messageWithInvalidPrices);

        result.Should().BeNull("non-numeric price strings must be rejected");
    }

    #endregion

    #region Contract Requirement 4: Validation Rules

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    public void Contract_CoinbaseBidPrice_MustBePositive()
    {
        // Contract: best_bid must be a positive number
        var messageWithZeroBid = @"{
            ""type"": ""ticker"",
            ""product_id"": ""BTC-EUR"",
            ""best_bid"": ""0.00"",
            ""best_ask"": ""50105.00""
        }";

        var result = _client.ParseMessage(messageWithZeroBid);

        // Contract: Zero or negative prices should be rejected
        result.Should().BeNull("messages with zero bid price must be rejected per contract");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    public void Contract_CoinbaseAskPrice_MustBePositive()
    {
        // Contract: best_ask must be a positive number
        var messageWithZeroAsk = @"{
            ""type"": ""ticker"",
            ""product_id"": ""BTC-EUR"",
            ""best_bid"": ""50100.00"",
            ""best_ask"": ""0.00""
        }";

        var result = _client.ParseMessage(messageWithZeroAsk);

        // Contract: Zero or negative prices should be rejected
        result.Should().BeNull("messages with zero ask price must be rejected per contract");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    public void Contract_CoinbaseAskPrice_MustBeGreaterThanOrEqualToBid()
    {
        // Contract: best_ask must be >= best_bid (market invariant)
        var messageWithInvertedPrices = @"{
            ""type"": ""ticker"",
            ""product_id"": ""BTC-EUR"",
            ""best_bid"": ""50105.00"",
            ""best_ask"": ""50100.00""
        }";

        var result = _client.ParseMessage(messageWithInvertedPrices);

        // Contract: Inverted prices (ask < bid) violate market rules
        result.Should().BeNull("messages with inverted prices (ask < bid) must be rejected per contract");
    }

    #endregion

    #region Contract Requirement 5: Complete Valid Message

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    public void Contract_CoinbaseValidMessage_MustParseSuccessfully()
    {
        // Contract: A complete, valid Coinbase ticker message
        var validCoinbaseMessage = @"{
            ""type"": ""ticker"",
            ""product_id"": ""BTC-EUR"",
            ""best_bid"": ""85432.10"",
            ""best_ask"": ""85437.50"",
            ""time"": ""2025-10-10T18:47:00.123456Z""
        }";

        var result = _client.ParseMessage(validCoinbaseMessage);

        // Assert ALL contract requirements
        result.Should().NotBeNull("valid contract-compliant message must parse");
        result!.Exchange.Should().Be("Coinbase", "exchange name per contract");
        result.TradingPair.Should().Be("BTC/EUR", "product_id hyphen converted to slash per contract");
        result.BidPrice.Should().Be(85432.10m, "best_bid string parsed as decimal per contract");
        result.AskPrice.Should().Be(85437.50m, "best_ask string parsed as decimal per contract");
        result.BidPrice.Should().BePositive("bid must be positive per contract");
        result.AskPrice.Should().BePositive("ask must be positive per contract");
        result.AskPrice.Should().BeGreaterThanOrEqualTo(result.BidPrice, "ask >= bid per contract");
        // Timestamp should be parsed from the "time" field in the message
        result.Timestamp.Should().Be(DateTimeOffset.Parse("2025-10-10T18:47:00.123456Z"), 
            "timestamp should be parsed from exchange 'time' field per contract");
    }

    #endregion

    #region Contract Requirement 6: Edge Cases

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    public void Contract_CoinbaseMalformedJson_ShouldReturnNull()
    {
        // Contract: Malformed JSON should be handled gracefully
        var malformedJson = @"{
            ""type"": ""ticker"",
            ""product_id"": ""BTC-EUR"",
            ""best_bid"": ""50100.00"",
            ""best_ask"": ""50105.00""
            // Missing closing brace
        ";

        var result = _client.ParseMessage(malformedJson);

        result.Should().BeNull("malformed JSON must be rejected gracefully");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    public void Contract_CoinbaseEmptyProductId_ShouldReturnNull()
    {
        // Contract: product_id must not be empty
        var messageWithEmptyProductId = @"{
            ""type"": ""ticker"",
            ""product_id"": """",
            ""best_bid"": ""50100.00"",
            ""best_ask"": ""50105.00""
        }";

        var result = _client.ParseMessage(messageWithEmptyProductId);

        // Empty product_id should be rejected
        result.Should().BeNull("messages with empty product_id must be rejected per contract");
    }

    [Fact]
    [Trait("Category", "Contract")]
    [Trait("Exchange", "Coinbase")]
    public void Contract_CoinbaseNegativePrices_ShouldBeHandled()
    {
        // Contract: Negative prices should be rejected or handled gracefully
        var messageWithNegativePrices = @"{
            ""type"": ""ticker"",
            ""product_id"": ""BTC-EUR"",
            ""best_bid"": ""-50100.00"",
            ""best_ask"": ""-50105.00""
        }";

        var result = _client.ParseMessage(messageWithNegativePrices);

        // Contract: Negative prices violate market rules and must be rejected
        result.Should().BeNull("messages with negative prices must be rejected per contract");
    }

    #endregion
}

