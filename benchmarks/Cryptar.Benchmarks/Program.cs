using BenchmarkDotNet.Running;
using Cryptar.Benchmarks;

Console.WriteLine("🚀 Cryptar Performance Benchmarks");
Console.WriteLine("==================================");
Console.WriteLine();

BenchmarkRunner.Run<PriceProcessingBenchmarks>();

Console.WriteLine();
Console.WriteLine("✅ Benchmarks complete! Review results above.");
Console.WriteLine();
Console.WriteLine("Performance Targets:");
Console.WriteLine("  • Price Update Ingestion: < 5ms");
Console.WriteLine("  • Spread Calculation: < 3ms");
Console.WriteLine("  • Opportunity Detection: < 5ms");
Console.WriteLine("  • End-to-End Pipeline: < 100ms");
