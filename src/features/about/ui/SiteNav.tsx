import { createElement } from 'react'
import { NavLink, useLocation } from 'react-router'
import { PhoneMenu } from '../../../shared/ui/PhoneMenu'
import { titleCase } from '../../../shared/ui/titleCase'
import type { SitePage } from '../domain/content'
import { sitePath, type SiteConfig } from '../domain/siteConfig'
import { SITE_ICONS } from './siteIcons'
import { Compass, Info, type LucideIcon } from '../../../shared/ui/icons'


const navItem = (site: SiteConfig, icons: Readonly<Record<string, LucideIcon>>) => (p: SitePage) => (
  <li key={p.path}><NavLink to={p.href ?? sitePath(site, p.path)} end={p.path !== 'next'} className="mk-nav__link">{createElement(icons[p.path] ?? Info, { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}{titleCase(p.label)}</NavLink></li>
)

/** The page links and the "For technical readers" row. The Campus One launcher draws the same bar above its cards, so the two always agree. */
export function SiteNav({ site, icons = SITE_ICONS, navRef, label = 'About', className = 'mk-nav' }: { site: SiteConfig; icons?: Readonly<Record<string, LucideIcon>>; navRef?: React.Ref<HTMLElement>; label?: string; className?: string }) {
  const item = navItem(site, icons)
  const pathname = useLocation().pathname.replace(/(.)\/$/, '$1')
  const here = site.pages.find((p) => { const to = p.href ?? sitePath(site, p.path); return pathname === to || (p.path === 'next' && pathname.startsWith(to + '/')) })
  return (
    <nav className={className} aria-label={label} ref={navRef}>
      <PhoneMenu overlay label={label + ' pages'} current={here ? titleCase(here.label) : 'Menu'} icon={here ? icons[here.path] ?? Info : Compass}>
        <ul className="mk-wrap mk-nav__list">{site.pages.filter((p) => !p.group).map(item)}</ul>
        {site.pages.some((p) => p.group === 'work') && (
          <div className="mk-wrap mk-nav__tech">
            <span className="mk-nav__label" id="mk-nav-work">The work</span>
            <ul className="mk-nav__list" aria-labelledby="mk-nav-work">{site.pages.filter((p) => p.group === 'work').map(item)}</ul>
          </div>
        )}
        <div className="mk-wrap mk-nav__tech">
          <span className="mk-nav__label" id="mk-nav-tech">{site.groupLabel}</span>
          <ul className="mk-nav__list" aria-labelledby="mk-nav-tech">{site.pages.filter((p) => p.group === 'technical').map(item)}</ul>
        </div>
      </PhoneMenu>
    </nav>
  )
}

