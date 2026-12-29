"use client";

import { ThemeProvider } from "next-themes";
import { PaletteProvider } from "@/components/PaletteProvider";
import { DynamicFavicon } from "@/components/DynamicFavicon";
import type { ColorPalette } from "@/lib/color-palettes";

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
      defaultTheme="dark"
      enableSystem={false}
      storageKey="cv.theme"
    >
      <PaletteProvider savedPalette={savedPalette}>
        <DynamicFavicon />
        {children}
      </PaletteProvider>
    </ThemeProvider>
  );
}
