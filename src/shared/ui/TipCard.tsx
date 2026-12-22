import { useEffect, useState, useSyncExternalStore } from 'react'
import { useLocation } from 'react-router'
import { TIP_CATALOGUE } from '../tips/tipCatalogue'
import { LIVING_TIP_CATALOGUE, livingTipId } from '../tips/livingTips'
import { useProduct } from '../product/useProduct'
import { nextTip, tipIdForPath } from '../tips/tipRules'
import { dismissTip, loadTipProgress, subscribeTips } from '../tips/tips'
import { Button } from './Button'
import { Companion } from './Companion'
import { ThumbsUp } from './icons'

/** The constituent apps' tips are a separate download, fetched the first time a page asks for one. */
function useAppTips(tipId: string | undefined): readonly string[] | undefined {
  const [find, setFind] = useState<((id: string) => readonly string[] | undefined) | null>(null)
  useEffect(() => {
    if (!tipId) return
    let live = true
    void import('../tips/apps').then((m) => { if (live) setFind(() => m.appTips) }).catch(() => { /* offline before first load: no tip */ })
    return () => { live = false }
  }, [tipId])
  return tipId ? find?.(tipId) : undefined
}

/**
 * A one or two line tip under the page header, with a Got It! button. A page has several tips: Got It! remembers the dismissal on this device and shows the next one,
 * until none are left and the card is not drawn. "Reset tips" in Display settings brings them all back.
 */
export function TipCard({ tipId }: { tipId?: string }) {
  const { pathname } = useLocation()
  const progress = useSyncExternalStore(subscribeTips, loadTipProgress, loadTipProgress)
  const living = useProduct().id === 'living'
  // Living ids are namespaced in the shared progress record so a Living tip can never hide an Insights one.
  const base = tipId ?? (living ? livingTipId(pathname) : tipIdForPath(pathname))
  const suite = useAppTips(tipId)
  const id = base && living ? `living:${base}` : base
  const tip = base && id ? nextTip(tipId ? suite : (living ? LIVING_TIP_CATALOGUE : TIP_CATALOGUE)[base], progress, id) : null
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
