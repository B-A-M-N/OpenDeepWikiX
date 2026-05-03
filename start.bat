set URLS=http://localhost:5085
REM Maximum parallel AI processing for document generation per user
SET TASK_MAX_SIZE_PER_USER=5
REM Model must support function calling
SET CHAT_MODEL=DeepSeek-V3
REM Analysis model, used to generate repository directory structure
SET ANALYSIS_MODEL=
REM Your API key
SET CHAT_API_KEY=
REM Set generation language, defaults to "Chinese"
SET LANGUAGE=
SET ENDPOINT=https://api.openai.com/v1
SET DB_TYPE=sqlite
REM Model provider, defaults to OpenAI. Supports AzureOpenAI and Anthropic
SET MODEL_PROVIDER=OpenAI
SET DB_CONNECTION_STRING=Data Source=./KoalaWiki.db
REM Whether to enable smart filtering, which may affect the AI's visibility of the repository directory
SET EnableSmartFilter=true
REM Repository incremental update interval, in days
SET UPDATE_INTERVAL=5
REM Maximum upload file limit, in MB
SET MAX_FILE_LIMIT=100
REM Deep research model, defaults to CHAT_MODEL if empty
SET DEEP_RESEARCH_MODEL=
REM Whether to enable incremental updates
SET ENABLE_INCREMENTAL_UPDATE=true

REM Build frontend project
echo Building frontend...
cd web-site
if not exist node_modules (
    echo Installing frontend dependencies...
    npm install
)
echo Building frontend project...
npm run build
cd ..

"KoalaWiki.exe"