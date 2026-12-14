import { createElement, useEffect, useRef, type ReactNode } from 'react'
import { Link, NavLink, useLocation } from 'react-router'
import { useSession } from '../../../shared/auth/useSession'
import { LinkButton } from '../../../shared/ui/Button'
import { Logo } from '../../../shared/ui/Logo'
import { SITE_PAGES, SYNTHETIC_NOTE, type SitePage } from '../domain/content'
import { nextPage } from '../domain/path'
import { ArrowRight, LogIn, Info, Compass, House, Layers, Users, BadgeCheck, ShieldCheck, Gauge, Play, Calculator, ChartColumn, MessageSquare, Workflow, PiggyBank, type LucideIcon } from '../../../shared/ui/icons'

const SITE_ICONS: Record<string, LucideIcon> = { '': House, product: Layers, story: Workflow, value: PiggyBank, tools: Calculator, charts: ChartColumn, together: MessageSquare, roles: Users, trust: BadgeCheck, assistant: Compass, security: ShieldCheck, status: Gauge, demo: Play }

const APP = 'Campus Insights'

const navItem = (p: SitePage) => (
  <li key={p.path}><NavLink to={p.path === '' ? '/about' : `/about/${p.path}`} end className="mk-nav__link">{createElement(SITE_ICONS[p.path] ?? Info, { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}{p.label}</NavLink></li>
)

/** The frame of the About site: skip link, brand and page links, the page, and a footer with the call to action and the synthetic-data note. */
export function SiteLayout({ page, children }: { page: SitePage; children: ReactNode }) {
  const session = useSession()
  const { pathname } = useLocation()
  const main = useRef<HTMLElement>(null)
  const first = useRef(true)
  const nav = useRef<HTMLElement>(null)
  useEffect(() => {
    const previous = document.title
    document.title = `${page.path === '' ? APP : page.label} · ${APP}`
    return () => { document.title = previous }
  }, [page])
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
  const next = nextPage(page.path)
  const cta = session ? { to: '/', label: 'Open the app' } : { to: '/sign-in', label: 'Sign in to the demo' }
  return (
    <div className="mk">
      <a className="skip-link" href="#main">Skip to main content</a>
      <header className="mk-head">
        <div className="mk-wrap mk-head__row">
          <Link to="/about" className="mk-brand" aria-label="Campus Insights overview"><Logo className="mk-brand__logo" size={112} decorative small /><span className="mk-brand__text"><span className="mk-brand__name"><span className="mk-brand__campus">Campus</span> Insights</span><span className="mk-brand__tag">The Insights Engine</span><span className="mk-brand__slogan">See More. Understand More. Do More.</span></span></Link>
          <LinkButton icon={LogIn} to={cta.to} className="mk-head__cta">{cta.label}</LinkButton>
        </div>
      </header>
      <nav className="mk-nav" aria-label="About" ref={nav}>
        <ul className="mk-wrap mk-nav__list">{SITE_PAGES.filter((p) => !p.group).map(navItem)}</ul>
        <div className="mk-wrap mk-nav__tech">
          <span className="mk-nav__label" id="mk-nav-tech">For technical readers</span>
          <ul className="mk-nav__list" aria-labelledby="mk-nav-tech">{SITE_PAGES.filter((p) => p.group === 'technical').map(navItem)}</ul>
        </div>
      </nav>
      <main id="main" ref={main} tabIndex={-1} className="mk-main">
        {children}
        {next && (
          <nav className="mk-next" aria-label="Next page">
            <div className="mk-wrap mk-next__row">
              <p><span className="muted">Next</span> <strong>{next.title}</strong></p>
              <LinkButton icon={ArrowRight} to={`/about/${next.path}`}>{next.label}</LinkButton>
            </div>
          </nav>
        )}
      </main>
      <footer className="mk-foot">
        <div className="mk-wrap">
          <h2 className="mk-h2">See it for yourself</h2>
          <p className="mk-lead">Sixteen roles, one portfolio, every number explained and something to do about it. Pick a role and look around.</p>
          <div className="row">
            <LinkButton icon={LogIn} to={cta.to}>{cta.label}</LinkButton>
            <LinkButton icon={Compass} to="/about/demo" variant="secondary">Take the five-minute tour</LinkButton>
          </div>
          <p className="mk-foot__note">{SYNTHETIC_NOTE}</p>
        </div>
      </footer>
    </div>
  )
}
