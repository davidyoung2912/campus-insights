import { LinkButton, Button } from '../ui/Button'
import { ArrowLeftRight, Pin, PinOff } from '../ui/icons'
import { MAX_PINNED } from './compareTray'
import { useCompareTray } from './useCompareTray'

/** Pin a property to compare; the tray follows you from page to page. */
export function PinButton({ propertyId }: { propertyId: string }) {
  const { pinned, toggle } = useCompareTray()
  const isPinned = pinned.includes(propertyId)
  return (
    <div className="work-actions">
      <Button icon={isPinned ? PinOff : Pin} variant="secondary" aria-pressed={isPinned} disabled={!isPinned && pinned.length >= MAX_PINNED} onClick={() => toggle(propertyId)}>
        {isPinned ? 'Unpin from compare' : 'Pin to compare'}
      </Button>
      {pinned.length > 0 && <LinkButton to="/me/compare" variant="secondary" icon={ArrowLeftRight}>Compare {pinned.length}</LinkButton>}
    </div>
  )
}
