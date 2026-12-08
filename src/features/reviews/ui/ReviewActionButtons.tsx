import type { ReviewAction } from '../../../shared/api/types'
import { Button } from '../../../shared/ui/Button'
import { Ban, PencilRuler, ThumbsUp } from '../../../shared/ui/icons'

/** The actions the server offers, as buttons. Nothing here decides who may do what. */
export function ReviewActionButtons({ actions, subject, onPick, busy }: { actions: readonly ReviewAction[]; subject?: string; onPick: (a: ReviewAction) => void; busy: boolean }) {
  return (
    <span className="review-actions">
      {actions.map((a) => (
        <Button key={a.actionCode} icon={a.actionCode.startsWith('approve') ? ThumbsUp : a.actionCode.startsWith('reject') || a.actionCode.startsWith('return') ? Ban : PencilRuler}
          variant="secondary" disabled={busy} aria-label={subject ? `${a.label}: ${subject}` : undefined} onClick={() => onPick(a)}>{a.label}</Button>
      ))}
    </span>
  )
}
