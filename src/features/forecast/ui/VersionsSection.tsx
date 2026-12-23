import { discardForecastVersion, publishForecastVersion, reviewForecastVersion } from '../../../shared/api/endpoints'
import { isApiError } from '../../../shared/api/errors'
import type { ForecastVersionData } from '../../../shared/api/types'
import { SeasonMark } from '../../../shared/demo/SeasonNote'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useForecastMutation, useForecastVersions } from '../hooks/useForecast'
import { modelWord, statusWord, versionActions, waitingFor, type VersionAction } from '../logic/forecastModel'
import { ClipboardCheck, Upload, Trash2, type LucideIcon } from '../../../shared/ui/icons'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'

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
      <h3 id="versions-heading">Forecast versions</h3>
      {act.isError && <Banner kind="danger" title={isApiError(act.error) && act.error.code === 'forbidden' ? 'You cannot do that to this version. An author cannot review or publish their own.' : 'That did not work. Try again.'} />}
      {list.isPending && <p>Loading…</p>}
      {list.isError && <p role="alert">Versions could not be loaded.</p>}
      {list.data && items.length === 0 && <p>No versions yet. Save a baseline as a draft to start one.</p>}
      {items.length > 0 && (
        <ManagedTable
          tableId="forecast-versions"
          exportSpec={{ page: 'forecast', widget: 'versions' }}
          title="Stored versions"
          columns={[
            { key: 'forecast', label: 'Forecast', dataType: 'TEXT' },
            { key: 'version', label: 'Version', dataType: 'NUMBER' },
            { key: 'status', label: 'Status', dataType: 'STATUS' },
            { key: 'asOf', label: 'As of', dataType: 'DATE' },
          ]}
          rows={items.map((v) => ({ id: v.versionId, forecast: `${modelWord(v.modelCode)} ${v.subjectCode}`, subject: v.subjectCode, model: modelWord(v.modelCode), version: v.versionNumber, yours: v.isAuthor, status: statusWord(v.statusCode), asOf: v.asOfDate, madeAt: v.createdAtUtc }))}
          rowKey={(r) => String(r.id)}
          renderCell={(c, r) => (c.key === 'forecast' ? <>{String(r.model)} <span className="muted">{String(r.subject)}</span></> : c.key === 'status' ? <>{String(r.status)} <SeasonMark at={String(r.madeAt)} /></> : c.key === 'version' ? <>{String(r.version)}{r.yours ? ' (yours)' : ''}</> : undefined)}
          rowActions={{
            label: 'Next',
            render: (r) => {
              const v = items.find((x) => x.versionId === r.id)
              if (!v) return null
              const actions = versionActions(v, permissions)
              return actions.length > 0
                ? <>{actions.map((a) => <Button icon={actionIcon[a]} key={a} variant={a === 'discard' ? 'tertiary' : 'secondary'} disabled={act.isPending} onClick={() => act.mutate({ action: a, id: v.versionId })}>{word[a]}</Button>)}</>
                : <span className="muted">{waitingFor(v, permissions) ?? v.label}</span>
            },
          }}
        />
      )}
    </section>
  )
}
