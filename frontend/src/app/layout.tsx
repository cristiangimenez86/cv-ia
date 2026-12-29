import { cookies, headers } from "next/headers";
import type { Viewport } from "next";
import { Geist, Geist_Mono } from "next/font/google";
import "./globals.css";
import { Providers } from "./providers";
import { BackendHealthIndicator } from "@/components/BackendHealthIndicator";
import { ChatWidget } from "@/components/chat/ChatWidget";
import { loadSiteConfig } from "@/lib/content/loader";
import { DEFAULT_PALETTE, PALETTE_BOOTSTRAP_SCRIPT, PALETTE_COOKIE_NAME, isColorPalette } from "@/lib/color-palettes";
import { DEFAULT_THEME, THEME_COOKIE_NAME, isTheme } from "@/lib/theme";

const geistSans = Geist({
  variable: "--font-geist-sans",
  subsets: ["latin"],
});

const geistMono = Geist_Mono({
  variable: "--font-geist-mono",
  subsets: ["latin"],
});

/** Helps mobile browsers resize the layout when the on-screen keyboard opens (with visualViewport hook). */
export const viewport: Viewport = {
  width: "device-width",
  initialScale: 1,
  interactiveWidget: "resizes-content",
};

export default async function RootLayout({
  children,
}: {
  children: React.ReactNode;
}) {
  const [headersList, cookieStore] = await Promise.all([headers(), cookies()]);
  const locale = headersList.get("x-locale") === "es" ? "es" : "en";
  const nonce = headersList.get("x-nonce") ?? undefined;
  const paletteCookie = cookieStore.get(PALETTE_COOKIE_NAME)?.value;
  const themeCookie = cookieStore.get(THEME_COOKIE_NAME)?.value;
  const theme = isTheme(themeCookie) ? themeCookie : DEFAULT_THEME;
  const savedPalette = isColorPalette(paletteCookie) ? paletteCookie : null;

  return (
    <html lang={locale} className={theme} data-palette={savedPalette ?? DEFAULT_PALETTE} suppressHydrationWarning>
      <head>
        {savedPalette === null && (
          <script id="cv-palette-bootstrap" nonce={nonce} dangerouslySetInnerHTML={{ __html: PALETTE_BOOTSTRAP_SCRIPT }} />
        )}
      </head>
      <body
        className={`${geistSans.variable} ${geistMono.variable} antialiased`}
        suppressHydrationWarning
      >
        <BackendHealthIndicator />
        <Providers nonce={nonce} savedPalette={savedPalette}>{children}</Providers>
        <ChatWidget contactEmail={loadSiteConfig().profile?.email ?? ""} />
      </body>
    </html>
  );
}
