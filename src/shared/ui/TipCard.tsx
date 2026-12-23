import { useEffect, useSyncExternalStore } from 'react'
import { useLocation } from 'react-router'
import { useProduct } from '../product/useProduct'
import { nextTip } from '../tips/tipRules'
import { dismissTip, loadTipProgress, subscribeTips } from '../tips/tips'
import { loadedTips, loadTips, subscribeTipSources, type TipKind } from '../tips/tipSource'
import { Button } from './Button'
import { Companion } from './Companion'
import { ThumbsUp } from './icons'

/** One family's tip words, fetched the first time they are asked for; nothing until then. */
function useTipSource(kind: TipKind) {
  const source = useSyncExternalStore(subscribeTipSources, () => loadedTips(kind), () => loadedTips(kind))
  useEffect(() => {
    void loadTips(kind).catch(() => { /* offline before first load: no tip */ })
  }, [kind])
  return source
}

/**
 * A one or two line tip under the page header, with a Got It! button. A page has several tips: Got It! remembers the dismissal on this device and shows the next one,
 * until none are left and the card is not drawn. "Reset tips" in Display settings brings them all back.
 */
export function TipCard({ tipId }: { tipId?: string }) {
  const { pathname } = useLocation()
  const progress = useSyncExternalStore(subscribeTips, loadTipProgress, loadTipProgress)
  const living = useProduct().id === 'living'
  const source = useTipSource(tipId ? 'apps' : living ? 'living' : 'insights')
  // Living ids are namespaced in the shared progress record so a Living tip can never hide an Insights one.
  const base = tipId ?? source?.idFor(pathname) ?? null
  const id = base && living ? `living:${base}` : base
  const tip = base && id ? nextTip(source?.find(base), progress, id) : null
  if (!id || !tip) return null
  return (
    <div className="page page--tip no-print">
      <aside className="tip" aria-label="Tip">
        <Companion pose="thumbs-up" size={56} className="tip__icon" />
        <p className="tip__text">
          {tip.text}
          {tip.total > 1 && <small className="tip__count"> Tip {tip.n} of {tip.total}</small>}
        </p>
        <Button icon={ThumbsUp} variant="secondary" className="tip__got" onClick={() => dismissTip(id, tip.total)}>Got It!</Button>
      </aside>
    </div>
  )
}
