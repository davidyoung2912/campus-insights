import { discardForecastVersion, publishForecastVersion, reviewForecastVersion } from '../../../shared/api/endpoints'
import { isApiError } from '../../../shared/api/errors'
import type { ForecastVersionData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useForecastMutation, useForecastVersions } from '../hooks/useForecast'
import { modelWord, statusWord, versionActions, waitingFor, type VersionAction } from '../logic/forecastModel'
import { ClipboardCheck, Upload, Trash2, type LucideIcon } from '../../../shared/ui/icons'
import { TableWrap } from '../../../shared/ui/TableWrap'

const actionIcon: Record<VersionAction, LucideIcon> = { review: ClipboardCheck, publish: Upload, discard: Trash2 }

const run: Record<VersionAction, (id: string) => Promise<unknown>> = { review: reviewForecastVersion, publish: publishForecastVersion, discard: discardForecastVersion }
const word: Record<VersionAction, string> = { review: 'Mark reviewed', publish: 'Publish', discard: 'Discard' }

/** Stored versions in the caller's scope. A published version is final; the buttons shown are the ones the signed-in person may use. */
export function VersionsSection() {
  const { user } = useWorkspace()
  const permissions = user?.permissions ?? []
  const list = useForecastVersions()
  const act = useForecastMutation(({ action, id }: { action: VersionAction; id: string }) => run[action](id))
  const items: ForecastVersionData[] = list.data?.data.items ?? []
  return (
    <section aria-labelledby="versions-heading" className="page__section">
      <h2 id="versions-heading">Forecast versions</h2>
      {act.isError && <Banner kind="danger" title={isApiError(act.error) && act.error.code === 'forbidden' ? 'You cannot do that to this version. An author cannot review or publish their own.' : 'That did not work. Try again.'} />}
      {list.isPending && <p>Loading…</p>}
      {list.isError && <p role="alert">Versions could not be loaded.</p>}
      {list.data && items.length === 0 && <p>No versions yet. Save a baseline as a draft to start one.</p>}
      {items.length > 0 && (
        <TableWrap>
          <table className="table">
            <caption className="visually-hidden">Forecast versions</caption>
            <thead><tr><th scope="col">Forecast</th><th scope="col">Version</th><th scope="col">Status</th><th scope="col">As of</th><th scope="col">Next</th></tr></thead>
            <tbody>
              {items.map((v) => {
                const actions = versionActions(v, permissions)
                const waiting = waitingFor(v, permissions)
                return (
                  <tr key={v.versionId}>
                    <th scope="row">{modelWord(v.modelCode)} <span className="muted">{v.subjectCode}</span></th>
                    <td>{v.versionNumber}{v.isAuthor ? ' (yours)' : ''}</td>
                    <td>{statusWord(v.statusCode)}</td>
                    <td>{v.asOfDate}</td>
                    <td>
                      {actions.map((a) => (
                        <Button icon={actionIcon[a]} key={a} variant={a === 'discard' ? 'tertiary' : 'secondary'} disabled={act.isPending} onClick={() => act.mutate({ action: a, id: v.versionId })}>{word[a]}</Button>
                      ))}
                      {actions.length === 0 && <span className="muted">{waiting ?? v.label}</span>}
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </TableWrap>
      )}
    </section>
  )
}
