import type { DataScopeSaved } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { Save, X } from '../../../shared/ui/icons'
import { updateRequest } from '../logic/saved'
import { useSaved } from './useSaved'

/** Confirms that the arrangement on screen is to replace the one kept, and says who else that changes it for. */
export function UpdateSavedDialog({ existing, address, updated, onClose }: { existing: DataScopeSaved; address: string; updated: () => void; onClose: () => void }) {
  const { change } = useSaved()
  const others = existing.visibility !== 'PERSONAL'
  return (
    <Dialog title="Update saved" subtext={`Replace what is kept as "${existing.name}" with the arrangement on screen.`} icon={Save} onClose={onClose}>
      {others && <p>{existing.visibility === 'STARTER' ? 'This is a starter: it changes for everyone who opens it.' : existing.visibility === 'TEAM' ? 'This is shared with a team: it changes for everyone in it.' : 'This is shared: it changes for everyone with the link.'}</p>}
      {change.error && <Banner kind="danger" title="It was not updated"><p>{saveProblem(change.error)}</p></Banner>}
      <div className="work-actions">
        <Button icon={Save} disabled={change.isPending} onClick={() => change.mutate({ id: existing.analysisId, request: updateRequest(existing, address) }, { onSuccess: () => { updated(); onClose() } })}>Yes, update it</Button>
        <Button icon={X} variant="secondary" onClick={onClose}>Cancel</Button>
      </div>
    </Dialog>
  )
}
