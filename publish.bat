@echo off
chcp 65001 >nul
setlocal enabledelayedexpansion

echo.
echo   ___                   ____                 __        ___ _    _ 
echo  / _ \ _ __   ___ _ __ ^|  _ \  ___  ___ _ __ \ \      / (_) ^| _(_)
echo ^| ^| ^| ^| '_ \ / _ \ '_ \^| ^| ^| ^|/ _ \/ _ \ '_ \ \ \ /\ / /^| ^| ^|/ / ^|
echo ^| ^|_^| ^| ^|_) ^|  __/ ^| ^| ^| ^|_^| ^|  __/  __/ ^|_) ^| \ V  V / ^| ^|   ^<^| ^|
echo  \___/^| .__/ \___^|_^| ^|_^|____/ \___^|\___^| .__/   \_/\_/  ^|_^|_^|\_\_^|
echo       ^|_^|                              ^|_^|                        
echo.
echo ============================================
echo            Windows Publish Script
echo ============================================
echo.

set "PUBLISH_DIR=publish"
set "BACKEND_DIR=%PUBLISH_DIR%\backend"
set "FRONTEND_DIR=%PUBLISH_DIR%\frontend"

:: Clean up old publish directory
if exist "%PUBLISH_DIR%" (
    echo Cleaning up old publish directory...
    rmdir /s /q "%PUBLISH_DIR%"
)

:: Create publish directory
echo Creating publish directory...
mkdir "%BACKEND_DIR%"
mkdir "%FRONTEND_DIR%"

:: ============================================
:: Build backend
:: ============================================
echo.
echo [1/2] Building backend project...
echo --------------------------------------------

dotnet publish src/OpenDeepWiki/OpenDeepWiki.csproj -c Release -o "%BACKEND_DIR%" -p:PublishSingleFile=true --self-contained true -r win-x64

if %ERRORLEVEL% neq 0 (
    echo Backend build failed!
    exit /b 1
)

:: Copy Prompts directory
if exist "src\OpenDeepWiki\Prompts" (
    echo Copying Prompts directory...
    xcopy /E /I /Y "src\OpenDeepWiki\Prompts" "%BACKEND_DIR%\Prompts"
)

:: Create backend .env example file
echo Creating backend .env example file...
(
echo # OpenDeepWiki backend environment variable configuration
echo # Copy this file to .env and modify the configuration
echo.
echo # Service listening address
echo URLS=http://localhost:8080
echo.
echo # Database configuration ^(Supports: sqlite, postgresql^)
echo DB_TYPE=sqlite
echo CONNECTION_STRING=Data Source=./opendeepwiki.db
echo.
echo # Repository storage directory
echo REPOSITORIES_DIRECTORY=./repositories
echo.
echo # AI service configuration ^(Global default, used for Chat and other features^)
echo CHAT_API_KEY=your-api-key-here
echo ENDPOINT=https://api.openai.com/v1
echo CHAT_REQUEST_TYPE=OpenAI
echo.
echo # Wiki generator configuration - catalog generation
echo WIKI_CATALOG_MODEL=gpt-4o
echo WIKI_CATALOG_ENDPOINT=https://api.openai.com/v1
echo WIKI_CATALOG_API_KEY=your-catalog-api-key
echo WIKI_CATALOG_REQUEST_TYPE=OpenAI
echo.
echo # Wiki generator configuration - content generation
echo WIKI_CONTENT_MODEL=gpt-4o
echo WIKI_CONTENT_ENDPOINT=https://api.openai.com/v1
echo WIKI_CONTENT_API_KEY=your-content-api-key
echo WIKI_CONTENT_REQUEST_TYPE=OpenAI
echo.
echo # Wiki generator configuration - translation ^(Optional, uses content generation config if not set^)
echo # WIKI_TRANSLATION_MODEL=gpt-4o
echo # WIKI_TRANSLATION_ENDPOINT=https://api.openai.com/v1
echo # WIKI_TRANSLATION_API_KEY=your-translation-api-key
echo # WIKI_TRANSLATION_REQUEST_TYPE=OpenAI
echo.
echo # Wiki generation parallelism ^(Default: 5^)
echo WIKI_PARALLEL_COUNT=5
echo.
echo # Multi-language support ^(Comma-separated, e.g., en,zh,ja,ko^)
echo WIKI_LANGUAGES=en,zh
echo.
echo # JWT configuration (Please change in production)
echo JWT_SECRET_KEY=OpenDeepWiki-Default-Secret-Key-Please-Change-In-Production-Environment-2024
) > "%BACKEND_DIR%\.env.example"

echo Backend build complete!

:: ============================================
:: Build frontend
:: ============================================
echo.
echo [2/2] Building frontend project...
echo --------------------------------------------

cd web

:: Install dependencies
if not exist "node_modules" (
    echo Installing frontend dependencies...
    call npm install
    if !ERRORLEVEL! neq 0 (
        echo Frontend dependency installation failed!
        cd ..
        exit /b 1
    )
)

:: Build frontend (API_PROXY_URL is read dynamically at runtime)
echo Building frontend project...
call npm run build

if %ERRORLEVEL% neq 0 (
    echo Frontend build failed!
    cd ..
    exit /b 1
)

cd ..

:: Copy frontend standalone build artifacts
echo Copying frontend build artifacts...
xcopy /E /I /Y "web\.next\standalone\*" "%FRONTEND_DIR%\"
xcopy /E /I /Y "web\.next\static" "%FRONTEND_DIR%\.next\static"
xcopy /E /I /Y "web\public" "%FRONTEND_DIR%\public"

:: Create frontend .env example file
echo Creating frontend .env example file...
(
echo # OpenDeepWiki frontend environment variable configuration
echo # Set this environment variable when starting the frontend service
echo.
echo # Backend API proxy address (Read dynamically at runtime)
echo API_PROXY_URL=http://localhost:8080
) > "%FRONTEND_DIR%\.env.example"

echo Frontend build complete!

:: ============================================
:: Create start scripts
:: ============================================
echo.
echo Creating start scripts...

:: Backend start script
(
echo @echo off
echo chcp 65001 ^>nul
echo echo Starting OpenDeepWiki backend service...
echo.
echo :: Load environment variables from .env file (if exists)
echo if exist ".env" ^(
echo     echo Loading .env configuration file...
echo     for /f "usebackq tokens=1,* delims==" %%%%a in ^(".env"^) do ^(
echo         if not "%%%%a"=="" if not "%%%%a:~0,1%%"=="#" ^(
echo             set "%%%%a=%%%%b"
echo         ^)
echo     ^)
echo ^)
echo.
echo :: Set default values (if not set in .env)
echo if not defined URLS set URLS=http://localhost:8080
echo.
echo echo Backend service address: %%URLS%%
echo echo.
echo.
echo OpenDeepWiki.exe
echo.
echo pause
) > "%BACKEND_DIR%\start-backend.bat"

:: Frontend start script
(
echo @echo off
echo chcp 65001 ^>nul
echo echo Starting OpenDeepWiki frontend service...
echo.
echo :: Set port
echo set PORT=3000
echo set HOSTNAME=0.0.0.0
echo.
echo echo Frontend service address: http://localhost:%%PORT%%
echo echo.
echo.
echo node server.js
echo.
echo pause
) > "%FRONTEND_DIR%\start-frontend.bat"

:: Overall start script
(
echo @echo off
echo chcp 65001 ^>nul
echo setlocal
echo.
echo echo ============================================
echo echo   OpenDeepWiki Service Startup
echo echo ============================================
echo echo.
echo.
echo :: Get script directory
echo set "SCRIPT_DIR=%%~dp0"
echo.
echo :: Start backend service (new window)
echo echo Starting backend service...
echo start "OpenDeepWiki Backend" cmd /c "cd /d \"%%SCRIPT_DIR%%backend\" ^&^& start-backend.bat"
echo.
echo :: Wait for backend to start
echo echo Waiting for backend service to start...
echo timeout /t 5 /nobreak ^>nul
echo.
echo :: Start frontend service (new window)
echo echo Starting frontend service...
echo start "OpenDeepWiki Frontend" cmd /c "cd /d \"%%SCRIPT_DIR%%frontend\" ^&^& start-frontend.bat"
echo.
echo echo.
echo echo ============================================
echo echo   Service Started
echo echo   Backend: http://localhost:8080
echo echo   Frontend: http://localhost:3000
echo echo ============================================
echo echo.
echo echo Press any key to close this window (service will continue to run)...
echo pause ^>nul
) > "%PUBLISH_DIR%\start-all.bat"

:: ============================================
:: Finish
:: ============================================
echo.
echo ============================================
echo   Publish Complete!
echo ============================================
echo.
echo Publish directory structure:
echo   %PUBLISH_DIR%\
echo   ├── backend\          Backend Service
echo   │   ├── .env.example  Environment Example
echo   │   └── start-backend.bat
echo   ├── frontend\         Frontend Service
echo   │   ├── .env.example  Environment Example
echo   │   └── start-frontend.bat
echo   └── start-all.bat     One-click Start Script
echo.
echo Usage instructions:
echo   1. Copy backend\.env.example to backend\.env and configure
echo   2. Copy frontend\.env.example to frontend\.env.local and configure
echo   3. Run start-all.bat to start all services
echo.

pause
