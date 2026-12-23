import { useQuery } from '@tanstack/react-query'
import { useState } from 'react'
import { getFieldChecks, recordFieldCheck } from '../../../shared/api/fieldEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { FieldCheckData, FieldCheckRequest } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { FieldCheckForm } from '../../../shared/ui/FieldCheckForm'
import { SelectField } from '../../../shared/ui/Field'
import { ClipboardCheck, ListPlus } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { formatDate } from '../../../shared/widgets/logic/format'
import { useWorkMutation } from '../hooks/useWork'
import { problemText } from '../logic/problemText'
import { NewActionDialog } from './NewActionDialog'
import { QueryGate } from './WorkParts'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { fieldCalendar, fieldTiles } from '../logic/pictures'

/** Field mode: record a move-in, move-out, inspection, pest or water check of a unit on a phone, and see the recent ones. Online only. */
export default function FieldScreen() {
  const { owner, filters, selection } = useWorkspace()
  const [propertyId, setPropertyId] = useState(selection?.propertyId ?? '')
  const [unit, setUnit] = useState('')
  const [raise, setRaise] = useState<FieldCheckData | null>(null)
  const onAsk = useAskAboutMark('Field checks')
  const query = useQuery({ queryKey: queryKeys.work(owner, 'field-checks', { propertyId }), queryFn: ({ signal }) => getFieldChecks(propertyId || undefined, signal) })
  const save = useWorkMutation((body: FieldCheckRequest) => recordFieldCheck(body))
  const data = query.data?.data
  const properties = filters?.properties ?? []
  return (
    <>
      <PageHeader title="Field checks" subtext="Condition by unit, as codes. No photos." back icon={ClipboardCheck} />
      <div className="page">
        <SelectField label="Property" value={propertyId} emptyLabel="Choose a property" options={properties.map((p) => ({ value: p.propertyId, label: p.propertyName }))} onChange={(v) => { setPropertyId(v); setUnit('') }} />
        <QueryGate query={query} label="the field checks" />
          {data && (
            <>
              {data.canRecord && propertyId && (
                <Card>
                  <SelectField label="Unit" value={unit} emptyLabel="Choose a unit" options={data.units.map((u) => ({ value: u, label: u }))} onChange={setUnit} />
                  <FieldCheckForm kinds={data.kinds} busy={save.isPending} disabled={!unit} onSave={(check, done) => save.mutate({ propertyId, unitCode: unit, ...check }, { onSuccess: () => { done(); setUnit('') } })} />
                  {save.isError && <Banner kind="danger" title="The check was not saved"><p>{problemText(save.error, 'saving the check')}</p></Banner>}
                  {save.isSuccess && <p role="status">Saved.</p>}
                </Card>
              )}
              <Picture id="field-calendar" data={fieldCalendar(data.recent)} onAsk={onAsk} />
              <Picture id="field-units" data={fieldTiles(data.recent)} onAsk={onAsk} />
              <section className="item-list">
                <h2 className="chart__title">Recent checks</h2>
                {data.recent.length === 0 ? <p className="muted">None yet.</p> : (
                  <ul>
                    {data.recent.map((c) => (
                      <li key={c.checkId} id={`field-${c.checkId}`} className="item-row">
                        <div>
                          <strong>{c.propertyName} {c.unitCode}: {c.kindLabel}</strong>
                          <p className="muted">{formatDate(c.checkedOn)} by {c.byName}. {c.findings.length ? c.findings.join('; ') : 'Nothing needs attention.'}</p>
                        </div>
                        {data.canRecord && c.findings.length > 0 && <Button icon={ListPlus} variant="secondary" onClick={() => setRaise(c)}>Raise an action</Button>}
                      </li>
                    ))}
                  </ul>
                )}
              </section>
            </>
          )}
        {raise && <NewActionDialog draftTitle={`${raise.kindLabel} follow-up: ${raise.propertyName} ${raise.unitCode}`} draftDetails={raise.findings.join('; ')} onClose={() => setRaise(null)} onCreated={() => setRaise(null)} />}
      </div>
    </>
  )
}
