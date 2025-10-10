namespace Cryptar.Backend.Tests.Helpers;

/// <summary>
/// Helper class for loading canonical contract examples from JSON files.
/// 
/// These files are the SINGLE SOURCE OF TRUTH for contract testing.
/// Never hard-code JSON in tests - always load from these files.
/// 
/// Location: specs/001-show-realtime-arbitrage/contracts/examples/
/// </summary>
public static class ContractExamples
{
    private static readonly string ContractExamplesPath = 
        Path.Combine(GetRepositoryRoot(), "specs", "001-show-realtime-arbitrage", "contracts", "examples");

    /// <summary>
    /// Loads a Kraken contract example JSON file.
    /// </summary>
    /// <param name="filename">Filename within kraken/ directory (e.g., "valid-ticker-minimal.json")</param>
    /// <returns>JSON string content</returns>
    public static string LoadKraken(string filename)
    {
        var path = Path.Combine(ContractExamplesPath, "kraken", filename);
        
        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"Contract example not found: {filename}. " +
                $"Expected at: {path}. " +
                $"Ensure the contract examples directory exists and contains the specified file.");
        }

        return File.ReadAllText(path);
    }

    /// <summary>
    /// Loads a Coinbase contract example JSON file.
    /// </summary>
    /// <param name="filename">Filename within coinbase/ directory</param>
    /// <returns>JSON string content</returns>
    public static string LoadCoinbase(string filename)
    {
        var path = Path.Combine(ContractExamplesPath, "coinbase", filename);
        
        if (!File.Exists(path))
        {
            throw new FileNotFoundException(
                $"Contract example not found: {filename}. " +
                $"Expected at: {path}");
        }

        return File.ReadAllText(path);
    }

    /// <summary>
    /// Gets all Kraken example filenames.
    /// </summary>
    public static IEnumerable<string> GetAllKrakenExamples()
    {
        var krakenDir = Path.Combine(ContractExamplesPath, "kraken");
        
        if (!Directory.Exists(krakenDir))
        {
            throw new DirectoryNotFoundException($"Kraken examples directory not found: {krakenDir}");
        }

        return Directory.GetFiles(krakenDir, "*.json")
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

        while (current != null)
        {
            // Look for .git directory or specs/ directory as indicator of repo root
            if (Directory.Exists(Path.Combine(current.FullName, ".git")) ||
                Directory.Exists(Path.Combine(current.FullName, "specs")))
            {
                return current.FullName;
            }

            current = current.Parent;
        }

        throw new InvalidOperationException(
            "Could not find repository root. " +
            $"Started from: {assemblyLocation}");
    }
}

