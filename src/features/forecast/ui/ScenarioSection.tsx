import { useState } from 'react'
import { useLocation } from 'react-router'
import { createScenario, deleteScenario, evaluateScenario, getScenario } from '../../../shared/api/endpoints'
import { isApiError } from '../../../shared/api/errors'
import type { ScenarioData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field } from '../../../shared/ui/Field'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { useForecastMutation, useScenarios } from '../hooks/useForecast'
import { formatDelta, formatLineValue, formProblems, handedForm, hasProblems, toRequest, type ScenarioForm } from '../logic/scenarioModel'
import { Calculator, Save, FolderOpen, Trash2 } from '../../../shared/ui/icons'
import { TableWrap } from '../../../shared/ui/TableWrap'

const message = (e: unknown): string =>
  isApiError(e) ? (e.code === 'conflict' ? 'There is no leasing pace baseline for this scope, or you already hold the maximum number of scenarios.' : e.code === 'invalid' ? 'Those values are not allowed.' : e.code === 'forbidden' ? 'Your role cannot do that.' : 'That did not work. Try again.') : 'That did not work. Try again.'

/** The what-if workbench: change the pace, the rent or the offline beds on the leasing pace baseline. Every result says HYPOTHETICAL beside the figures. */
export function ScenarioSection() {
  const { user, selection } = useWorkspace()
  const allowed = (user?.permissions ?? []).includes('FORECAST.MANAGE') && (user?.permissions ?? []).includes('LEASING.READ')
  const scope = selection ? dashboardQuery(selection) : {}
  const location = useLocation()
  const [form, setForm] = useState<ScenarioForm>(() => handedForm(location.state))
  const [shown, setShown] = useState<ScenarioData | null>(null)
  const [failed, setFailed] = useState<string | null>(null)
  const [tried, setTried] = useState<'evaluate' | 'save' | null>(null)
  const list = useScenarios()
  const evaluate = useForecastMutation((f: ScenarioForm) => evaluateScenario({ ...toRequest(f, false), ...scopeFilters(scope) }))
  const save = useForecastMutation((f: ScenarioForm) => createScenario({ ...toRequest(f, true), ...scopeFilters(scope) }))
  const open = useForecastMutation((id: string) => getScenario(id))
  const remove = useForecastMutation((id: string) => deleteScenario(id))
  if (!allowed) return null
  const problems = formProblems(form, tried === 'save')
  const set = (k: keyof ScenarioForm) => (e: React.ChangeEvent<HTMLInputElement>) => setForm({ ...form, [k]: e.target.value })
  const run = (kind: 'evaluate' | 'save') => {
    setTried(kind)
    setFailed(null)
    if (hasProblems(formProblems(form, kind === 'save'))) return
    const m = kind === 'evaluate' ? evaluate : save
    m.mutate(form, { onSuccess: (r) => setShown(r.data), onError: (e) => setFailed(message(e)) })
  }
  const result = shown?.result
  return (
    <section aria-labelledby="scenario-heading" className="page__section">
      <h2 id="scenario-heading">Scenario workbench</h2>
      <Banner kind="warning" title="Hypothetical">What-ifs on the leasing pace baseline. They are not forecasts and are never published.</Banner>
      <Card>
        <form className="form-flow" onSubmit={(e) => { e.preventDefault(); run('evaluate') }} noValidate>
          <Field label="Pace shift (points of target)" hint="Positive leases more beds by term start." type="number" inputMode="decimal" value={form.paceShift} onChange={set('paceShift')} error={tried ? problems.paceShift : undefined} />
          <Field label="Rent change (%)" hint="Use a negative number for a reduction." type="number" inputMode="decimal" value={form.rentChange} onChange={set('rentChange')} error={tried ? problems.rentChange : undefined} />
          <Field label="Beds taken offline" hint="Beds that cannot be leased, for example during works." type="number" inputMode="numeric" value={form.offlineBeds} onChange={set('offlineBeds')} error={tried ? problems.offlineBeds : undefined} />
          <Field label="Name (to save it)" hint="Only the inputs are saved; the result is worked out again when you open it." value={form.name} onChange={set('name')} maxLength={120} error={tried === 'save' ? problems.name : undefined} />
          <Button icon={Calculator} type="submit" disabled={evaluate.isPending}>Work it out</Button>
          <Button icon={Save} variant="secondary" disabled={save.isPending} onClick={() => run('save')}>Save scenario</Button>
        </form>
        {failed && <Banner kind="danger" title={failed} />}
      </Card>
      {result && (
        <Card labelledBy="scenario-result-heading">
          <h3 id="scenario-result-heading">{shown?.name ?? 'Result'} <span className="badge badge--watch">{result.label}</span></h3>
          <p className="muted">{result.academicYearCode ? `Term ${result.academicYearCode}. ` : ''}{result.basis}</p>
          <TableWrap>
            <table className="table">
              <caption className="visually-hidden">Scenario against the baseline</caption>
              <thead><tr><th scope="col">Measure</th><th scope="col" className="num">Baseline</th><th scope="col" className="num">Scenario</th><th scope="col" className="num">Change</th></tr></thead>
              <tbody>
                {result.lines.map((l) => (
                  <tr key={l.key}>
                    <th scope="row">{l.label}</th>
                    <td className="num">{formatLineValue(l.unit, l.base, result.currencyCode)}</td>
                    <td className="num">{formatLineValue(l.unit, l.scenario, result.currencyCode)}</td>
                    <td className="num">{formatDelta(l, result.currencyCode)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </TableWrap>
        </Card>
      )}
      <h3>Your saved scenarios</h3>
      {list.isError && <p role="alert">Saved scenarios could not be loaded.</p>}
      {list.data && list.data.data.items.length === 0 && <p>None saved yet.</p>}
      <ul className="plain-list">
        {(list.data?.data.items ?? []).map((s) => (
          <li key={s.scenarioId}>
            <strong>{s.name}</strong>{' '}
            <Button icon={FolderOpen} variant="tertiary" onClick={() => open.mutate(s.scenarioId, { onSuccess: (r) => setShown(r.data), onError: (e) => setFailed(message(e)) })}>Open</Button>
            <Button icon={Trash2} variant="tertiary" onClick={() => remove.mutate(s.scenarioId)}>Delete</Button>
          </li>
        ))}
      </ul>
    </section>
  )
}

const scopeFilters = (q: Record<string, string>) => ({ regionId: q.regionId, marketId: q.marketId, campusId: q.campusId, propertyId: q.propertyId })
