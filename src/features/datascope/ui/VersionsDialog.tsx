import { useQuery } from '@tanstack/react-query'
import { getDataScopeVersions } from '../../../shared/api/dataScopeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { DataScopeSaved } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Dialog } from '../../../shared/ui/Dialog'
import { History, RotateCcw, X } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { describeAddress, openAddress, requestOf } from '../logic/saved'
import type { Dataset } from '../logic/types'
import { useSaved } from './useSaved'

/** The arrangements a saved item held before. Restoring one keeps the current one in this list, so it can be undone. */
export function VersionsDialog({ existing, datasets, restored, onClose }: { existing: DataScopeSaved; datasets: Dataset[]; restored: (address: string) => void; onClose: () => void }) {
  const { owner } = useWorkspace()
  const { change } = useSaved()
  const query = useQuery({ queryKey: queryKeys.team(owner, 'datascope-opened', existing.analysisId, 'versions'), queryFn: ({ signal }) => getDataScopeVersions(existing.analysisId, signal) })
  const versions = query.data?.data.versions ?? []
  const others = existing.visibility !== 'PERSONAL'
  return (
    <Dialog title="History" subtext={`Earlier arrangements of "${existing.name}".${others ? ' Restoring changes it for everyone who can open it.' : ''}`} icon={History} onClose={onClose}>
      {query.isPending && <Skeleton height="6rem" />}
      {query.isError && <Banner kind="danger" title="The history cannot be shown"><p>{saveProblem(query.error)}</p></Banner>}
      {query.isSuccess && versions.length === 0 && <p>No earlier arrangements. One is kept each time the arrangement is changed.</p>}
      <ul className="plain ds-trail">
        {versions.map((v) => (
          <li key={v.versionNumber}>
            <span>Version {v.versionNumber}: {existing.kind === 'STORY' ? v.steps.map((s) => s.caption).join(', ') : describeAddress(v.address ?? '', datasets)}</span>
            <span className="muted">Replaced {formatDate(v.replacedAtUtc.slice(0, 10))}</span>
            <Button icon={RotateCcw} variant="secondary" disabled={change.isPending} aria-label={`Restore version ${v.versionNumber}`}
              onClick={() => change.mutate({ id: existing.analysisId, request: requestOf(existing, v) }, {
                onSuccess: () => { restored(openAddress({ analysisId: existing.analysisId, address: v.address, steps: v.steps })); onClose() },
              })}>Restore</Button>
          </li>
        ))}
      </ul>
      {change.error && <Banner kind="danger" title="It was not restored"><p>{saveProblem(change.error)}</p></Banner>}
      <div className="work-actions"><Button icon={X} variant="secondary" onClick={onClose}>Close</Button></div>
    </Dialog>
  )
}
