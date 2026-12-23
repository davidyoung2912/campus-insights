import { useEffect, useRef, type ReactNode } from 'react'
import { Link, useLocation } from 'react-router'
import { useSession } from '../../../shared/auth/useSession'
import { LinkButton } from '../../../shared/ui/Button'
import { Logo } from '../../../shared/ui/Logo'
import type { SitePage } from '../domain/content'
import { nextPage } from '../domain/path'
import { INSIGHTS_SITE, sitePath, type SiteConfig } from '../domain/siteConfig'
import { ArrowRight, LogIn, Compass, type LucideIcon } from '../../../shared/ui/icons'
import { SiteNav } from './SiteNav'
import { titleCase } from '../../../shared/ui/titleCase'
import { HeroContext } from './heroContext'
import { SITE_ICONS } from './siteIcons'
import { VISION_PATH } from '../suite/domain/vision'

/** The frame of the About site: skip link, brand and page links, the page, and a footer with the call to action and the synthetic-data note. */
export function SiteLayout({ page, children, site = INSIGHTS_SITE, icons = SITE_ICONS, hideNext = false }: { page: SitePage; children: ReactNode; /** A page with its own pager (a What's Next concept) hides the shared one. */ hideNext?: boolean; site?: SiteConfig; icons?: Readonly<Record<string, LucideIcon>> }) {
  const APP = site.name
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
  // The North Star is the far end of the menu: it leads nowhere further.
  const next = hideNext || page.path === VISION_PATH ? null : nextPage(page.path, site.pages, site.endPath)
  const cta = session ? site.signedIn : site.signIn
  return (
    <div className="mk">
      <a className="skip-link" href="#main">Skip to main content</a>
      <header className="mk-head">
        <div className="mk-wrap mk-head__row">
          <Link to={site.basePath} className="mk-brand" aria-label={`${APP} overview`}>{site.brandLogo ? <img className="mk-brand__logo" src={site.brandLogo.small} alt="" width={112} height={112} /> : <Logo className="mk-brand__logo" size={112} decorative small product={site.product} />}<span className="mk-brand__text"><span className="mk-brand__name"><span className="mk-brand__campus">Campus</span> {APP.replace('Campus ', '')}</span><span className="mk-brand__tag">{site.tagline}</span><span className="mk-brand__slogan">{site.slogan}</span></span></Link>
          <LinkButton icon={LogIn} to={cta.to} className="mk-head__cta">{cta.label}</LinkButton>
        </div>
      </header>
      <SiteNav site={site} icons={icons} navRef={nav} />
      <main id="main" ref={main} tabIndex={-1} className="mk-main">
        <HeroContext value={`${APP} - ${titleCase(page.label)}`}>{children}</HeroContext>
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
