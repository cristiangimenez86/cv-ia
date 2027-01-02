"use client";

import { useLayoutEffect, useState } from "react";

const MOBILE_QUERY = "(max-width: 760px), (max-width: 1024px) and (pointer: coarse)";
/** The drawer fills the visual viewport, including when the keyboard opens. */
const EDGE_PX = 0;
/** Minimum height so header + a bit of scroll + input stay usable. */
const MIN_PANEL_HEIGHT_PX = 200;

export type ChatMobileVisualViewportLayout = { top: number; height: number };

/**
 * On touch devices and narrow screens, sizes the chat panel to `visualViewport` so the on-screen keyboard leaves
 * messages and input visible (Android Chrome / iOS Safari).
 */
export function useChatMobileVisualViewport(): ChatMobileVisualViewportLayout | null {
  const [layout, setLayout] = useState<ChatMobileVisualViewportLayout | null>(null);

  useLayoutEffect(() => {
    const vv = window.visualViewport;
    if (!vv) {
      return;
    }

    const mm = window.matchMedia(MOBILE_QUERY);

    const sync = () => {
      if (!mm.matches) {
        setLayout(null);
        return;
      }
      const height = Math.max(MIN_PANEL_HEIGHT_PX, vv.height - EDGE_PX * 2);
      const top = vv.offsetTop + EDGE_PX;
      setLayout({ top, height });
    };

    sync();
    vv.addEventListener("resize", sync);
    vv.addEventListener("scroll", sync);
    mm.addEventListener("change", sync);
    return () => {
      vv.removeEventListener("resize", sync);
      vv.removeEventListener("scroll", sync);
      mm.removeEventListener("change", sync);
    };
  }, []);

  return layout;
}
