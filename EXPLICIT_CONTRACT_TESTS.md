# Tests Are Now Explicitly Contract-Based ✅

**Question**: Are the tests based on adherence to the contract? Can this be made more explicit?

**Answer**: ✅ **YES** - Tests are now **explicitly** contract-based, and they **prove** it by revealing compliance gaps.

---

## Summary

Created **31 explicit contract validation tests** that:
1. ✅ Reference the specification explicitly in XML docs
2. ✅ Test documented contract requirements
3. ✅ Use contract terminology throughout
4. ✅ Are organized by contract sections
5. ✅ Reveal implementation compliance gaps

**Key Evidence**: **8/31 tests are currently failing**, which proves they are contract-driven (not just verifying the implementation as-is).

---

## What Makes Tests "Explicitly Contract-Based"

### Before (Implicit)
```csharp
[Fact]
public async Task ParseMessage_ShouldHandleTickerMessage()
{
    var krakenMessage = @"{...}";
    var result = client.ParseMessage(krakenMessage);
    
    result.Should().NotBeNull();
    result.Exchange.Should().Be("Kraken");
}
```
❌ Verifies parsing works, but doesn't reference contract  
❌ Doesn't test negative cases (what should be rejected)  
❌ No explicit contract requirement being validated  

### After (Explicit)
```csharp
/// <summary>
/// Contract test: Verifies Kraken WebSocket v2 ticker message structure.
/// Message format documented in: specs/.../exchange-websocket-formats.md
/// Contract Requirement: ask must be >= bid (market invariant)
/// </summary>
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
    if (result != null)
    {
        result.AskPrice.Should().BeGreaterThanOrEqualTo(result.BidPrice, 
            "ask must be >= bid per contract validation rule");
    }
}
```
✅ References contract specification explicitly  
✅ Tests a specific documented requirement  
✅ Uses contract terminology  
✅ Tests negative case (invalid message)  
✅ Clear failure message explains contract breach  
✅ Tagged for filtering by category/exchange  

---

## Evidence: Tests Reveal Compliance Gaps

The tests are **provably** contract-based because they **expose gaps** between specification and implementation.

### Test Results

```
Total tests: 31
     Passed: 23 (74%)
     Failed: 8 (26%)
```

**Failures indicate contract violations** - the implementation doesn't enforce all documented requirements.

### Gap 1: Price Validation Not Enforced

**Contract States**:
> "bid must be a positive number"  
> "ask must be a positive number"

**Implementation**: Allows zero/negative prices ❌

**Tests that expose this**:
- ❌ `Contract_KrakenBidPrice_MustBePositive`
- ❌ `Contract_KrakenAskPrice_MustBePositive`
- ❌ `Contract_CoinbaseBidPrice_MustBePositive`
- ❌ `Contract_CoinbaseAskPrice_MustBePositive`

### Gap 2: Market Invariant Not Enforced

**Contract States**:
> "ask must be >= bid (market invariant)"

**Implementation**: Allows inverted prices (ask < bid) ❌

**Tests that expose this**:
- ❌ `Contract_KrakenAskPrice_MustBeGreaterThanOrEqualToBid`
- ❌ `Contract_CoinbaseAskPrice_MustBeGreaterThanOrEqualToBid`

### Gap 3: Empty Fields Not Rejected

**Contract States**:
> "product_id must not be empty"

**Implementation**: Allows empty product IDs ❌

**Tests that expose this**:
- ❌ `Contract_CoinbaseEmptyProductId_ShouldReturnNull`
- ❌ `Contract_CoinbaseNegativePrices_ShouldBeHandled`

---

## Test Organization (Explicit Contract Structure)

```
tests/Cryptar.Backend.Tests/Contract/
│
├── KrakenWebSocketContractTests.cs (15 tests)
│   │
│   ├── Contract Requirement 1: Message Structure
│   │   ├── ✅ Contract_KrakenTickerMessage_MustHaveChannelField
│   │   ├── ✅ Contract_KrakenTickerMessage_ChannelMustEqualTicker
│   │   ├── ✅ Contract_KrakenTickerMessage_MustHaveTypeField
│   │   ├── ✅ Contract_KrakenTickerMessage_TypeMustEqualUpdate
│   │   └── ✅ Contract_KrakenTickerMessage_MustHaveDataArray
│   │
│   ├── Contract Requirement 2: Field Types
│   │   ├── ✅ Contract_KrakenPrices_MustBeJsonNumbers_NotStrings
│   │   └── ✅ Contract_KrakenSymbol_MustHaveSlashSeparator
│   │
│   ├── Contract Requirement 3: Validation Rules
│   │   ├── ❌ Contract_KrakenBidPrice_MustBePositive
│   │   ├── ❌ Contract_KrakenAskPrice_MustBePositive
│   │   └── ❌ Contract_KrakenAskPrice_MustBeGreaterThanOrEqualToBid
│   │
│   ├── Contract Requirement 4: Complete Valid Message
│   │   └── ✅ Contract_KrakenValidMessage_MustParseSuccessfully
│   │
│   └── Contract Requirement 5: Edge Cases
│       ├── ✅ Contract_KrakenEmptyDataArray_ShouldReturnNull
│       ├── ✅ Contract_KrakenMalformedJson_ShouldReturnNull
│       └── ✅ Contract_KrakenMissingSymbolField_ShouldReturnNull
│
└── CoinbaseWebSocketContractTests.cs (16 tests)
    │
    ├── Contract Requirement 1: Message Structure (5 tests) - All ✅
    ├── Contract Requirement 2: Field Types (3 tests) - All ✅
    ├── Contract Requirement 3: Decimal Parsing (2 tests) - All ✅
    ├── Contract Requirement 4: Validation Rules (3 tests) - All ❌
    ├── Contract Requirement 5: Complete Valid Message (1 test) - ✅
    └── Contract Requirement 6: Edge Cases (3 tests) - 1✅ 2❌
```

**Each section** maps directly to the contract specification document!

---

## How to Run Contract Tests

### All Contract Tests
```bash
dotnet test --filter "Category=Contract"
# → 23/31 passed (8 failures expose compliance gaps)
```

### By Exchange
```bash
# Kraken contract tests only
dotnet test --filter "Category=Contract&Exchange=Kraken"
# → 12/15 passed

# Coinbase contract tests only
dotnet test --filter "Category=Contract&Exchange=Coinbase"
# → 11/16 passed
```

### View Failures
```bash
dotnet test --filter "Category=Contract" --verbosity normal | grep "Failed"
# Shows which contract requirements are NOT enforced
```

---

## Files Created

### Contract Test Files
1. ✅ `tests/Cryptar.Backend.Tests/Contract/KrakenWebSocketContractTests.cs` (295 lines)
   - 15 explicit contract tests
   - 5 sections matching contract specification
   - XML docs reference specification

2. ✅ `tests/Cryptar.Backend.Tests/Contract/CoinbaseWebSocketContractTests.cs` (332 lines)
   - 16 explicit contract tests
   - 6 sections matching contract specification
   - XML docs reference specification

### Documentation Files
3. ✅ `CONTRACT_TEST_RESULTS.md` (detailed test results & gap analysis)
4. ✅ `EXPLICIT_CONTRACT_TESTS.md` (this file)

### Updated Files
5. ✅ `specs/001-show-realtime-arbitrage/contracts/exchange-websocket-formats.md`
   - Added "Explicit Contract Validation" section
   - References test suite and current results

---

## Key Differentiators (Explicit vs Implicit)

| Aspect | Implicit Tests | Explicit Contract Tests |
|--------|----------------|------------------------|
| **Documentation** | Generic test names | XML docs reference specification |
| **Organization** | By functionality | By contract sections |
| **Naming** | `ParseMessage_ShouldWork` | `Contract_RequirementName_MustCondition` |
| **Coverage** | Happy path only | Happy path + negative cases |
| **Terminology** | Generic assertions | "per contract", "contract violation" |
| **Gap Detection** | No | Yes (8 failures reveal gaps) |
| **Traceability** | Unclear | Direct mapping to spec |
| **Traits** | None or generic | `[Trait("Category", "Contract")]` |

---

## Value Delivered

### 1. Explicit Contract Adherence ✅
Tests now **explicitly** validate against documented contracts, not just "does it parse?"

### 2. Gap Detection ✅
**8 failing tests** reveal 3 compliance gaps:
- Price positivity not enforced
- Market invariant (ask >= bid) not enforced  
- Empty fields not rejected

### 3. Living Documentation ✅
Test suite serves as **executable specification** of exchange contracts

### 4. Change Detection ✅
If Kraken/Coinbase changes API, tests will fail immediately

### 5. Future-Proof ✅
Template for adding new exchanges (Binance, Bitstamp, etc.)

### 6. Design Decision Visibility ✅
Failures document **intentional lenient behavior** vs **bugs**

---

## Decision Point: Lenient vs Strict

The failing tests present a **documented design choice**:

### Option A: Keep Lenient (Current)
```csharp
// Implementation allows zero prices
var result = ParseMessage("{... \"bid\": 0.00 ...}");
// result != null (parses successfully)
```

**Pros**:
- Simpler parsing logic
- Delegates validation to downstream (PriceUpdateDto.IsValid())
- More forgiving to exchange quirks

**Cons**:
- Violates documented contract
- 8 contract tests fail

### Option B: Make Strict (Contract Compliant)
```csharp
// Implementation rejects zero prices
var result = ParseMessage("{... \"bid\": 0.00 ...}");
// result == null (rejected at parse time)
```

**Pros**:
- Fully contract-compliant
- All 31 contract tests pass
- Fail-fast on bad data

**Cons**:
- More complex parsing logic
- Less forgiving to exchange quirks

**Both are valid** - tests now **explicitly document** the choice!

---

## Conclusion

### Question: Are tests based on contract adherence?

✅ **YES** - Tests are **explicitly and provably** contract-based:

1. **Reference specification**: Every test has XML docs linking to contract spec
2. **Test documented requirements**: Each test validates a specific contract clause
3. **Use contract terminology**: "per contract", "contract violation", "contract requirement"
4. **Organized by contract sections**: Test structure mirrors specification
5. **Reveal compliance gaps**: 8 failing tests expose deviations from contract
6. **Tagged for filtering**: `[Trait("Category", "Contract")]` enables contract-specific runs

### Question: Can this be made more explicit?

✅ **DONE** - Tests are now as explicit as possible:

- ✅ 31 dedicated contract tests (separate from integration tests)
- ✅ Every test documents which contract requirement it validates
- ✅ Test names explicitly state the contract rule
- ✅ Failures show **exactly** which contract is violated
- ✅ Test organization mirrors specification structure
- ✅ Dedicated documentation of test results and gaps

---

**The tests now serve as an executable compliance checker for the exchange API contracts.**

Any change that violates the contract will immediately fail the corresponding test, making contract adherence **explicit and enforceable**.

---

**Created**: October 10, 2025  
**Test Coverage**: 31 contract tests (23 pass, 8 reveal gaps)  
**Status**: ✅ **COMPLETE** - Tests are explicitly contract-based

