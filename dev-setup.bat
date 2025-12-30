@echo off
echo ========================================
echo  Integration Gateway - Development Setup
echo ========================================
echo.

echo Setting up development environment...
echo.

echo 1. Checking prerequisites...
dotnet --version >nul 2>&1
if errorlevel 1 (
    echo ERROR: .NET 8 SDK not found. Please install .NET 8 SDK first.
    echo Download from: https://dotnet.microsoft.com/download/dotnet/8.0
    pause
    exit /b 1
)

docker --version >nul 2>&1
if errorlevel 1 (
    echo ERROR: Docker not found. Please install Docker Desktop first.
    echo Download from: https://www.docker.com/products/docker-desktop
    pause
    exit /b 1
)

echo ✓ .NET 8 SDK found
echo ✓ Docker found
echo.

echo 2. Starting infrastructure services only...
docker-compose up -d postgres redis

echo.
echo 3. Waiting for services to be ready...
timeout /t 15 /nobreak > nul

echo.
echo 4. Restoring NuGet packages...
dotnet restore

echo.
echo 5. Building solution...
dotnet build

echo.
echo 6. Running database migrations (if any)...
REM Add migration commands here when implemented
REM dotnet ef database update --project src/IntegrationGateway.Infrastructure

echo.
echo 7. Development environment ready!
echo.
echo "Infrastructure services running:"
echo "- PostgreSQL: localhost:5432"
echo "- Redis: localhost:6379"
echo.
echo "To start the API in development mode:"
echo "cd src/IntegrationGateway.Api"
echo "dotnet run"
echo.
echo "To run tests:"
echo "dotnet test"
echo.
echo "To stop infrastructure:"
echo "docker-compose down"
echo.
pause