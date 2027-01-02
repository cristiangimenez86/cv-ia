"use client";

import { ArrowUpRight, Code2, Mail, MapPin, MessageCircle, PanelLeft, PanelLeftClose, PanelLeftOpen, X } from "lucide-react";
import { useEffect, useId, useRef, useState, useSyncExternalStore, type ReactNode } from "react";
import { NavLinks, type NavItem } from "@/components/NavLinks";
import type { Locale, ProfileLink } from "@/lib/content/types";
import { LocaleToggle } from "@/components/LocaleToggle";
import { ThemeToggle } from "@/components/ThemeToggle";
import { getWhatsAppUrl } from "@/lib/profile";

const COMPACT_SIDEBAR_QUERY = "(max-width: 1024px)";
const SCROLL_THRESHOLD = 8;

function subscribeToCompactSidebar(update: () => void) {
  const media = window.matchMedia(COMPACT_SIDEBAR_QUERY);
  media.addEventListener("change", update);
  return () => media.removeEventListener("change", update);
}

function prefersCompactSidebar() {
  return window.matchMedia(COMPACT_SIDEBAR_QUERY).matches;
}

type Props = {
  locale: Locale;
  name: string;
  headline: string;
  version: string;
  email?: string;
  phone?: string;
  location?: string;
  links: ProfileLink[];
  navItems: NavItem[];
};

export function Header({ locale, name, headline, version, email, phone, location, links, navItems }: Props) {
  const es = locale === "es";
  const navigationLabel = es ? "Navegación del CV" : "CV navigation";
  const menuId = useId();
  const menu = useRef<HTMLDialogElement>(null);
  const mobileBar = useRef<HTMLDivElement>(null);
  const compactByDefault = useSyncExternalStore(subscribeToCompactSidebar, prefersCompactSidebar, () => false);
  const [collapsedOverride, setCollapsedOverride] = useState<boolean | null>(null);
  const collapsed = collapsedOverride ?? compactByDefault;
  const [menuOpen, setMenuOpen] = useState(false);
  const [mobileBarHidden, setMobileBarHidden] = useState(false);

  useEffect(() => {
    let previousY = Math.max(0, window.scrollY);

    const updateMobileBar = () => {
      const maxY = Math.max(0, document.documentElement.scrollHeight - window.innerHeight);
      const currentY = Math.max(0, Math.min(window.scrollY, maxY));
      if (currentY <= SCROLL_THRESHOLD) {
        previousY = currentY;
        setMobileBarHidden(false);
        return;
      }

      const distance = currentY - previousY;
      if (Math.abs(distance) < SCROLL_THRESHOLD) return;
      previousY = currentY;
      setMobileBarHidden(distance > 0);
    };

    window.addEventListener("scroll", updateMobileBar, { passive: true });
    return () => window.removeEventListener("scroll", updateMobileBar);
  }, []);

  useEffect(() => {
    const bar = mobileBar.current;
    if (!bar) return;
    const observer = new ResizeObserver(() => {
      if (!bar.getClientRects().length) menu.current?.close();
    });
    observer.observe(bar);
    return () => observer.disconnect();
  }, []);

  const renderFooter = (onNavigate?: () => void) => (
    <div className="cv-rail-bottom">
      {(email || phone || location) && (
        <>
          <p className="cv-eyebrow cv-rail-contact-label">{es ? "Contacto directo" : "Direct contact"}</p>
          <div className="cv-rail-contact">
            {email && (
              <a className="cv-rail-link" href={`mailto:${email}`} aria-label={es ? `Correo ${email}` : `Email ${email}`} title={email}>
                <Mail size={15} strokeWidth={1.6} aria-hidden />
                <span>{email}</span>
              </a>
            )}
            {phone && (
              <a className="cv-rail-link" href={getWhatsAppUrl(phone)} target="_blank" rel="noopener noreferrer"
                aria-label={`WhatsApp ${phone}`} title={`WhatsApp ${phone}`}>
                <MessageCircle size={15} strokeWidth={1.6} aria-hidden />
                <span>{phone}</span>
              </a>
            )}
            {location && (
              <a className="cv-rail-link cv-rail-location" href="#contact" onClick={onNavigate}>
                <MapPin size={15} strokeWidth={1.6} aria-hidden />
                <span>{location}</span>
              </a>
            )}
          </div>
        </>
      )}
      {links.length > 0 && (
        <div className="cv-rail-socials">
          {links.map(({ label, href }) => (
            <a key={href} href={href} target="_blank" rel="noopener noreferrer">
              {label} <ArrowUpRight size={13} strokeWidth={1.6} aria-hidden />
            </a>
          ))}
        </div>
      )}
      <span className="cv-rail-footer">
        <span className="cv-rail-footer-label">{es ? "CV · Español · " : "CV · English · "}</span>{version}
      </span>
    </div>
  );

  const renderRail = (control: ReactNode, onNavigate?: () => void) => (
    <>
      <div className="cv-rail-header">
        <a className="cv-identity" href="#inicio" onClick={onNavigate} aria-label={es ? "Ir al inicio" : "Go to top"}>
          <span className="cv-monogram" aria-hidden="true"><Code2 size={23} strokeWidth={1.6} /></span>
          <span className="cv-identity-text"><strong>{name}</strong><small>{headline}</small></span>
        </a>
        {control}
      </div>
      <NavLinks navItems={navItems} label={navigationLabel} onNavigate={onNavigate} />
      {renderFooter(onNavigate)}
    </>
  );

  const desktopButtonLabel = collapsed
    ? es ? "Ampliar menú" : "Expand navigation"
    : es ? "Plegar menú" : "Collapse navigation";
  const DesktopIcon = collapsed ? PanelLeftOpen : PanelLeftClose;
  const closeMenu = () => menu.current?.close();
  const closeMenuLabel = es ? "Cerrar menú" : "Close navigation";
  const openMenuLabel = es ? "Abrir menú" : "Open navigation";

  return (
    <>
      <aside className="cv-sidebar" data-collapsed={collapsed} aria-label={navigationLabel}>
        {renderRail(
          <button type="button" className="cv-menu-button" aria-controls="cv-desktop-nav" aria-expanded={!collapsed}
            aria-label={desktopButtonLabel} title={desktopButtonLabel} onClick={() => setCollapsedOverride(!collapsed)}>
            <DesktopIcon size={18} strokeWidth={1.6} aria-hidden />
          </button>,
        )}
      </aside>
      <div className="cv-mobile-bar" data-scroll-hidden={mobileBarHidden} ref={mobileBar}>
        <button type="button" className="cv-menu-button" aria-label={openMenuLabel} title={openMenuLabel}
          aria-controls={menuId} aria-haspopup="dialog" aria-expanded={menuOpen}
          onClick={() => {
            menu.current?.showModal();
            setMenuOpen(Boolean(menu.current?.open));
          }}>
          <PanelLeft size={18} strokeWidth={1.6} aria-hidden />
        </button>
        <div className="cv-mobile-controls">
          <ThemeToggle locale={locale} />
          <LocaleToggle currentLocale={locale} />
        </div>
      </div>
      <dialog
        id={menuId}
        className="cv-mobile-menu"
        aria-label={navigationLabel}
        ref={menu}
        onClose={() => setMenuOpen(false)}
        onClick={event => {
          if (event.target !== event.currentTarget) return;
          const bounds = event.currentTarget.getBoundingClientRect();
          if (event.clientX < bounds.left || event.clientX > bounds.right
            || event.clientY < bounds.top || event.clientY > bounds.bottom) closeMenu();
        }}
      >
        <div className="cv-mobile-rail">
          {renderRail(
            <button type="button" className="cv-menu-button" aria-label={closeMenuLabel} title={closeMenuLabel} onClick={closeMenu}>
              <X size={18} strokeWidth={1.6} aria-hidden />
            </button>,
            closeMenu,
          )}
        </div>
      </dialog>
    </>
  );
}
