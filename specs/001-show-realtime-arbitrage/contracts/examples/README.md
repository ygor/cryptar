# Contract Test Examples

**Version**: 1.0.0  
**Date**: October 10, 2025  
**Purpose**: Canonical JSON examples for contract testing

---

## 📁 **Directory Structure**

```
examples/
├── kraken/
│   ├── valid-ticker-minimal.json
│   ├── valid-ticker-snapshot.json
│   ├── invalid-missing-channel.json
│   ├── invalid-wrong-channel.json
│   ├── invalid-bid-zero.json
│   └── invalid-ask-less-than-bid.json
└── coinbase/
    ├── valid-ticker-minimal.json
    ├── invalid-wrong-type.json
    ├── invalid-empty-product-id.json
    ├── invalid-bid-zero.json
    └── invalid-ask-less-than-bid.json
```

---

## 🎯 **Naming Convention**

### **Valid Examples**
- **Pattern**: `valid-{description}.json`
- **Purpose**: Must parse successfully
- **Example**: `valid-ticker-minimal.json`

### **Invalid Examples**
- **Pattern**: `invalid-{violation}.json`
- **Purpose**: Must be rejected (parse returns null)
- **Example**: `invalid-missing-channel.json`

---

## 📋 **Kraken Examples**

### **Valid Examples**

| File | Description | Expected Parse Result |
|------|-------------|----------------------|
| `valid-ticker-minimal.json` | Minimal valid ticker update message with BTC/EUR | ✅ Parse success, TradingPair="BTC/EUR" |
| `valid-ticker-snapshot.json` | Initial snapshot message with BTC/EUR | ✅ Parse success, TradingPair="BTC/EUR" |

### **Invalid Examples**

| File | Violation | Expected Parse Result |
|------|-----------|----------------------|
| `invalid-missing-channel.json` | Missing `channel` field | ❌ Parse returns null |
| `invalid-wrong-channel.json` | `channel` != "ticker" | ❌ Parse returns null |
| `invalid-bid-zero.json` | `bid` = 0 (must be positive) | ❌ Parse returns null |
| `invalid-ask-less-than-bid.json` | `ask` < `bid` (market invariant violation) | ❌ Parse returns null |

---

## 📋 **Coinbase Examples**

### **Valid Examples**

| File | Description | Expected Parse Result |
|------|-------------|----------------------|
| `valid-ticker-minimal.json` | Minimal valid ticker message with BTC-EUR | ✅ Parse success, TradingPair="BTC/EUR" |

### **Invalid Examples**

| File | Violation | Expected Parse Result |
|------|-----------|----------------------|
| `invalid-wrong-type.json` | `type` != "ticker" | ❌ Parse returns null |
| `invalid-empty-product-id.json` | Empty `product_id` field | ❌ Parse returns null |
| `invalid-bid-zero.json` | `best_bid` = 0 (must be positive) | ❌ Parse returns null |
| `invalid-ask-less-than-bid.json` | `best_ask` < `best_bid` (market invariant violation) | ❌ Parse returns null |

---

## 🔧 **Usage in Tests**

### **Example 1: Theory Test**

```csharp
[Theory]
[InlineData("valid-ticker-minimal.json", true)]
[InlineData("invalid-missing-channel.json", false)]
[InlineData("invalid-wrong-channel.json", false)]
[InlineData("invalid-bid-zero.json", false)]
[InlineData("invalid-ask-less-than-bid.json", false)]
public void Contract_KrakenExample_MustMatchSpec(string filename, bool shouldParse)
{
    // Load JSON from contract examples
    var json = ContractExamples.LoadKraken(filename);
    
    // Parse the message
    var result = _client.ParseMessage(json);
    
    // Verify expected behavior
    if (shouldParse)
        result.Should().NotBeNull($"{filename} must parse successfully");
    else
        result.Should().BeNull($"{filename} must be rejected");
}
```

### **Example 2: Individual Tests**

```csharp
[Fact]
public void Contract_ValidTickerMinimal_MustParseSuccessfully()
{
    var json = ContractExamples.LoadKraken("valid-ticker-minimal.json");
    var result = _client.ParseMessage(json);
    
    result.Should().NotBeNull();
    result!.TradingPair.Should().Be("BTC/EUR");
    result.BidPrice.Should().Be(50000.00m);
    result.AskPrice.Should().Be(50005.00m);
}
```

---

## ✅ **Benefits**

1. **Single Source of Truth**: JSON files are referenced by both docs and tests
2. **Easy Validation**: Standard JSON linting tools work
3. **Reusability**: Can be used by WireMock, integration tests, documentation
4. **Version Control**: Easy to see what changed in diffs
5. **No Parsing**: Simple `File.ReadAllText()` - no markdown parsing needed

---

## 🚨 **Critical Rule**

> **Contract tests MUST load JSON from these files, not hard-code JSON strings.**

If you hard-code JSON in tests, the spec and tests can diverge again!

---

## 🔄 **Workflow**

### **Adding a New Example**
1. Create JSON file in appropriate directory
2. Name it following the convention
3. Add entry to the table in this README
4. Reference in contract tests using `ContractExamples.Load*()`

### **Modifying an Example**
1. Update the JSON file
2. Run contract tests - they will automatically use the new version
3. If tests fail, either:
   - The spec change requires implementation changes, OR
   - The spec change was incorrect

---

## 📚 **See Also**

- `exchange-websocket-formats.md` - Contract specification documentation
- `CONTRACT_TESTING_APPROACH.md` - Testing methodology
- `KrakenWebSocketContractTests.cs` - Test implementation

