@echo off
echo ========================================
echo  Integration Gateway - Startup Script
echo ========================================
echo.

echo Checking if .env file exists...
if not exist .env (
    echo .env file not found. Copying from .env.example...
    copy .env.example .env
    echo.
    echo IMPORTANT: Please edit .env file with your actual configuration values!
    echo Press any key to continue after editing .env file...
    pause
)

echo Starting Integration Gateway services...
echo.

echo 1. Starting infrastructure services (PostgreSQL, Redis)...
docker-compose up -d postgres redis

echo.
echo 2. Waiting for services to be ready...
timeout /t 10 /nobreak > nul

echo.
echo 3. Starting Integration Gateway API...
docker-compose up -d integration-gateway

echo.
echo 4. Services started successfully!
echo.
echo Available endpoints:
echo - API: http://localhost:8080
echo - Swagger: http://localhost:8080/swagger
echo - Health Check: http://localhost:8080/health
echo.
echo To view logs: docker-compose logs -f
echo To stop services: docker-compose down
echo.
pause