using BenchmarkDotNet.Running;
using Cryptar.Benchmarks;

Console.WriteLine("🚀 Cryptar Performance Benchmarks - Feature 002");
Console.WriteLine("=================================================");
Console.WriteLine();
Console.WriteLine("Running benchmarks:");
Console.WriteLine("  1. OpportunityFilterBenchmarks (T086)");
Console.WriteLine("  2. OpportunityDetectionBenchmarks (T087)");
Console.WriteLine("  3. PriceProcessingBenchmarks (Feature 001 baseline)");
Console.WriteLine();

// Feature 002 - Phase 8 benchmarks
BenchmarkRunner.Run<OpportunityFilterBenchmarks>();
BenchmarkRunner.Run<OpportunityDetectionBenchmarks>();

// Feature 001 baseline benchmarks
BenchmarkRunner.Run<PriceProcessingBenchmarks>();

Console.WriteLine();
Console.WriteLine("✅ All benchmarks complete! Review results above.");
Console.WriteLine();
Console.WriteLine("Performance Targets (Feature 002):");
Console.WriteLine("  • Filtering 100 opportunities: < 50ms");
Console.WriteLine("  • Sorting 100 opportunities: < 50ms");
Console.WriteLine("  • Opportunity calculation: < 3ms");
Console.WriteLine("  • Price update ingestion: < 5ms");
Console.WriteLine("  • Memory usage: < 750MB sustained");
