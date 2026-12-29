"use client";

import { useEffect, useState } from "react";
import { SECTION_ICONS } from "@/components/sectionIcons";

export type NavItem = { id: string; title: string };

type Props = {
  navItems: NavItem[];
  label: string;
  onNavigate?: () => void;
};

export function NavLinks({ navItems, label, onNavigate }: Props) {
  const [activeId, setActiveId] = useState<string | null>(null);

  useEffect(() => {
    let frame = 0;
    function update() {
      frame = 0;
      let nearest: string | null = null;
      let nearestTop = -Infinity;
      for (const { id } of navItems) {
        const element = document.getElementById(id);
        if (!element) continue;
        const top = element.getBoundingClientRect().top;
        if (top <= 155 && top > nearestTop) {
          nearest = id;
          nearestTop = top;
        }
      }
      if (window.scrollY > 0 && window.scrollY + window.innerHeight >= document.documentElement.scrollHeight - 4) {
        nearest = navItems.at(-1)?.id ?? nearest;
      }
      setActiveId(nearest);
    }

    function schedule() {
      if (!frame) frame = requestAnimationFrame(update);
    }

    schedule();
    window.addEventListener("scroll", schedule, { passive: true });
    window.addEventListener("resize", schedule);
    window.addEventListener("hashchange", schedule);
    return () => {
      cancelAnimationFrame(frame);
      window.removeEventListener("scroll", schedule);
      window.removeEventListener("resize", schedule);
      window.removeEventListener("hashchange", schedule);
    };
  }, [navItems]);

  return (
    <nav id={onNavigate ? undefined : "cv-desktop-nav"} className="cv-nav" aria-label={label}>
      {navItems.map(({ id, title }) => {
        const Icon = SECTION_ICONS[id];
        return (
          <a
            key={id}
            href={`#${id}`}
            onClick={() => {
              setActiveId(id);
              onNavigate?.();
            }}
            aria-current={activeId === id ? "location" : undefined}
            aria-label={title}
            title={title}
            className="cv-nav-link"
          >
            {Icon && <Icon size={18} strokeWidth={1.6} aria-hidden />}
            <span>{title}</span>
          </a>
        );
      })}
    </nav>
  );
}
