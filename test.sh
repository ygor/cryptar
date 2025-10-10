#!/bin/bash
# Cryptar - Test Script
# Runs all tests with detailed reporting

set -e

# Colors for output
GREEN='\033[0;32m'
BLUE='\033[0;34m'
YELLOW='\033[1;33m'
RED='\033[0;31m'
NC='\033[0m' # No Color

echo "🧪 Cryptar Test Suite"
echo "━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━"
echo ""

# Check if dotnet is installed
if ! command -v dotnet &> /dev/null; then
    echo "❌ Error: .NET SDK not found. Please install .NET 8.0 SDK."
    exit 1
fi

# Parse command line arguments
VERBOSE=false
FILTER=""

while [[ $# -gt 0 ]]; do
    case $1 in
        -v|--verbose)
            VERBOSE=true
            shift
            ;;
        -f|--filter)
            FILTER="$2"
            shift 2
            ;;
        -h|--help)
            echo "Usage: ./test.sh [options]"
            echo ""
            echo "Options:"
            echo "  -v, --verbose     Show detailed test output"
            echo "  -f, --filter      Filter tests (e.g., 'Category=Contract')"
            echo "  -h, --help        Show this help message"
            echo ""
            echo "Examples:"
            echo "  ./test.sh                           # Run all tests"
            echo "  ./test.sh -v                        # Run all tests with verbose output"
            echo "  ./test.sh -f 'Category=Contract'    # Run only contract tests"
            echo "  ./test.sh -f 'FullyQualifiedName~Unit'  # Run only unit tests"
            exit 0
            ;;
        *)
            echo "Unknown option: $1"
            echo "Use -h or --help for usage information"
            exit 1
            ;;
    esac
done

# Build the solution
echo "${BLUE}📦 Building solution...${NC}"
dotnet build Cryptar.sln --configuration Debug

if [ $? -ne 0 ]; then
    echo ""
    echo "${RED}❌ Build failed!${NC}"
    exit 1
fi

echo ""
echo "${GREEN}✅ Build successful${NC}"
echo ""

# Prepare test command
TEST_CMD="dotnet test Cryptar.sln --no-build"

if [ "$VERBOSE" = true ]; then
    TEST_CMD="$TEST_CMD --verbosity normal"
else
    TEST_CMD="$TEST_CMD --verbosity quiet"
fi

if [ -n "$FILTER" ]; then
    TEST_CMD="$TEST_CMD --filter \"$FILTER\""
    echo "${BLUE}🔍 Running filtered tests: $FILTER${NC}"
else
    echo "${BLUE}🧪 Running all tests...${NC}"
fi

echo ""

# Run tests
eval $TEST_CMD

TEST_RESULT=$?

echo ""

# Summary
if [ $TEST_RESULT -eq 0 ]; then
    echo "${GREEN}━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━${NC}"
    echo "${GREEN}  ✅ ALL TESTS PASSED!${NC}"
    echo "${GREEN}━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━${NC}"
else
    echo "${RED}━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━${NC}"
    echo "${RED}  ❌ TESTS FAILED${NC}"
    echo "${RED}━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━━${NC}"
    echo ""
    echo "${YELLOW}💡 Tip: Run with -v for detailed output${NC}"
fi

echo ""

# Quick reference
if [ $TEST_RESULT -eq 0 ] && [ -z "$FILTER" ]; then
    echo "${BLUE}📊 Quick Test Commands:${NC}"
    echo "   ./test.sh -f 'Category=Contract'        # Contract tests only"
    echo "   ./test.sh -f 'FullyQualifiedName~Unit'  # Unit tests only"
    echo "   ./test.sh -v                            # Verbose output"
    echo ""
fi

exit $TEST_RESULT

