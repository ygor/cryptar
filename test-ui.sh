#!/bin/bash
# Cryptar - UI Test Script
# Runs Playwright end-to-end tests, automatically starting/stopping the app if needed

set -e

# Colors for output
GREEN='\033[0;32m'
BLUE='\033[0;34m'
YELLOW='\033[1;33m'
RED='\033[0;31m'
NC='\033[0m' # No Color

echo "🎭 Cryptar UI Test Suite (Playwright)"
echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
echo ""

# Check if dotnet is installed
if ! command -v dotnet &> /dev/null; then
    echo "❌ Error: .NET SDK not found. Please install .NET 8.0 SDK."
    exit 1
fi

# Parse command line arguments
HEADLESS=true
BACKEND_URL="http://localhost:5100"
FRONTEND_URL="http://localhost:5101"
USE_EXISTING_APP=false

while [[ $# -gt 0 ]]; do
    case $1 in
        --show-browser)
            HEADLESS=false
            shift
            ;;
        --backend-url)
            BACKEND_URL="$2"
            shift 2
            ;;
        --frontend-url)
            FRONTEND_URL="$2"
            shift 2
            ;;
        --use-existing)
            USE_EXISTING_APP=true
            shift
            ;;
        -h|--help)
            echo "Usage: ./test-ui.sh [options]"
            echo ""
            echo "Options:"
            echo "  --show-browser       Show the browser during tests (default: headless)"
            echo "  --backend-url URL    Backend URL (default: http://localhost:5000)"
            echo "  --frontend-url URL   Frontend URL (default: http://localhost:5001)"
            echo "  --use-existing       Use already-running app (don't start/stop)"
            echo "  -h, --help           Show this help message"
            echo ""
            echo "By default, this script will:"
            echo "  1. Check if backend/frontend are running"
            echo "  2. Start them if they're not running"
            echo "  3. Run the UI tests"
            echo "  4. Stop them if we started them"
            echo ""
            echo "Use --use-existing if you have the app running and want to iterate quickly."
            exit 0
            ;;
        *)
            echo "Unknown option: $1"
            echo "Use -h or --help for usage information"
            exit 1
            ;;
    esac
done

# Track whether we started the services
BACKEND_PID=""
FRONTEND_PID=""
STARTED_BACKEND=false
STARTED_FRONTEND=false

# Cleanup function
cleanup() {
    echo ""
    if [ "$STARTED_BACKEND" = true ] && [ -n "$BACKEND_PID" ]; then
        echo "${BLUE}🛑 Stopping backend (PID: $BACKEND_PID)...${NC}"
        kill $BACKEND_PID 2>/dev/null || true
        wait $BACKEND_PID 2>/dev/null || true
    fi
    
    if [ "$STARTED_FRONTEND" = true ] && [ -n "$FRONTEND_PID" ]; then
        echo "${BLUE}🛑 Stopping frontend (PID: $FRONTEND_PID)...${NC}"
        kill $FRONTEND_PID 2>/dev/null || true
        wait $FRONTEND_PID 2>/dev/null || true
    fi
    
    if [ "$STARTED_BACKEND" = true ] || [ "$STARTED_FRONTEND" = true ]; then
        echo "${GREEN}✅ Cleanup complete${NC}"
    fi
}

# Set trap for cleanup on exit
trap cleanup EXIT INT TERM

# Check if backend is running
echo "${BLUE}🔍 Checking if backend is running at $BACKEND_URL...${NC}"
if curl -s -f "$BACKEND_URL/health" > /dev/null 2>&1; then
    echo "${GREEN}✅ Backend is already running${NC}"
    if [ "$USE_EXISTING_APP" = false ]; then
        echo "${YELLOW}   (will reuse existing instance)${NC}"
    fi
else
    if [ "$USE_EXISTING_APP" = true ]; then
        echo ""
        echo "${RED}❌ Backend is not running and --use-existing was specified${NC}"
        exit 1
    fi
    
    echo "${YELLOW}⚠️  Backend is not running${NC}"
    echo "${BLUE}🚀 Starting backend at $BACKEND_URL...${NC}"
    
    # Build backend first
    dotnet build src/Cryptar.Backend/Cryptar.Backend.csproj --verbosity quiet
    if [ $? -ne 0 ]; then
        echo "${RED}❌ Backend build failed${NC}"
        exit 1
    fi
    
    # Start backend in background with explicit URL
    (cd src/Cryptar.Backend && dotnet run --no-build --urls "$BACKEND_URL") > /tmp/cryptar-backend.log 2>&1 &
    BACKEND_PID=$!
    STARTED_BACKEND=true
    
    # Wait for backend to be ready
    echo "${BLUE}   Waiting for backend to start...${NC}"
    for i in {1..30}; do
        if curl -s -f "$BACKEND_URL/health" > /dev/null 2>&1; then
            echo "${GREEN}✅ Backend started successfully (PID: $BACKEND_PID)${NC}"
            break
        fi
        sleep 1
        if [ $i -eq 30 ]; then
            echo "${RED}❌ Backend failed to start within 30 seconds${NC}"
            echo "${YELLOW}   Check logs: tail /tmp/cryptar-backend.log${NC}"
            exit 1
        fi
    done
fi
echo ""

# Check if frontend is running
echo "${BLUE}🔍 Checking if frontend is running at $FRONTEND_URL...${NC}"
if curl -s -f "$FRONTEND_URL" > /dev/null 2>&1; then
    echo "${GREEN}✅ Frontend is already running${NC}"
    if [ "$USE_EXISTING_APP" = false ]; then
        echo "${YELLOW}   (will reuse existing instance)${NC}"
    fi
else
    if [ "$USE_EXISTING_APP" = true ]; then
        echo ""
        echo "${RED}❌ Frontend is not running and --use-existing was specified${NC}"
        exit 1
    fi
    
    echo "${YELLOW}⚠️  Frontend is not running${NC}"
    echo "${BLUE}🚀 Starting frontend at $FRONTEND_URL...${NC}"
    
    # Build frontend first
    dotnet build src/Cryptar.Frontend/Cryptar.Frontend.csproj --verbosity quiet
    if [ $? -ne 0 ]; then
        echo "${RED}❌ Frontend build failed${NC}"
        exit 1
    fi
    
    # Start frontend in background with explicit URL
    (cd src/Cryptar.Frontend && dotnet run --no-build --urls "$FRONTEND_URL") > /tmp/cryptar-frontend.log 2>&1 &
    FRONTEND_PID=$!
    STARTED_FRONTEND=true
    
    # Wait for frontend to be ready
    echo "${BLUE}   Waiting for frontend to start...${NC}"
    for i in {1..30}; do
        if curl -s -f "$FRONTEND_URL" > /dev/null 2>&1; then
            echo "${GREEN}✅ Frontend started successfully (PID: $FRONTEND_PID)${NC}"
            break
        fi
        sleep 1
        if [ $i -eq 30 ]; then
            echo "${RED}❌ Frontend failed to start within 30 seconds${NC}"
            echo "${YELLOW}   Check logs: tail /tmp/cryptar-frontend.log${NC}"
            exit 1
        fi
    done
    
    # Give Blazor a moment to fully initialize
    sleep 2
fi
echo ""

# Set environment variables
export CRYPTAR_BACKEND_URL="$BACKEND_URL"
export CRYPTAR_FRONTEND_URL="$FRONTEND_URL"
if [ "$HEADLESS" = false ]; then
    export CRYPTAR_UI_TESTS_HEADLESS="false"
fi

# Build the tests
echo "${BLUE}📦 Building UI tests...${NC}"
dotnet build tests/Cryptar.Frontend.Tests/Cryptar.Frontend.Tests.csproj --verbosity quiet

if [ $? -ne 0 ]; then
    echo ""
    echo "${RED}❌ Build failed!${NC}"
    exit 1
fi

echo ""
echo "${GREEN}✅ Build successful${NC}"
echo ""

# Run UI tests
if [ "$HEADLESS" = false ]; then
    echo "${BLUE}🎭 Running UI tests with visible browser...${NC}"
else
    echo "${BLUE}🎭 Running UI tests in headless mode...${NC}"
fi
echo ""

dotnet test tests/Cryptar.Frontend.Tests \
    --no-build \
    --filter "Category=UI" \
    --verbosity normal

TEST_RESULT=$?

echo ""

# Summary
if [ $TEST_RESULT -eq 0 ]; then
    echo "${GREEN}━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━${NC}"
    echo "${GREEN}  ✅ ALL UI TESTS PASSED!${NC}"
    echo "${GREEN}━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━${NC}"
else
    echo "${RED}━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━${NC}"
    echo "${RED}  ❌ UI TESTS FAILED${NC}"
    echo "${RED}━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━${NC}"
    echo ""
    echo "${YELLOW}💡 Tip: Use --show-browser to see what's happening${NC}"
    echo ""
    echo "Screenshots saved to: tests/Cryptar.Frontend.Tests/bin/Debug/net8.0/screenshots/"
    
    if [ "$STARTED_BACKEND" = true ] || [ "$STARTED_FRONTEND" = true ]; then
        echo ""
        echo "${YELLOW}Check logs:${NC}"
        [ "$STARTED_BACKEND" = true ] && echo "  Backend:  tail /tmp/cryptar-backend.log"
        [ "$STARTED_FRONTEND" = true ] && echo "  Frontend: tail /tmp/cryptar-frontend.log"
    fi
fi

echo ""

# Cleanup will happen via trap
exit $TEST_RESULT
