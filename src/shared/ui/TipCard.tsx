import { useSyncExternalStore } from 'react'
import { useLocation } from 'react-router'
import { TIP_CATALOGUE } from '../tips/tipCatalogue'
import { nextTip, tipIdForPath } from '../tips/tipRules'
import { dismissTip, loadTipProgress, subscribeTips } from '../tips/tips'
import { Button } from './Button'
import { Mascot } from './Mascot'
import { ThumbsUp } from './icons'

/**
 * A one or two line tip under the page header, with a Got It! button. A page has several tips: Got It! remembers the dismissal on this device and shows the next one,
 * until none are left and the card is not drawn. "Reset tips" in Display settings brings them all back.
 */
export function TipCard() {
  const { pathname } = useLocation()
  const progress = useSyncExternalStore(subscribeTips, loadTipProgress, loadTipProgress)
  const id = tipIdForPath(pathname)
  const tip = id ? nextTip(TIP_CATALOGUE[id], progress, id) : null
  if (!id || !tip) return null
  return (
    <div className="page page--tip no-print">
      <aside className="tip" aria-label="Tip">
        <Mascot pose="thumbs-up" size={56} className="tip__icon" />
        <p className="tip__text">
          {tip.text}
          {tip.total > 1 && <small className="tip__count"> Tip {tip.n} of {tip.total}</small>}
        </p>
        <Button icon={ThumbsUp} variant="secondary" className="tip__got" onClick={() => dismissTip(id)}>Got It!</Button>
      </aside>
    </div>
  )
}
