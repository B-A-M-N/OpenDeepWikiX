#!/bin/bash

export URLS=http://localhost:5085
# Maximum number of parallel AI processing document generations per user
export TASK_MAX_SIZE_PER_USER=5
# Model must support function calling
export CHAT_MODEL=DeepSeek-V3
# Analysis model, used to generate repository directory structure
export ANALYSIS_MODEL=
# Your API key
export CHAT_API_KEY=
# Set generation language, defaults to "Chinese"
export LANGUAGE=
export ENDPOINT=https://api.openai.com/v1
export DB_TYPE=sqlite
# Model provider, defaults to OpenAI. Supports AzureOpenAI and Anthropic
export MODEL_PROVIDER=OpenAI
export DB_CONNECTION_STRING="Data Source=./KoalaWiki.db"
# Whether to enable smart filtering, which may affect the AI's visibility of the repository directory
export EnableSmartFilter=true
# Repository incremental update interval, in days
export UPDATE_INTERVAL=5
# Maximum upload file limit, in MB
export MAX_FILE_LIMIT=100
# Deep research model, defaults to CHAT_MODEL if empty
export DEEP_RESEARCH_MODEL=
# Whether to enable incremental updates
export ENABLE_INCREMENTAL_UPDATE=true

# Build frontend project
echo "Building frontend..."
cd web-site
if [ ! -d "node_modules" ]; then
    echo "Installing frontend dependencies..."
    npm install
fi
echo "Building frontend project..."
npm run build
cd ..

./KoalaWiki