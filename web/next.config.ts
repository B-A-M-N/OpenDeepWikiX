import type { NextConfig } from "next";
import createNextIntlPlugin from 'next-intl/plugin';

const withNextIntl = createNextIntlPlugin('./i18n/request.ts');

const nextConfig: NextConfig = {
  output: 'standalone',
  // API Proxy changed to runtime dynamic forwarding，See app/api/[...path]/route.ts
  // Environment variable API_PROXY_URL Read at runtime，No build-time baking required
  turbopack: {
    rules: {},
  },
};

export default withNextIntl(nextConfig);
