import { NextRequest, NextResponse } from 'next/server';

// Cache environment variables and last load time
let cachedApiUrl: string | null = null;
let lastLoadTime = 0;
const CACHE_TTL = 5000; // 5second cache，Convenient for hot update

/**
 * Dynamic loading .env File Acquisition API_PROXY_URL
 * Priority：System environment variable > .env.local > .env
 */
function getApiProxyUrl(): string {
  // Prefer system environment variables（Docker/K8s Incoming）
  if (process.env.API_PROXY_URL) {
    return process.env.API_PROXY_URL;
  }

  const now = Date.now();
  // Use cache（But do not cache null values）
  if (cachedApiUrl !== null && cachedApiUrl !== '' && (now - lastLoadTime) < CACHE_TTL) {
    return cachedApiUrl;
  }

  try {
    // Use require Avoid bundling at build time Node.js Module
    // eslint-disable-next-line @typescript-eslint/no-require-imports
    const fs = require('fs');
    // eslint-disable-next-line @typescript-eslint/no-require-imports
    const path = require('path');
    // eslint-disable-next-line @typescript-eslint/no-require-imports
    const dotenv = require('dotenv');

    // Dynamic reading .env File
    const rootDir = process.cwd();
    const envLocalPath = path.resolve(rootDir, '.env.local');
    const envPath = path.resolve(rootDir, '.env');

    let parsedUrl: string | null = null;

    // Priority loading .env.local
    if (fs.existsSync(envLocalPath)) {
      const result = dotenv.config({ path: envLocalPath });
      if (result.parsed?.API_PROXY_URL) {
        parsedUrl = result.parsed.API_PROXY_URL;
      }
    }

    // Secondly load .env（If .env.local Not set）
    if (!parsedUrl && fs.existsSync(envPath)) {
      const result = dotenv.config({ path: envPath });
      if (result.parsed?.API_PROXY_URL) {
        parsedUrl = result.parsed.API_PROXY_URL;
      }
    }

    if (parsedUrl) {
      cachedApiUrl = parsedUrl;
      lastLoadTime = now;
      return cachedApiUrl!;
    }
  } catch {
    // Module loading failed
  }

  cachedApiUrl = null; // Do not cache null values，Reread next time
  lastLoadTime = now;
  return '';
}

// Generation request ID
function generateRequestId(): string {
  return `req_${Date.now()}_${Math.random().toString(36).substring(2, 8)}`;
}

// Format timestamp
function formatTimestamp(): string {
  return new Date().toISOString();
}

// Calculation time elapsed
function formatDuration(startTime: number): string {
  return `${Date.now() - startTime}ms`;
}

// Log output for forced refresh（In production environment console.log Maybe buffered）
function log(message: string): void {
  process.stdout.write(message + '\n');
}

function logError(message: string): void {
  process.stderr.write(message + '\n');
}

async function proxyRequest(request: NextRequest) {
  const requestId = generateRequestId();
  const startTime = Date.now();
  const apiUrl = getApiProxyUrl();
  const pathname = request.nextUrl.pathname;
  const searchParams = request.nextUrl.search;

  log(`[${formatTimestamp()}] [${requestId}] ➡️  ${request.method} ${pathname}${searchParams}`);
  
  // Check if environment variables are configured
  if (!apiUrl) {
    logError(`[${formatTimestamp()}] [${requestId}] ❌ API_PROXY_URL Environment variable not configured`);
    return NextResponse.json(
      {
        error: 'API_PROXY_URL_NOT_CONFIGURED',
        message: 'Backend API Address not configured，Please set API_PROXY_URL Environment variable',
        requestId,
        timestamp: formatTimestamp(),
      },
      { status: 503 }
    );
  }

  const targetUrl = `${apiUrl}${pathname}${searchParams}`;
  log(`[${formatTimestamp()}] [${requestId}] 🎯 Forwarding target: ${targetUrl}`);

  try {
    // for building forwarding requests headers
    const headers = new Headers();
    request.headers.forEach((value, key) => {
      // Skip host Related header
      if (!['host', 'connection'].includes(key.toLowerCase())) {
        headers.set(key, value);
      }
    });

    // Forward request
    log(`[${formatTimestamp()}] [${requestId}] 🚀 Start forwarding request...`);
    const response = await fetch(targetUrl, {
      method: request.method,
      headers,
      body: request.body,
      // @ts-expect-error duplex is required for streaming body
      duplex: 'half',
      redirect: 'manual',
    });

    log(`[${formatTimestamp()}] [${requestId}] ✅ Backend response: ${response.status} ${response.statusText} [${formatDuration(startTime)}]`);

    // Pass through redirects directly to the browser
    if (response.status === 302 || response.status === 301) {
      const location = response.headers.get('location');
      if (location) {
        log(`[${formatTimestamp()}] [${requestId}] 🔄 Passing through redirect to: ${location}`);
        return NextResponse.redirect(location, response.status as 301 | 302);
      }
    }

    // Build response headers
    const responseHeaders = new Headers();
    response.headers.forEach((value, key) => {
      // Skip some that should not be forwarded header
      if (!['content-encoding', 'transfer-encoding'].includes(key.toLowerCase())) {
        responseHeaders.set(key, value);
      }
    });

    // Add proxy info to response headers
    responseHeaders.set('X-Proxy-Request-Id', requestId);
    responseHeaders.set('X-Proxy-Duration', formatDuration(startTime));

    // Return response
    return new NextResponse(response.body, {
      status: response.status,
      statusText: response.statusText,
      headers: responseHeaders,
    });
  } catch (error) {
    const duration = formatDuration(startTime);
    const errorMessage = error instanceof Error ? error.message : 'Unknown error';
    const errorStack = error instanceof Error ? error.stack : undefined;
    
    logError(`[${formatTimestamp()}] [${requestId}] ❌ Proxy request failed [${duration}]`);
    logError(`[${formatTimestamp()}] [${requestId}] 📛 Error information: ${errorMessage}`);
    if (errorStack) {
      logError(`[${formatTimestamp()}] [${requestId}] 📚 Error stack:\n${errorStack}`);
    }
    
    // Determine error type
    const isConnectionError = errorMessage.includes('ECONNREFUSED') || 
                              errorMessage.includes('ETIMEDOUT') ||
                              errorMessage.includes('fetch failed') ||
                              errorMessage.includes('ENOTFOUND');

    if (isConnectionError) {
      logError(`[${formatTimestamp()}] [${requestId}] 🔌 Connection error: Unable to connect to ${apiUrl}`);
      return NextResponse.json(
        {
          error: 'BACKEND_CONNECTION_FAILED',
          message: `Unable to connect to backend service: ${apiUrl}`,
          detail: errorMessage,
          requestId,
          timestamp: formatTimestamp(),
          duration,
        },
        { status: 502 }
      );
    }

    return NextResponse.json(
      {
        error: 'PROXY_ERROR',
        message: 'Proxy request failed',
        detail: errorMessage,
        requestId,
        timestamp: formatTimestamp(),
        duration,
      },
      { status: 500 }
    );
  }
}

export async function GET(request: NextRequest) {
  return proxyRequest(request);
}

export async function POST(request: NextRequest) {
  return proxyRequest(request);
}

export async function PUT(request: NextRequest) {
  return proxyRequest(request);
}

export async function DELETE(request: NextRequest) {
  return proxyRequest(request);
}

export async function PATCH(request: NextRequest) {
  return proxyRequest(request);
}

export async function OPTIONS(request: NextRequest) {
  return proxyRequest(request);
}
