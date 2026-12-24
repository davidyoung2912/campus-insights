import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { FolderOpen } from '../../../shared/ui/icons'
import { openAddress, visibilityText } from '../logic/saved'
import { useSaved } from './useSaved'

/** The person's own saved analyses and stories, and the starters others have published. */
export function SavedDialog({ open, onClose }: { open: (address: string) => void; onClose: () => void }) {
  const { analyses, list } = useSaved()
  return (
    <Dialog title="Saved" subtext="Yours, those shared with your team, and starters published for everyone." icon={FolderOpen} onClose={onClose}>
      {list.isSuccess && analyses.length === 0 && <p>Nothing saved yet. Arrange an answer, then choose Save.</p>}
      <ul className="plain ds-trail">
        {analyses.map((s) => (
          <li key={s.analysisId}>
            <button type="button" className="chip" onClick={() => open(openAddress(s))}>
              <FolderOpen aria-hidden="true" focusable="false" className="btn__icon" />{s.name}
            </button>
            <span className="muted">{s.kind === 'STORY' ? 'Story' : 'Analysis'}, {s.mine ? visibilityText(s).toLowerCase() : `by ${s.ownerName}`}</span>
            {s.description && <span>{s.description}</span>}
          </li>
        ))}
      </ul>
      <div className="work-actions"><Button icon={FolderOpen} variant="secondary" onClick={onClose}>Close</Button></div>
    </Dialog>
  )
}
