import type { ReactNode } from 'react'
import { Banner } from '../../ui/Banner'
import { Button } from '../../ui/Button'
import { Skeleton } from '../../ui/Skeleton'
import { RefreshCw } from '../../ui/icons'
import { formatAge } from '../logic/format'
import { copyFor, showsData, type WidgetState } from '../logic/widgetState'

interface FrameProps {
  state: WidgetState
  /** The failure code for the error state (an `ApiErrorCode`). */
  errorCode?: string
  /** Reference code to quote to support, from the failed call. */
  reference?: string
  /** Warnings from `meta.warnings`, listed under the Stale and Partial notices. */
  warnings?: readonly string[]
  asOfUtc?: string
  now: number
  /** Skeleton height while loading, so the layout does not jump. */
  skeletonHeight?: string
  onRetry?: () => void
  /** Re-reads this page from the server. Offered on the Stale and Partial notices: it fetches the latest the server holds, it cannot make the data newer than that. */
  onReload?: () => void
  reloading?: boolean
  children: ReactNode
}

/**
 * Wraps a widget in the shared state contract (API guide 5.7). Loading shows a skeleton the size of the widget; Empty, Error and Unauthorized
 * replace the content with a plain message; Stale, Partial and Illustrative keep the values and put a notice above them.
 */
export function WidgetFrame({ state, errorCode, reference, warnings = [], asOfUtc, now, skeletonHeight = '8rem', onRetry, onReload, reloading, children }: FrameProps) {
  if (state === 'loading') {
    return (
      <div className="widget" role="status" aria-live="polite" aria-busy="true">
        <span className="visually-hidden">Loading</span>
        <Skeleton height={skeletonHeight} />
      </div>
    )
  }
  const copy = copyFor(state, errorCode)
  if (copy) {
    return (
      <div className="widget">
        <Banner
          kind={state === 'error' ? 'danger' : state === 'unauthorized' ? 'warning' : 'info'}
          title={copy.title}
          action={copy.retry && onRetry ? <Button variant="secondary" icon={RefreshCw} onClick={onRetry}>Try again</Button> : undefined}
        >
          {copy.body}
          {reference && <p className="error-reference">Reference {reference}</p>}
        </Banner>
      </div>
    )
  }
  const reload = onReload ? <Button variant="secondary" icon={RefreshCw} disabled={reloading} onClick={onReload}>{reloading ? 'Reloading…' : 'Reload'}</Button> : undefined
  return (
    <div className="widget">
      {state === 'stale' && (
        <Banner kind="warning" title="This is older than expected" action={reload}>
          {asOfUtc ? `Last refreshed ${formatAge(asOfUtc, now)}. ` : ''}Check the as-of time before relying on it.
          <Warnings items={warnings} />
        </Banner>
      )}
      {state === 'partial' && (
        <Banner kind="warning" title="Some data is missing" action={reload}>
          Totals may be low and some comparisons are switched off.
          <Warnings items={warnings} />
        </Banner>
      )}
      {state === 'illustrative' && <Banner kind="info" title="Illustrative demo data">Every figure is synthetic and does not describe a real company.</Banner>}
      {showsData(state) && children}
    </div>
  )
}

function Warnings({ items }: { items: readonly string[] }) {
  return items.length ? <ul>{items.map((w) => <li key={w}>{w}</li>)}</ul> : null
}
