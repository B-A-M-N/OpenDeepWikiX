# Check if docker compose is supported
DOCKER_COMPOSE := $(shell if docker compose version >/dev/null 2>&1; then echo "docker compose"; else echo "docker-compose"; fi)

# Check Node.js and npm
NODE_EXISTS := $(shell if node --version >/dev/null 2>&1; then echo "true"; else echo "false"; fi)
NPM_EXISTS := $(shell if npm --version >/dev/null 2>&1; then echo "true"; else echo "false"; fi)

# Check .NET CLI
DOTNET_EXISTS := $(shell if dotnet --version >/dev/null 2>&1; then echo "true"; else echo "false"; fi)

.PHONY: all build build-backend build-frontend build-docs build-arm build-amd build-backend-arm build-backend-amd up down restart dev dev-backend dev-web logs clean help test test-backend test-frontend lint lint-frontend format format-backend install install-frontend install-backend check-deps

all: build up

# Build all Docker images
build: build-frontend
	$(DOCKER_COMPOSE) build

# Build only backend service
build-backend:
	$(DOCKER_COMPOSE) build opendeepwiki

# Build frontend project
build-frontend:
	@echo "Building frontend..."
	@if [ "$(NODE_EXISTS)" = "false" ] || [ "$(NPM_EXISTS)" = "false" ]; then \
		echo "Error: Node.js or npm is not installed, please install Node.js first"; \
		exit 1; \
	fi
	cd web && npm install && npm run build
	@echo "Frontend build completed!"

# Build documentation site
build-docs:
	@echo "Building docs..."
	@if [ "$(NODE_EXISTS)" = "false" ] || [ "$(NPM_EXISTS)" = "false" ]; then \
		echo "Error: Node.js or npm is not installed, please install Node.js first"; \
		exit 1; \
	fi
	cd docs && npm install && npm run build
	@echo "Docs build completed!"

# Build all Docker images for ARM architecture
build-arm:
	$(DOCKER_COMPOSE) build --build-arg ARCH=arm64

# Build all Docker images for AMD architecture
build-amd:
	$(DOCKER_COMPOSE) build --build-arg ARCH=amd64

# Build backend service for ARM architecture
build-backend-arm:
	$(DOCKER_COMPOSE) build --build-arg ARCH=arm64 opendeepwiki

# Build backend service for AMD architecture
build-backend-amd:
	$(DOCKER_COMPOSE) build --build-arg ARCH=amd64 opendeepwiki

# Start all services
up:
	$(DOCKER_COMPOSE) up -d

# Stop all services
down:
	$(DOCKER_COMPOSE) down

# Restart all services
restart: down up

# Start development environment (non-background mode, logs visible)
dev:
	$(DOCKER_COMPOSE) up

# Start only backend development environment
dev-backend:
	$(DOCKER_COMPOSE) up opendeepwiki

# Start only frontend development environment
dev-web:
	$(DOCKER_COMPOSE) up web

# View service logs
logs:
	$(DOCKER_COMPOSE) logs -f

# Clean up all Docker resources (Use with caution)
clean:
	$(DOCKER_COMPOSE) down --rmi all --volumes --remove-orphans
	docker system prune -f

# Install dependencies
install: install-frontend install-backend

# Install frontend dependencies
install-frontend:
	@echo "Installing frontend dependencies..."
	@if [ "$(NODE_EXISTS)" = "false" ] || [ "$(NPM_EXISTS)" = "false" ]; then \
		echo "Error: Node.js or npm is not installed, please install Node.js first"; \
		exit 1; \
	fi
	cd web && npm install
	cd docs && npm install
	@echo "Frontend dependencies installed!"

# Install backend dependencies
install-backend:
	@echo "Installing backend dependencies..."
	@if [ "$(DOTNET_EXISTS)" = "false" ]; then \
		echo "Error: .NET CLI is not installed, please install .NET SDK first"; \
		exit 1; \
	fi
	dotnet restore OpenDeepWiki.sln
	@echo "Backend dependencies restored!"

# Run tests
test: test-backend test-frontend

# Run backend tests
test-backend:
	@echo "Running backend tests..."
	@if [ "$(DOTNET_EXISTS)" = "false" ]; then \
		echo "Error: .NET CLI is not installed, please install .NET SDK first"; \
		exit 1; \
	fi
	dotnet test tests/OpenDeepWiki.Tests/OpenDeepWiki.Tests.csproj --logger "console;verbosity=detailed"

# Run frontend tests
test-frontend:
	@echo "Running frontend tests..."
	@if [ "$(NODE_EXISTS)" = "false" ] || [ "$(NPM_EXISTS)" = "false" ]; then \
		echo "Error: Node.js or npm is not installed, please install Node.js first"; \
		exit 1; \
	fi
	cd web && npm test

# Code linting
lint: lint-frontend

# Frontend code linting
lint-frontend:
	@echo "Running frontend linting..."
	@if [ "$(NODE_EXISTS)" = "false" ] || [ "$(NPM_EXISTS)" = "false" ]; then \
		echo "Error: Node.js or npm is not installed, please install Node.js first"; \
		exit 1; \
	fi
	cd web && npm run lint
	cd docs && npm run lint

# Code formatting
format: format-backend

# Backend code formatting
format-backend:
	@echo "Formatting backend code..."
	@if [ "$(DOTNET_EXISTS)" = "false" ]; then \
		echo "Error: .NET CLI is not installed, please install .NET SDK first"; \
		exit 1; \
	fi
	dotnet format OpenDeepWiki.sln

# Check dependencies
check-deps:
	@echo "Checking dependencies..."
	@echo "Node.js: $$(node --version 2>/dev/null || echo 'Not installed')"
	@echo "npm: $$(npm --version 2>/dev/null || echo 'Not installed')"
	@echo ".NET: $$(dotnet --version 2>/dev/null || echo 'Not installed')"
	@echo "Docker: $$(docker --version 2>/dev/null || echo 'Not installed')"
	@echo "Docker Compose: $$($(DOCKER_COMPOSE) version 2>/dev/null || echo 'Not available')"

# Show help information
help:
	@echo "Usage:"
	@echo "  make build              - Build all Docker images"
	@echo "  make build-backend      - Build only backend service"
	@echo "  make build-frontend     - Build frontend project"
	@echo "  make build-docs         - Build documentation site"
	@echo "  make build-arm          - Build all images for ARM architecture"
	@echo "  make build-amd          - Build all images for AMD architecture"
	@echo "  make build-backend-arm  - Build backend service for ARM architecture"
	@echo "  make build-backend-amd  - Build backend service for AMD architecture"
	@echo "  make up                 - Start all services (detached mode)"
	@echo "  make down               - Stop all services"
	@echo "  make restart            - Restart all services"
	@echo "  make dev                - Start development environment (non-background mode, logs visible)"
	@echo "  make dev-backend        - Start only backend development environment"
	@echo "  make dev-web            - Start only frontend development environment"
	@echo "  make logs               - View service logs"
	@echo "  make clean              - Clean up all Docker resources (Use with caution)"
	@echo "  make install            - Install all dependencies"
	@echo "  make install-frontend   - Install frontend dependencies"
	@echo "  make install-backend    - Install backend dependencies"
	@echo "  make test               - Run all tests"
	@echo "  make test-backend       - Run backend tests"
	@echo "  make test-frontend      - Run frontend tests"
	@echo "  make lint               - Run code linting"
	@echo "  make lint-frontend      - Run frontend code linting"
	@echo "  make format             - Format code"
	@echo "  make format-backend     - Format backend code"
	@echo "  make check-deps         - Check system dependencies"
	@echo "  make help               - Show this help information"

# Default target
default: help
