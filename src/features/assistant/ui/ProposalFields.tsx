import { useQuery } from '@tanstack/react-query'
import { useId } from 'react'
import { getDevelopmentComparison, listExceptions, listPartnerships, listProjectGates } from '../../../shared/api/endpoints'
import type { ExceptionSummary, WinstonProposalParams } from '../../../shared/api/types'
import { MAX_BULK, type ProposalKind } from '../../../shared/winston/proposals'

/** What the person chose in a bulk step: each ticked exception with the title its action will have. */
export type BulkChoice = ReadonlyMap<string, { exception: ExceptionSummary; title: string }>

type Props = {
  kind: ProposalKind
  params: WinstonProposalParams
  set: (patch: WinstonProposalParams) => void
  bulk: BulkChoice
  setBulk: (next: BulkChoice) => void
  filters: Record<string, string>
}

const number = (text: string): number | undefined => (text.trim() === '' || Number.isNaN(Number(text)) ? undefined : Number(text))

/** The fields of the later steps. Every list is read with the person's own access, so nothing is offered that they could not pick on the page itself. */
export function ProposalFields({ kind, params, set, bulk, setBulk, filters }: Props) {
  const id = useId()
  const fresh = { staleTime: 0, gcTime: 0 }
  const agreements = useQuery({ queryKey: ['winston', 'agreements'], queryFn: ({ signal }) => listPartnerships(signal), enabled: kind === 'PARTNER_ISSUE', ...fresh })
  const projects = useQuery({ queryKey: ['winston', 'projects', filters], queryFn: ({ signal }) => getDevelopmentComparison(filters, signal), enabled: kind === 'GATE_EVIDENCE', ...fresh })
  const gates = useQuery({ queryKey: ['winston', 'gates', params.projectId], queryFn: ({ signal }) => listProjectGates(params.projectId!, signal), enabled: kind === 'GATE_EVIDENCE' && !!params.projectId, ...fresh })
  const exceptions = useQuery({ queryKey: ['winston', 'open-exceptions'], queryFn: ({ signal }) => listExceptions({ status: 'OPEN', pageSize: MAX_BULK }, signal), enabled: kind === 'BULK_ACTIONS', ...fresh })
  const waiting = gates.data?.data.gates.filter((g) => g.statusCode === 'PENDING' && g.gateId) ?? []
  const failed = agreements.isError || projects.isError || gates.isError || exceptions.isError

  const choose = (next: Map<string, { exception: ExceptionSummary; title: string }>) => { setBulk(next); set({ exceptionIds: [...next.keys()] }) }
  const select = (label: string, key: string, value: string, onChange: (v: string) => void, options: readonly (readonly [string, string])[]) => (
    <div className="field">
      <div className="field__top"><label htmlFor={`${id}-${key}`}>{label}</label></div>
      <select id={`${id}-${key}`} className="field__input" value={value} onChange={(e) => onChange(e.target.value)}>
        <option value="">Choose</option>
        {options.map(([v, text]) => <option key={v} value={v}>{text}</option>)}
      </select>
    </div>
  )
  const input = (label: string, key: string, value: string | number | undefined, onChange: (v: string) => void, type = 'text') => (
    <div className="field">
      <div className="field__top"><label htmlFor={`${id}-${key}`}>{label}</label></div>
      <input id={`${id}-${key}`} className="field__input" type={type} value={value ?? ''} onChange={(e) => onChange(e.target.value)} />
    </div>
  )

  return (
    <>
      {kind === 'SAVE_SCENARIO' && (
        <>
          {input('Pace shift (points)', 'shift', params.paceShiftPoints, (v) => set({ paceShiftPoints: number(v) }), 'number')}
          {input('Rent change (%)', 'rent', params.rentChangePercent, (v) => set({ rentChangePercent: number(v) }), 'number')}
          {input('Beds offline', 'beds', params.offlineBeds, (v) => set({ offlineBeds: number(v) }), 'number')}
        </>
      )}
      {kind === 'PARTNER_ISSUE' && (
        <>
          {select('Agreement', 'agreement', params.agreementId ?? '', (v) => set({ agreementId: v || undefined }), (agreements.data?.data.agreements ?? []).map((a) => [a.agreementId, `${a.agreementCode}, ${a.universityName}`]))}
          {select('Severity', 'severity', params.severityCode ?? '', (v) => set({ severityCode: v }), [['LOW', 'Low'], ['MEDIUM', 'Medium'], ['HIGH', 'High']])}
        </>
      )}
      {kind === 'GATE_EVIDENCE' && (
        <>
          {select('Project', 'project', params.projectId ?? '', (v) => set({ projectId: v || undefined, gateId: undefined }), (projects.data?.data.rows ?? []).map((r) => [r.projectId, `${r.projectCode}, ${r.projectName}`]))}
          {waiting.length > 0 && select('Gate waiting for a decision', 'gate', params.gateId ?? '', (v) => set({ gateId: v || undefined }), waiting.map((g) => [g.gateId!, g.gateName]))}
          {params.projectId && gates.data && waiting.length === 0 && <p>This project has no gate waiting for a decision.</p>}
          {input('Document reference code', 'reference', params.referenceCode, (v) => set({ referenceCode: v }))}
        </>
      )}
      {kind === 'BULK_ACTIONS' && (
        <fieldset className="field">
          <legend>Open exceptions (up to {MAX_BULK})</legend>
          {exceptions.data && exceptions.data.data.items.length === 0 && <p>You have no open exceptions.</p>}
          <ul className="plain-list">
            {exceptions.data?.data.items.map((e) => {
              const chosen = bulk.get(e.exceptionId)
              return (
                <li key={e.exceptionId}>
                  <label>
                    <input type="checkbox" checked={!!chosen} onChange={(ev) => {
                      const next = new Map(bulk)
                      if (ev.target.checked) next.set(e.exceptionId, { exception: e, title: e.title })
                      else next.delete(e.exceptionId)
                      choose(next)
                    }} />{' '}
                    {e.title}{e.propertyName && <span className="muted"> {e.propertyName}</span>}
                  </label>
                  {chosen && <input className="field__input" aria-label={`Action title for ${e.title}`} maxLength={200} value={chosen.title} onChange={(ev) => choose(new Map(bulk).set(e.exceptionId, { exception: e, title: ev.target.value }))} />}
                </li>
              )
            })}
          </ul>
        </fieldset>
      )}
      {failed && <p role="alert">The list could not be loaded. Try again.</p>}
    </>
  )
}
