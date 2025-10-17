namespace Cryptar.Backend.Tests.Helpers;

/// <summary>
/// Helper class for loading canonical contract examples from JSON files.
/// 
/// These files are the SINGLE SOURCE OF TRUTH for contract testing.
/// Never hard-code JSON in tests - always load from these files.
/// 
/// Location: contracts/ (root-level, organized by exchange and API version)
/// </summary>
public static class ContractExamples
{
    private static readonly Lazy<string> ContractsRootPathLazy = new Lazy<string>(() => 
    {
        var repoRoot = GetRepositoryRoot();
        return Path.Combine(repoRoot, "contracts");
    });
    
    private static string ContractsRootPath => ContractsRootPathLazy.Value;

    /// <summary>
    /// Loads a Kraken contract example JSON file from the default v2 websocket ticker location.
    /// </summary>
    /// <param name="filename">Filename (e.g., "valid-ticker-minimal.json")</param>
    /// <returns>JSON string content</returns>
    public static string LoadKraken(string filename)
    {
        return LoadKraken("v2/websocket/ticker", filename);
    }

    /// <summary>
    /// Loads a Kraken contract example JSON file from a specific contract path.
    /// </summary>
    /// <param name="contractPath">Path relative to contracts/kraken/ (e.g., "v2/websocket/ticker")</param>
    /// <param name="filename">Filename (e.g., "valid-ticker-minimal.json")</param>
    /// <returns>JSON string content</returns>
    public static string LoadKraken(string contractPath, string filename)
    {
        var path = Path.Combine(ContractsRootPath, "kraken", contractPath, filename);
        
        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"Kraken contract example not found: {filename}. " +
                $"Expected at: {path}. " +
                $"Contract path: kraken/{contractPath}");
        }

        return File.ReadAllText(path);
    }

    /// <summary>
    /// Loads a Coinbase contract example JSON file from the default websocket ticker location.
    /// </summary>
    /// <param name="filename">Filename (e.g., "valid-ticker-minimal.json")</param>
    /// <returns>JSON string content</returns>
    public static string LoadCoinbase(string filename)
    {
        return LoadCoinbase("websocket/ticker", filename);
    }

    /// <summary>
    /// Loads a Coinbase contract example JSON file from a specific contract path.
    /// </summary>
    /// <param name="contractPath">Path relative to contracts/coinbase/ (e.g., "websocket/ticker")</param>
    /// <param name="filename">Filename (e.g., "valid-ticker-minimal.json")</param>
    /// <returns>JSON string content</returns>
    public static string LoadCoinbase(string contractPath, string filename)
    {
        var path = Path.Combine(ContractsRootPath, "coinbase", contractPath, filename);
        
        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"Coinbase contract example not found: {filename}. " +
                $"Expected at: {path}. " +
                $"Contract path: coinbase/{contractPath}");
        }

        return File.ReadAllText(path);
    }

    /// <summary>
    /// Gets all Kraken example filenames from the default v2 websocket ticker location.
    /// </summary>
    public static IEnumerable<string> GetAllKrakenExamples()
    {
        return GetAllKrakenExamples("v2/websocket/ticker");
    }

    /// <summary>
    /// Gets all Kraken example filenames from a specific contract path.
    /// </summary>
    public static IEnumerable<string> GetAllKrakenExamples(string contractPath)
    {
        var krakenDir = Path.Combine(ContractsRootPath, "kraken", contractPath);
        
        if (!Directory.Exists(krakenDir))
        {
            throw new DirectoryNotFoundException($"Kraken contract directory not found: {krakenDir}");
        }

        return Directory.GetFiles(krakenDir, "*.json")
            .Select(Path.GetFileName)
            .Where(f => f != null)!;
    }

    /// <summary>
    /// Loads a Bitvavo contract example JSON file from the default v2 websocket ticker location.
    /// </summary>
    /// <param name="filename">Filename (e.g., "valid-ticker-minimal.json")</param>
    /// <returns>JSON string content</returns>
    public static string LoadBitvavo(string filename)
    {
        return LoadBitvavo("v2/websocket/ticker", filename);
    }

    /// <summary>
    /// Loads a Bitvavo contract example JSON file from a specific contract path.
    /// </summary>
    /// <param name="contractPath">Path relative to contracts/bitvavo/ (e.g., "v2/websocket/ticker")</param>
    /// <param name="filename">Filename (e.g., "valid-ticker-minimal.json")</param>
    /// <returns>JSON string content</returns>
    public static string LoadBitvavo(string contractPath, string filename)
    {
        var path = Path.Combine(ContractsRootPath, "bitvavo", contractPath, filename);
        
        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"Bitvavo contract example not found: {filename}. " +
                $"Expected at: {path}. " +
                $"Contract path: bitvavo/{contractPath}");
        }

        return File.ReadAllText(path);
    }

    /// <summary>
    /// Gets all Bitvavo example filenames from the default v2 websocket ticker location.
    /// </summary>
    public static IEnumerable<string> GetAllBitvavoExamples()
    {
        return GetAllBitvavoExamples("v2/websocket/ticker");
    }

    /// <summary>
    /// Gets all Bitvavo example filenames from a specific contract path.
    /// </summary>
    public static IEnumerable<string> GetAllBitvavoExamples(string contractPath)
    {
        var bitvavoDir = Path.Combine(ContractsRootPath, "bitvavo", contractPath);
        
        if (!Directory.Exists(bitvavoDir))
        {
            throw new DirectoryNotFoundException($"Bitvavo contract directory not found: {bitvavoDir}");
        }

        return Directory.GetFiles(bitvavoDir, "*.json")
            .Select(Path.GetFileName)
            .Where(f => f != null)!;
    }

    /// <summary>
    /// Determines if a contract example filename indicates it should parse successfully.
    /// </summary>
    /// <param name="filename">Example filename</param>
    /// <returns>True if filename starts with "valid-", false if starts with "invalid-"</returns>
    public static bool ShouldParse(string filename)
    {
        if (filename.StartsWith("valid-"))
            return true;
        
        if (filename.StartsWith("invalid-"))
            return false;
        
        throw new ArgumentException(
            $"Contract example filename must start with 'valid-' or 'invalid-': {filename}");
    }

    private static string GetRepositoryRoot()
    {
        // Navigate up from bin/Debug/net8.0 to repository root
        var assemblyLocation = AppContext.BaseDirectory;
        var current = new DirectoryInfo(assemblyLocation);

        // Traverse up directories looking for repo root indicators
        var searchPath = new List<string>();
        while (current != null)
        {
            searchPath.Add(current.FullName);
            
            // Look for BOTH .git AND contracts/ directory - must have both to be repo root
            var gitPath = Path.Combine(current.FullName, ".git");
            var contractsPath = Path.Combine(current.FullName, "contracts");
            
            var hasGit = Directory.Exists(gitPath);
            var hasContracts = Directory.Exists(contractsPath);
            
            // Repo root must have BOTH .git and contracts
            if (hasGit && hasContracts)
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException(
            "Could not find repository root. " +
            $"Started from: {assemblyLocation}. " +
            $"Searched paths: {string.Join(", ", searchPath)}. " +
            "Expected to find a directory containing both .git/ and contracts/ directories.");
    }
}

