@echo off
REM Build and push docs Document Mirror
cd /d %~dp0..
docker build -t crpi-j9ha7sxwhatgtvj4.cn-shenzhen.personal.cr.aliyuncs.com/open-deepwiki/opendeepwiki-docs:latest -f docs/Dockerfile docs
if %errorlevel% neq 0 (
    echo Build failed!
    pause
    exit /b 1
)
echo Build completed，Start pushing image...
docker push crpi-j9ha7sxwhatgtvj4.cn-shenzhen.personal.cr.aliyuncs.com/open-deepwiki/opendeepwiki-docs:latest
if %errorlevel% neq 0 (
    echo Push Failed!
) else (
    echo Push Completed: crpi-j9ha7sxwhatgtvj4.cn-shenzhen.personal.cr.aliyuncs.com/open-deepwiki/opendeepwiki-docs:latest
)
pause
