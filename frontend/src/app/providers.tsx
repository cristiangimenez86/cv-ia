"use client";

import { ThemeProvider } from "next-themes";
import { PaletteProvider } from "@/components/PaletteProvider";
import { DynamicFavicon } from "@/components/DynamicFavicon";
import { ThemeCookie } from "@/components/ThemeCookie";
import type { ColorPalette } from "@/lib/color-palettes";
import { DEFAULT_THEME, THEME_STORAGE_KEY } from "@/lib/theme";

type Props = {
  children: React.ReactNode;
  nonce?: string;
  savedPalette: ColorPalette | null;
};

export function Providers({ children, nonce, savedPalette }: Props) {
  return (
    <ThemeProvider
      nonce={nonce}
      attribute="class"
      defaultTheme={DEFAULT_THEME}
      enableSystem={false}
      storageKey={THEME_STORAGE_KEY}
    >
      <ThemeCookie />
      <PaletteProvider savedPalette={savedPalette}>
        <DynamicFavicon />
        {children}
      </PaletteProvider>
    </ThemeProvider>
  );
}
