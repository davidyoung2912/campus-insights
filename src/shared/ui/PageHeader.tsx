import { useRef, useState, type ComponentType } from 'react'
import { useLocation, useNavigate } from 'react-router'
import { useProduct } from '../product/useProduct'
import { ArrowLeft } from './icons'
import { TipCard } from './TipCard'
import { titleCase } from './titleCase'
import { canGoBack } from './trail'

interface PageHeaderProps {
  /** The page's one h1. */
  title: string
  /** One line saying what the person can do here. */
  subtext?: string
  /** Show the Back button (every screen except the tab landing pages). */
  back?: boolean
  /** For an app whose tips are not found from the address (`suiteTips.ts`). An id with no tips draws no card. */
  tipId?: string
  /** The icon shown before the title: the icon of the tab the screen belongs to. */
  icon?: ComponentType<{ 'aria-hidden'?: boolean | 'true' | 'false'; className?: string }>
}

/** The coloured bar at the top of every screen. Its colour is the shell's `data-area`. */
export function PageHeader({ title, subtext, back, icon: Icon, tipId }: PageHeaderProps) {
  const navigate = useNavigate()
  const home = useProduct().homePath
  // The wiggle plays once per visit to a screen: the first time the pointer enters the header after arriving.
  const { key } = useLocation()
  const wiggled = useRef<string | null>(null)
  const [wiggling, setWiggling] = useState(false)
  return (
    <>
    <div className="page page--head">
      <header
        className={`page-header${wiggling ? ' page-header--wiggle' : ''}`}
        onMouseEnter={() => { if (wiggled.current !== key) { wiggled.current = key; setWiggling(true) } }}
        onAnimationEnd={() => setWiggling(false)}
      >
        <div className="page-header__row">
          {Icon && <Icon key={key} aria-hidden="true" className="page-header__icon" />}
          <h1 className="page-header__title">{titleCase(title)}</h1>
        </div>
        {subtext && <p className="page-header__subtext">{subtext}</p>}
        {back && (
          <button type="button" className="page-header__back" onClick={() => { if (canGoBack()) void navigate(-1); else void navigate(home) }}>
            <ArrowLeft aria-hidden="true" />
            <span>Back</span>
          </button>
        )}
      </header>
    </div>
    <TipCard tipId={tipId} />
    </>
  )
}
