"use client";

import { createContext, useCallback, useContext, useEffect, useState, type ReactNode } from "react";
import {
  DEFAULT_PALETTE,
  PALETTE_COOKIE_MAX_AGE_SECONDS,
  PALETTE_COOKIE_NAME,
  PALETTE_STORAGE_KEY,
  isColorPalette,
  type ColorPalette,
} from "@/lib/color-palettes";

type PaletteContextValue = {
  palette: ColorPalette;
  setPalette: (palette: ColorPalette) => void;
};

const PaletteContext = createContext<PaletteContextValue | null>(null);

function persistPaletteCookie(palette: ColorPalette) {
  const secure = window.location.protocol === "https:" ? "; Secure" : "";
  document.cookie = `${PALETTE_COOKIE_NAME}=${palette}; Path=/; Max-Age=${PALETTE_COOKIE_MAX_AGE_SECONDS}; SameSite=Lax${secure}`;
}

export function PaletteProvider({ children, savedPalette }: { children: ReactNode; savedPalette: ColorPalette | null }) {
  const [palette, setCurrentPalette] = useState<ColorPalette>(savedPalette ?? DEFAULT_PALETTE);

  const applyPalette = useCallback((next: ColorPalette) => {
    document.documentElement.dataset.palette = next;
    setCurrentPalette(next);
  }, []);

  useEffect(() => {
    if (savedPalette === null) {
      let restored = document.documentElement.dataset.palette;
      try {
        restored = window.localStorage.getItem(PALETTE_STORAGE_KEY) ?? restored;
      } catch {
        // Use the palette already applied to the document when storage is unavailable.
      }

      if (isColorPalette(restored) && restored !== DEFAULT_PALETTE) {
        applyPalette(restored);
        persistPaletteCookie(restored);
      }
    }

    function syncStorage(event: StorageEvent) {
      if (event.key !== PALETTE_STORAGE_KEY && event.key !== null) return;
      const next = isColorPalette(event.newValue) ? event.newValue : DEFAULT_PALETTE;
      applyPalette(next);
    }

    window.addEventListener("storage", syncStorage);
    return () => window.removeEventListener("storage", syncStorage);
  }, [applyPalette, savedPalette]);

  const setPalette = useCallback((next: ColorPalette) => {
    applyPalette(next);
    persistPaletteCookie(next);
    try {
      if (next === DEFAULT_PALETTE) window.localStorage.removeItem(PALETTE_STORAGE_KEY);
      else window.localStorage.setItem(PALETTE_STORAGE_KEY, next);
    } catch {
      // Appearance changes still work when browser storage is unavailable.
    }
  }, [applyPalette]);

  return <PaletteContext.Provider value={{ palette, setPalette }}>{children}</PaletteContext.Provider>;
}

export function usePalette() {
  const context = useContext(PaletteContext);
  if (!context) throw new Error("usePalette must be used within PaletteProvider");
  return context;
}
