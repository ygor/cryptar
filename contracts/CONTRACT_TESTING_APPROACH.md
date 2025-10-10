# Contract Testing Approach

**Version**: 1.0.0  
**Date**: October 10, 2025  
**Author**: Cryptar Team

---

## 🎯 **Problem Statement**

Traditional contract testing has a critical flaw: **the tests can pass while being non-compliant with the actual API**.

### **What Went Wrong**

In our initial implementation:
1. ❌ Contract spec said: `XBTEUR` (without slash)
2. ❌ Contract tests used: `BTC/EUR` (wrong symbol)
3. ✅ Tests passed
4. ❌ **But the real Kraken API uses `XBT/EUR` (with slash)**

**Result**: Both spec and tests were wrong, but tests passed. This defeats the entire purpose of contract testing!

---

## ✅ **Solution: Contract Specification as Single Source of Truth**

### **Principle**

> **The contract specification document is the single source of truth.**  
> Tests derive from the spec, not the other way around.

---

## 📋 **Implementation**

### **1. Contract Examples as Separate JSON Files**

Contract examples are stored as **separate JSON files** in:
```
specs/001-show-realtime-arbitrage/contracts/examples/
├── kraken/
│   ├── valid-ticker-minimal.json
│   ├── invalid-missing-channel.json
│   ├── invalid-wrong-channel.json
│   ├── invalid-bid-zero.json
│   └── invalid-ask-less-than-bid.json
└── coinbase/
    └── (to be added)
```

**Benefits**:
- ✅ No parsing logic needed
- ✅ Easy to validate with JSON linters
- ✅ Reusable by WireMock and other tools
- ✅ Clear version control diffs
- ✅ **Tests load JSON at runtime** - change file, test behavior changes automatically

The contract specification (`exchange-websocket-formats.md`) **references** these files in a table format with links and expected behavior.

### **2. ContractExamples Helper**

A helper class loads JSON files from the examples directory:

```csharp
public static class ContractExamples
{
    public static string LoadKraken(string filename)
    {
        var path = Path.Combine(ContractExamplesPath, "kraken", filename);
        return File.ReadAllText(path);
    }
    
    public static bool ShouldParse(string filename)
    {
        return filename.StartsWith("valid-");
    }
}
```

### **3. Meta-Test**

A **meta-test** validates that the canonical example file parses correctly:

```csharp
[Fact]
[Trait("Type", "MetaTest")]
public void MetaTest_ContractExampleFile_ValidTickerMinimal_MustParseSuccessfully()
{
    // Load the EXACT example from the contract specification FILE
    // If this test fails, the spec file itself is wrong
    var canonicalExample = ContractExamples.LoadKraken("valid-ticker-minimal.json");

    var result = _client.ParseMessage(canonicalExample);
    
    result.Should().NotBeNull("canonical example from spec file must parse successfully");
}
```

**Purpose**: If this meta-test fails, **the contract JSON file itself is wrong**.

### **4. Comprehensive Theory Test**

A single test validates **all** contract examples at once:

```csharp
[Theory]
[InlineData("valid-ticker-minimal.json", true)]
[InlineData("invalid-missing-channel.json", false)]
[InlineData("invalid-wrong-channel.json", false)]
[InlineData("invalid-bid-zero.json", false)]
[InlineData("invalid-ask-less-than-bid.json", false)]
public void Contract_AllKrakenExamples_MustMatchExpectedBehavior(string filename, bool shouldParse)
{
    var json = ContractExamples.LoadKraken(filename);
    var result = _client.ParseMessage(json);
    
    if (shouldParse)
        result.Should().NotBeNull($"'{filename}' should parse per spec");
    else
        result.Should().BeNull($"'{filename}' should be rejected per spec");
}
```

**Purpose**: Tests all contract examples in one place. Add a new JSON file, add a line to `[InlineData]`, done!

---

## 🔄 **Workflow**

### **When Adding a New Exchange**

1. **Research**: Study the actual exchange API documentation
2. **Document**: Add canonical examples to `exchange-websocket-formats.md`
3. **Meta-Test**: Create a meta-test using the canonical example
4. **Contract Tests**: Create specific validation tests referencing the canonical examples
5. **Verify**: Run tests against the real API (integration tests) to confirm spec accuracy

### **When the API Changes**

1. **Update Spec**: Modify canonical examples in `exchange-websocket-formats.md`
2. **Meta-Test Fails**: The meta-test will fail immediately
3. **Update Tests**: Update contract tests to match the new spec
4. **Update Implementation**: Fix the parser to handle the new format
5. **All Tests Pass**: Meta-test and contract tests now pass with the updated spec

---

## ✅ **Benefits**

1. **Spec Accuracy**: Meta-test ensures the spec matches reality
2. **Test Correctness**: Contract tests derive from the spec
3. **Implementation Correctness**: Parser is validated against the spec
4. **Maintainability**: Single source of truth for all changes
5. **Documentation**: Spec serves as living documentation

---

## 🚨 **Warning Signs**

If you encounter any of these, the contract testing approach has broken down:

- ❌ **Contract tests pass but real API fails** → Spec is wrong
- ❌ **Tests use different JSON than spec** → Tests are not spec-driven
- ❌ **No explicit references to spec in tests** → Tests are independent of spec
- ❌ **Meta-test fails** → Spec itself is incorrect

---

## 📚 **See Also**

- `exchange-websocket-formats.md` - The canonical contract specification
- `KrakenWebSocketContractTests.cs` - Contract test implementation
- `CoinbaseWebSocketContractTests.cs` - Contract test implementation

---

## 🎓 **Lessons Learned**

> **"The contract specification is not just documentation—it's the foundation of contract testing."**

Without explicit canonical examples and meta-tests, contract specifications become aspirational documents that may not reflect reality. By making the spec the single source of truth and validating it with meta-tests, we ensure that:

1. The spec is accurate
2. The tests are spec-compliant
3. The implementation is contract-compliant
4. All three stay in sync

This is **true contract-first development**.

