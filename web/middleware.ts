import { NextRequest, NextResponse } from 'next/server';

const supportedLocales = ['zh', 'en', 'ko', 'ja'];
const defaultLocale = 'en';

export function middleware(request: NextRequest) {
  // Prioritize from URL Get language settings from query parameters（Used for repository documentation pages）
  const urlLang = request.nextUrl.searchParams.get('lang');
  
  // From cookie Get language settings from
  const cookieLocale = request.cookies.get('NEXT_LOCALE')?.value;
  
  // Priority: URL `lang` > cookie > default `zh`
  let locale = defaultLocale;
  if (urlLang && supportedLocales.includes(urlLang)) {
    locale = urlLang;
  } else if (cookieLocale && supportedLocales.includes(cookieLocale)) {
    locale = cookieLocale;
  }
  
  // Will locale Add to request headers，For i18n Configure use
  const requestHeaders = new Headers(request.headers);
  requestHeaders.set('x-next-intl-locale', locale);

  const response = NextResponse.next({
    request: {
      headers: requestHeaders,
    },
  });

  if (urlLang && supportedLocales.includes(urlLang)) {
    response.cookies.set('NEXT_LOCALE', locale, {
      path: '/',
      sameSite: 'lax',
    });
  }

  return response;
}

export const config = {
  matcher: ['/((?!api|_next|_vercel|.*\\..*).*)'],
};
