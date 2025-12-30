#!/bin/bash

echo "========================================"
echo " Integration Gateway - Startup Script"
echo "========================================"
echo

# Check if .env file exists
if [ ! -f .env ]; then
    echo ".env file not found. Copying from .env.example..."
    cp .env.example .env
    echo
    echo "IMPORTANT: Please edit .env file with your actual configuration values!"
    echo "Press Enter to continue after editing .env file..."
    read -r
fi

echo "Starting Integration Gateway services..."
echo

echo "1. Starting infrastructure services (PostgreSQL, Redis)..."
docker-compose up -d postgres redis

echo
echo "2. Waiting for services to be ready..."
sleep 10

echo
echo "3. Starting Integration Gateway API..."
docker-compose up -d integration-gateway

echo
echo "4. Services started successfully!"
echo
echo "Available endpoints:"
echo "- API: http://localhost:8080"
echo "- Swagger: http://localhost:8080/swagger"
echo "- Health Check: http://localhost:8080/health"
echo
echo "To view logs: docker-compose logs -f"
echo "To stop services: docker-compose down"
echo