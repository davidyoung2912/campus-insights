import { createElement, useEffect, useRef, type ReactNode } from 'react'
import { Link, NavLink, useLocation } from 'react-router'
import { useSession } from '../../../shared/auth/useSession'
import { LinkButton } from '../../../shared/ui/Button'
import { Logo } from '../../../shared/ui/Logo'
import { titleCase } from '../../../shared/ui/titleCase'
import type { SitePage } from '../domain/content'
import { nextPage } from '../domain/path'
import { INSIGHTS_SITE, sitePath, type SiteConfig } from '../domain/siteConfig'
import { ArrowRight, LogIn, Info, Compass, House, Layers, Users, BadgeCheck, ShieldCheck, Gauge, Play, Calculator, ChartColumn, MessageSquare, Workflow, PiggyBank, Rocket, Radar, Sparkles, ArrowLeftRight, Layers as Stack, type LucideIcon } from '../../../shared/ui/icons'

const SITE_ICONS: Record<string, LucideIcon> = { '': House, product: Layers, story: Workflow, value: PiggyBank, tools: Calculator, mycroft: Radar, charts: ChartColumn, together: MessageSquare, roles: Users, ecosystem: Layers, next: Rocket, architecture: Stack, intelligence: Sparkles, entrata: ArrowLeftRight, trust: BadgeCheck, assistant: Compass, security: ShieldCheck, status: Gauge, demo: Play }

const navItem = (site: SiteConfig, icons: Readonly<Record<string, LucideIcon>>) => (p: SitePage) => (
  <li key={p.path}><NavLink to={sitePath(site, p.path)} end={p.path !== 'next'} className={p.path === 'next' ? 'mk-nav__link mk-nav__link--next' : 'mk-nav__link'}>{createElement(icons[p.path] ?? Info, { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}{titleCase(p.label)}</NavLink></li>
)

/** The frame of the About site: skip link, brand and page links, the page, and a footer with the call to action and the synthetic-data note. */
export function SiteLayout({ page, children, site = INSIGHTS_SITE, icons = SITE_ICONS, hideNext = false }: { page: SitePage; children: ReactNode; /** A page with its own pager (a What's Next concept) hides the shared one. */ hideNext?: boolean; site?: SiteConfig; icons?: Readonly<Record<string, LucideIcon>> }) {
  const APP = site.name
  const item = navItem(site, icons)
  const session = useSession()
  const { pathname } = useLocation()
  const main = useRef<HTMLElement>(null)
  const first = useRef(true)
  const nav = useRef<HTMLElement>(null)
  useEffect(() => {
    const previous = document.title
    document.title = `${page.path === '' ? APP : page.label} · ${APP}`
    return () => { document.title = previous }
  }, [page, APP])
  // A page change scrolls to the top and moves focus to the page, so keyboard and screen-reader users start at the new content.
  useEffect(() => {
    if (first.current) { first.current = false; return }
    window.scrollTo(0, 0)
    main.current?.focus({ preventScroll: true })
  }, [pathname])
  // The menu sticks to the top and wraps to two or three rows on narrow screens, so jump links (#id) must clear its real height: html's scroll-padding reads --sticky-top.
  useEffect(() => {
    const el = nav.current
    if (!el) return
    const set = () => document.documentElement.style.setProperty('--sticky-top', `${el.offsetHeight}px`)
    set()
    const watch = new ResizeObserver(set)
    watch.observe(el)
    return () => { watch.disconnect(); document.documentElement.style.removeProperty('--sticky-top') }
  }, [])
  const next = hideNext ? null : nextPage(page.path, site.pages, site.endPath)
  const cta = session ? site.signedIn : site.signIn
  return (
    <div className="mk">
      <a className="skip-link" href="#main">Skip to main content</a>
      <header className="mk-head">
        <div className="mk-wrap mk-head__row">
          <Link to={site.basePath} className="mk-brand" aria-label={`${APP} overview`}><Logo className="mk-brand__logo" size={112} decorative small product={site.product} /><span className="mk-brand__text"><span className="mk-brand__name"><span className="mk-brand__campus">Campus</span> {APP.replace('Campus ', '')}</span><span className="mk-brand__tag">{site.tagline}</span><span className="mk-brand__slogan">{site.slogan}</span></span></Link>
          <LinkButton icon={LogIn} to={cta.to} className="mk-head__cta">{cta.label}</LinkButton>
        </div>
      </header>
      <nav className="mk-nav" aria-label="About" ref={nav}>
        <ul className="mk-wrap mk-nav__list">{site.pages.filter((p) => !p.group).map(item)}</ul>
        <div className="mk-wrap mk-nav__tech">
          <span className="mk-nav__label" id="mk-nav-tech">{site.groupLabel}</span>
          <ul className="mk-nav__list" aria-labelledby="mk-nav-tech">{site.pages.filter((p) => p.group === 'technical').map(item)}</ul>
        </div>
      </nav>
      <main id="main" ref={main} tabIndex={-1} className="mk-main">
        {children}
        {next && (
          <nav className="mk-next" aria-label="Next page">
            <div className="mk-wrap mk-next__row">
              <p><span className="muted">Next</span> <strong>{next.title}</strong></p>
              <LinkButton icon={ArrowRight} to={sitePath(site, next.path)}>{next.label}</LinkButton>
            </div>
          </nav>
        )}
      </main>
      <footer className="mk-foot">
        <div className="mk-wrap">
          <h2 className="mk-h2">{site.footer.title}</h2>
          <p className="mk-lead">{site.footer.lead}</p>
          <div className="row">
            <LinkButton icon={LogIn} to={cta.to}>{cta.label}</LinkButton>
            <LinkButton icon={Compass} to={sitePath(site, site.endPath)} variant="secondary">{site.footer.tourLabel}</LinkButton>
          </div>
          <p className="mk-foot__note">{site.note}</p>
        </div>
      </footer>
    </div>
  )
}
