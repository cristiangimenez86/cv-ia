import { NextResponse, type NextRequest } from "next/server";
import { resolveLocale } from "@/lib/locale/resolveLocale";
import {
  DEFAULT_LOCALE,
  LOCALE_COOKIE_NAME,
  SUPPORTED_LOCALES,
  type SupportedLocale,
} from "@/lib/locale/config";

/**
 * Next.js 16 Proxy (formerly Middleware).
 *
 * Two responsibilities, one file:
 *
 * 1. **Root auto-detect (`/`)**: negotiate the best locale from the
 *    `NEXT_LOCALE` cookie (wins when valid) or `Accept-Language`, then 307
 *    redirect to `/<locale>`. Response carries `Vary: Accept-Language, Cookie`
 *    and `Cache-Control: private, no-cache` so shared caches never pin the
 *    wrong target.
 * 2. Set the locale and nonce-based CSP for the app layout, including 404s.
 *
 * API routes, health, and Next.js internals are excluded via the matcher.
 */
export function proxy(request: NextRequest): NextResponse {
  const pathname = request.nextUrl.pathname;

  if (pathname === "/") {
    return redirectFromRoot(request);
  }

  return applyPageHeaders(request, pathname);
}

function redirectFromRoot(request: NextRequest): NextResponse {
  const cookieValue = request.cookies.get(LOCALE_COOKIE_NAME)?.value ?? null;
  const acceptLanguage = request.headers.get("accept-language");

  const locale = resolveLocale({
    acceptLanguage,
    cookieValue,
    supported: SUPPORTED_LOCALES,
    fallback: DEFAULT_LOCALE,
  });

  const target = new URL(`/${locale}`, request.url);
  const response = NextResponse.redirect(target, 307);

  response.headers.set("Vary", "Accept-Language, Cookie");
  response.headers.set("Cache-Control", "private, no-cache");

  if (process.env.NODE_ENV !== "production") {
    response.headers.set("X-Resolved-Locale", locale);
  }

  return response;
}

function applyPageHeaders(request: NextRequest, pathname: string): NextResponse {
  const segment = pathname.split("/")[1] ?? "";
  const locale: SupportedLocale = isSupportedLocale(segment)
    ? segment
    : DEFAULT_LOCALE;

  const nonce = Buffer.from(crypto.randomUUID()).toString("base64");
  const isDev = process.env.NODE_ENV === "development";
  const policy = [
    "default-src 'self'",
    `script-src 'self' 'nonce-${nonce}' 'strict-dynamic'${isDev ? " 'unsafe-eval'" : ""}`,
    "style-src 'self' 'unsafe-inline'",
    "img-src 'self' data: blob:",
    "font-src 'self'",
    "connect-src 'self'",
    "object-src 'none'",
    "base-uri 'none'",
    "frame-ancestors 'none'",
    "form-action 'self'",
  ].join("; ");

  const headers = new Headers(request.headers);
  headers.set("x-locale", locale);
  headers.set("x-nonce", nonce);
  headers.set("Content-Security-Policy", policy);

  const response = NextResponse.next({ request: { headers } });
  response.headers.set("Content-Security-Policy", policy);
  response.headers.set("Cache-Control", "private, no-store");
  return response;
}

function isSupportedLocale(value: string): value is SupportedLocale {
  return (SUPPORTED_LOCALES as readonly string[]).includes(value);
}

export const config = {
  matcher: ["/((?!api/|_next/|health$).*)"],
};
