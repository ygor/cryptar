#!/bin/bash
# Cryptar - Stop Script
# Kills all running Cryptar processes

echo "🛑 Stopping all Cryptar processes..."

# Kill by process name
pkill -f "Cryptar.Backend" 2>/dev/null && echo "  ✅ Backend stopped" || echo "  ℹ️  Backend not running"
pkill -f "Cryptar.Frontend" 2>/dev/null && echo "  ✅ Frontend stopped" || echo "  ℹ️  Frontend not running"

# Kill any dotnet processes running in Cryptar directories
ps aux | grep -E "dotnet.*Cryptar" | grep -v grep | awk '{print $2}' | xargs -r kill -9 2>/dev/null || true

echo ""
echo "✅ Cleanup complete!"
echo ""
echo "Verify no processes are running:"
ps aux | grep -E "Cryptar|dotnet.*5100|dotnet.*5101" | grep -v grep || echo "  No Cryptar processes found ✅"

