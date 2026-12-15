import { useLocation } from 'react-router'
import oneLogo from '../../assets/logos/campus-one-small.webp'
import { isSuitePath } from '../product/product'
import { useProduct } from '../product/useProduct'
import { Companion } from './Companion'
import { Mascot } from './Mascot'
import { WaitBars } from './WaitBars'

/** A grey placeholder block while content loads. Hidden from screen readers; the region around it announces loading. */
export function Skeleton({ height = '1rem', width = '100%' }: { height?: string; width?: string }) {
  return <div className="skeleton" aria-hidden="true" style={{ height, width }} />
}

/**
 * A page-sized loading state: the product's companion (the owl, or Hudson in Campus Living), what is loading and the sign-in wave of bars, over a few skeleton lines. The visible words are hidden from screen readers
 * (the status line says it once), and it stays up for at least the minimum loading time (useMinimumDuration) so a fast load never flashes it.
 */
export function PageLoading({ label = 'Loading' }: { label?: string }) {
  const living = useProduct().id === 'living'
  const suite = isSuitePath(useLocation().pathname)
  return (
    <div className="page" role="status" aria-live="polite">
      <span className="visually-hidden">{label}</span>
      <div className="loading-card" aria-hidden="true">
        {suite ? <img src={oneLogo} alt="" width={96} height={96} className="loading-card__art" /> : living ? <Companion pose="thinking" size={96} className="loading-card__art" /> : <Mascot pose="analyzing" size={96} className="loading-card__art" />}
        <div className="loading-card__text">
          <p className="loading-card__title">{label}…</p>
          <WaitBars small />
        </div>
      </div>
      <Skeleton height="1.25rem" width="60%" />
      <Skeleton height="1.25rem" width="80%" />
    </div>
  )
}
