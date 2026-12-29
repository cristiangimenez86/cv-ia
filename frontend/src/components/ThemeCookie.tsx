"use client";

import { useEffect } from "react";
import { useTheme } from "next-themes";
import { THEME_COOKIE_MAX_AGE_SECONDS, THEME_COOKIE_NAME, isTheme } from "@/lib/theme";

/**
 * Tells the server which theme to render. If React has to rebuild the page while it loads, it restores the server's
 * attributes, so a class that only exists in the browser would be lost for an instant.
 */
export function ThemeCookie() {
  const { theme } = useTheme();

  useEffect(() => {
    if (!isTheme(theme)) return;
    const secure = window.location.protocol === "https:" ? "; Secure" : "";
    document.cookie = `${THEME_COOKIE_NAME}=${theme}; Path=/; Max-Age=${THEME_COOKIE_MAX_AGE_SECONDS}; SameSite=Lax${secure}`;
  }, [theme]);

  return null;
}
