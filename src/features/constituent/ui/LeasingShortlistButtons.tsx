import { Button } from '../../../shared/ui/Button'
import { Pin, PinOff } from '../../../shared/ui/icons'
import { hasPlace, MAX_PLACES, togglePlace } from '../domain/leasingShortlist'
import { useShortlist } from '../hooks/useShortlist'

/** Keep a place on this device without leaving any details (LSG9). */
export function DeviceSaveButton({ propertyId, name }: { propertyId: string; name: string }) {
  const [list, change] = useShortlist()
  const kept = hasPlace(list, propertyId)
  return (
    <p>
      <Button icon={kept ? PinOff : Pin} variant="secondary" disabled={!kept && list.places.length >= MAX_PLACES} onClick={() => change((s) => togglePlace(s, propertyId, name))}>
        {kept ? 'Remove from shortlist' : 'Add to shortlist'}
      </Button>
    </p>
  )
}
