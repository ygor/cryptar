#!/bin/bash
# Cryptar - Start Script
# Starts both backend and frontend servers

set -e

echo "🚀 Starting Cryptar..."
echo ""

# Colors for output
GREEN='\033[0;32m'
BLUE='\033[0;34m'
NC='\033[0m' # No Color

# Check if dotnet is installed
if ! command -v dotnet &> /dev/null; then
    echo "❌ Error: .NET SDK not found. Please install .NET 8.0 SDK."
    exit 1
fi

echo "${BLUE}📦 Building project...${NC}"
dotnet build Cryptar.sln

echo ""
echo "${GREEN}✅ Build complete!${NC}"
echo ""
echo "${BLUE}🔧 Starting Backend (ASP.NET Core)...${NC}"
echo "   Backend will be available at: http://localhost:5000"
echo ""
echo "${BLUE}🎨 Starting Frontend (Blazor WASM)...${NC}"
echo "   Frontend will be available at: http://localhost:5001"
echo ""
echo "${GREEN}━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━${NC}"
echo "${GREEN}  🎉 Application Starting!${NC}"
echo "${GREEN}━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━${NC}"
echo ""
echo "Press Ctrl+C to stop all services"
echo ""

# Function to cleanup on exit
cleanup() {
    echo ""
    echo "${BLUE}🛑 Stopping services...${NC}"
    kill $(jobs -p) 2>/dev/null || true
    echo "${GREEN}✅ All services stopped${NC}"
    exit 0
}

# Trap Ctrl+C
trap cleanup INT TERM

# Start backend in background
(
    cd src/Cryptar.Backend
    dotnet run --no-build
) &

BACKEND_PID=$!

# Give backend time to start
sleep 2

# Start frontend in background
(
    cd src/Cryptar.Frontend
    dotnet run --no-build
) &

FRONTEND_PID=$!

# Wait for both processes
wait $BACKEND_PID $FRONTEND_PID

