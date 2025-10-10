# Exchange API Contracts

**Version**: 1.0.0  
**Purpose**: Canonical specifications for external exchange API integrations  
**Philosophy**: Single source of truth, exchange-centric organization

---

## 📁 **Structure**

```
contracts/
├── kraken/
│   └── v2/                          # API version
│       └── websocket/
│           └── ticker/              # Endpoint/channel
│               ├── README.md        # Contract documentation
│               ├── valid-*.json     # Valid examples (must parse)
│               └── invalid-*.json   # Invalid examples (must reject)
└── coinbase/
    └── websocket/
        └── ticker/
            ├── README.md
            ├── valid-*.json
            └── invalid-*.json
```

---

## 🎯 **Principles**

### **1. Exchange-Centric Organization**
Contracts are organized by **exchange** and **API version**, not by feature/spec.

**Why?** Multiple features may use the same exchange API. Having one canonical contract prevents:
- Duplication across feature specs
- Version conflicts
- Maintenance overhead

### **2. Single Source of Truth**
Each contract example is a **separate JSON file** that serves as the canonical reference for:
- Documentation (specs reference these files)
- Tests (load JSON at runtime)
- Mocks (WireMock uses these for test data)

**Never** hard-code contract JSON in test code or documentation.

### **3. Version-Aware**
When an exchange updates their API:
- Create new version directory (e.g., `kraken/v3/`)
- Old specs continue using `v2`, new specs use `v3`
- No migration required for existing features

---

## 📋 **Naming Convention**

### **Valid Examples**
- **Pattern**: `valid-{description}.json`
- **Purpose**: Must parse successfully
- **Examples**: 
  - `valid-ticker-minimal.json` - Minimal valid ticker
  - `valid-ticker-snapshot.json` - Initial snapshot message

### **Invalid Examples**
- **Pattern**: `invalid-{violation}.json`
- **Purpose**: Must be rejected (parser returns null)
- **Examples**:
  - `invalid-missing-channel.json` - Missing required field
  - `invalid-bid-zero.json` - Business rule violation

---

## 🔧 **Usage**

### **In Tests**
```csharp
// Load contract examples using helper
var json = ContractExamples.LoadKraken("v2/websocket/ticker", "valid-ticker-minimal.json");
var result = _client.ParseMessage(json);
result.Should().NotBeNull();
```

### **In Specs**
```markdown
**Kraken WebSocket Contract**: [`contracts/kraken/v2/websocket/ticker`](../../../contracts/kraken/v2/websocket/ticker)
```

### **In WireMock**
```csharp
var snapshot = File.ReadAllText("contracts/kraken/v2/websocket/ticker/valid-ticker-snapshot.json");
mockServer.SendMessage(snapshot);
```

---

## 🚀 **Adding a New Contract**

### **New Exchange**
```bash
mkdir -p contracts/{exchange}/websocket/{channel}
# Add README.md and examples
```

### **New API Version**
```bash
mkdir -p contracts/kraken/v3/websocket/ticker
# Copy and modify v2 examples
```

### **New Channel/Endpoint**
```bash
mkdir -p contracts/kraken/v2/websocket/trades
# Add examples for new channel
```

---

## 📚 **Contract Documentation**

Each contract directory (`kraken/v2/websocket/ticker/`) contains:
- **README.md**: Full API specification with field descriptions, data types, examples
- **valid-*.json**: Canonical examples that must parse successfully
- **invalid-*.json**: Examples that must be rejected per business rules

---

## ✅ **Benefits**

1. **No Duplication**: One canonical contract per exchange API
2. **Spec Independence**: Feature specs reference shared contracts
3. **Easy Versioning**: Side-by-side API versions (`v2/`, `v3/`)
4. **Multiple Consumers**: Tests, docs, mocks all use same files
5. **Contract-Driven**: Spec files are the source of truth, tests validate implementation

---

## 🔗 **See Also**

- `.specify/memory/constitution.md` - Contract-driven testing principles
- `specs/001-show-realtime-arbitrage/` - Example spec referencing contracts
- `tests/Cryptar.Backend.Tests/Contract/` - Contract validation tests
- `tests/Cryptar.Backend.Tests/Helpers/ContractExamples.cs` - Helper to load contracts

---

## 📝 **Maintained By**

Contract specifications are maintained as part of the Cryptar project and follow the principles defined in the project constitution.

Any changes to exchange contracts must:
1. Update the JSON files in this directory
2. Verify contract tests pass (validates implementation)
3. Update feature specs that reference the contract

