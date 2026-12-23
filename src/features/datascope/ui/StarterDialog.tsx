import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { ChevronRight, CircleHelp } from '../../../shared/ui/icons'
import { startersFor, type Starter } from '../logic/starters'
import type { Dataset } from '../logic/types'

/** Ready analyses to start from, for someone who does not yet know what to ask. */
export function StarterDialog({ datasets, open, onClose }: { datasets: readonly Dataset[]; open: (starter: Starter, address: string) => void; onClose: () => void }) {
  return (
    <Dialog title="Start from a question" subtext="Each opens an analysis you can change." icon={CircleHelp} onClose={onClose}>
      <ul className="ds-starters">
        {startersFor(datasets).map(({ starter, address }) => (
          <li key={starter.id}>
            <Button icon={ChevronRight} variant="secondary" block onClick={() => open(starter, address)}>{starter.question}</Button>
          </li>
        ))}
      </ul>
    </Dialog>
  )
}
