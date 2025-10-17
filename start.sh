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

echo "${BLUE}📦 Building Tailwind CSS...${NC}"
cd src/Cryptar.Frontend
npm run build:css
cd ../..

echo ""
echo "${BLUE}📦 Building project...${NC}"
dotnet build Cryptar.sln

echo ""
echo "${GREEN}✅ Build complete!${NC}"
echo ""
echo "${BLUE}🔧 Starting Backend (ASP.NET Core)...${NC}"
echo "   Backend will be available at: http://localhost:5100"
echo ""
echo "${BLUE}🎨 Starting Frontend (Blazor WASM)...${NC}"
echo "   Frontend will be available at: http://localhost:5101"
echo ""
echo "${GREEN}━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━${NC}"
echo "${GREEN}  🎉 Application Starting!${NC}"
echo "${GREEN}━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━${NC}"
echo ""
echo "Press Ctrl+C to stop all services"
echo ""

# Store PIDs for cleanup
BACKEND_PID=""
FRONTEND_PID=""
_CLEANUP_DONE=""

# Function to cleanup on exit
cleanup() {
    # Prevent re-entrancy (e.g., EXIT after INT)
    trap - INT TERM EXIT
    set +e
    if [ -n "$_CLEANUP_DONE" ]; then
        return
    fi
    _CLEANUP_DONE=1
    echo ""
    echo "${BLUE}🛑 Stopping services...${NC}"
    
    # Kill backend and its children
    if [ -n "$BACKEND_PID" ]; then
        echo "  Stopping backend (PID: $BACKEND_PID)..."
        kill -TERM $BACKEND_PID 2>/dev/null || true
        # Also kill any child processes
        pkill -P $BACKEND_PID 2>/dev/null || true
    fi
    
    # Kill frontend and its children
    if [ -n "$FRONTEND_PID" ]; then
        echo "  Stopping frontend (PID: $FRONTEND_PID)..."
        kill -TERM $FRONTEND_PID 2>/dev/null || true
        # Also kill any child processes
        pkill -P $FRONTEND_PID 2>/dev/null || true
    fi
    
    # Wait a moment for graceful shutdown
    sleep 1
    
    # Force kill if still running
    if [ -n "$BACKEND_PID" ] && kill -0 $BACKEND_PID 2>/dev/null; then
        kill -9 $BACKEND_PID 2>/dev/null || true
    fi
    if [ -n "$FRONTEND_PID" ] && kill -0 $FRONTEND_PID 2>/dev/null; then
        kill -9 $FRONTEND_PID 2>/dev/null || true
    fi
    
    # Kill any remaining Cryptar processes
    pkill -f "Cryptar.Backend" 2>/dev/null || true
    pkill -f "Cryptar.Frontend" 2>/dev/null || true
    
    echo "${GREEN}✅ All services stopped${NC}"
    exit 0
}

# Trap Ctrl+C and termination (avoid EXIT to prevent double-invoke)
trap cleanup INT TERM

# Start backend in background
(
    cd src/Cryptar.Backend
    dotnet run --no-build --urls "http://localhost:5100" > /tmp/cryptar-backend.log 2>&1
) &

BACKEND_PID=$!
echo "  Backend started (PID: $BACKEND_PID)"
echo "  Backend logs: tail -f /tmp/cryptar-backend.log"

# Give backend time to start
sleep 2

# Start frontend in background
(
    cd src/Cryptar.Frontend
    dotnet run --no-build --urls "http://localhost:5101" > /tmp/cryptar-frontend.log 2>&1
) &

FRONTEND_PID=$!
echo "  Frontend started (PID: $FRONTEND_PID)"
echo "  Frontend logs: tail -f /tmp/cryptar-frontend.log"

# Wait for both processes
wait $BACKEND_PID $FRONTEND_PID

