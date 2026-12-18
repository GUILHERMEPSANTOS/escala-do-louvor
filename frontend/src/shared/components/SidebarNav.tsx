"use client";

import Link from "next/link";
import { usePathname } from "next/navigation";
import {
  CalendarDays,
  CircleHelp,
  Home,
  ListMusic,
  Menu,
  MessageSquare,
  PanelLeftClose,
  PanelLeftOpen,
  UserRound,
  Users,
  X,
} from "lucide-react";

const NAV_ITEMS = [
  { href: "/", label: "Início", icon: Home },
  { href: "/escalas", label: "Escalas", icon: CalendarDays },
  { href: "/minha-escala", label: "Minha escala", icon: UserRound },
  { href: "/hinos", label: "Hinos", icon: ListMusic },
  { href: "/equipe", label: "Equipe", icon: Users },
  { href: "/chat", label: "Chat", icon: MessageSquare },
  { href: "/ajuda", label: "Ajuda", icon: CircleHelp },
] as const;

interface SidebarNavProps {
  collapsed: boolean;
  mobileOpen: boolean;
  onToggleCollapse: () => void;
  onToggleMobile: () => void;
  onCloseMobile: () => void;
}

export function SidebarNav({
  collapsed,
  mobileOpen,
  onToggleCollapse,
  onToggleMobile,
  onCloseMobile,
}: SidebarNavProps) {
  const pathname = usePathname();

  return (
    <>
      <div className="mobile-topbar">
        <span className="mobile-topbar-title">Hinos de Domingo</span>
        <button
          type="button"
          className="ghost"
          onClick={onToggleMobile}
          aria-expanded={mobileOpen}
          aria-controls="sidebar-nav"
          aria-label={
            mobileOpen ? "Fechar menu de navegação" : "Abrir menu de navegação"
          }
        >
          {mobileOpen ? <X size={20} aria-hidden /> : <Menu size={20} aria-hidden />}
          <span>{mobileOpen ? "Fechar" : "Menu"}</span>
        </button>
      </div>

      {mobileOpen && (
        <button
          type="button"
          className="sidebar-backdrop"
          aria-label="Fechar menu de navegação"
          onClick={onCloseMobile}
        />
      )}

      <aside className="sidebar" aria-label="Navegação lateral">
        <div className="sidebar-head">
          {!collapsed && <span className="sidebar-brand">Escala do Louvor</span>}
          <button
            type="button"
            className="sidebar-toggle"
            onClick={onToggleCollapse}
            aria-expanded={!collapsed}
            aria-controls="sidebar-nav"
            aria-label={
              collapsed ? "Expandir menu lateral" : "Recolher menu lateral"
            }
            title={collapsed ? "Expandir menu" : "Recolher menu"}
          >
            {collapsed ? (
              <PanelLeftOpen size={20} aria-hidden />
            ) : (
              <PanelLeftClose size={20} aria-hidden />
            )}
          </button>
        </div>

        <nav id="sidebar-nav" aria-label="Seções do aplicativo">
          <ul className="sidebar-list">
            {NAV_ITEMS.map(({ href, label, icon: Icon }) => {
              const active = pathname === href;
              return (
                <li key={href}>
                  <Link
                    href={href}
                    className={active ? "sidebar-link active" : "sidebar-link"}
                    aria-current={active ? "page" : undefined}
                    title={collapsed ? label : undefined}
                    onClick={onCloseMobile}
                  >
                    <Icon size={20} aria-hidden />
                    <span className={collapsed ? "sidebar-label-collapsed" : undefined}>
                      {label}
                    </span>
                  </Link>
                </li>
              );
            })}
          </ul>
        </nav>
      </aside>
    </>
  );
}
