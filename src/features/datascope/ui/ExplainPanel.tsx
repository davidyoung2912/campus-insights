import { useState } from 'react'
import { keepPreviousData, useQuery } from '@tanstack/react-query'
import { explainDataScope } from '../../../shared/api/dataScopeEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { DataScopeLimits } from '../../../shared/api/types'
import { saveProblem } from '../../../shared/property/saveProblem'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { SelectField } from '../../../shared/ui/Field'
import { ChevronRight, Lightbulb } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { formatValue, formatVariance } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { explainSpec, stepInFrom } from '../logic/explain'
import { COMPARE_LABELS, compareChoices, type Analysis } from '../logic/spec'
import type { Dataset } from '../logic/types'
import { Panel } from './Panel'

interface ExplainProps { d: Dataset; a: Analysis; limits: DataScopeLimits; change: (next: Analysis) => void; onClose: () => void }

/** "Explain this number": the cuts of the data a change is concentrated in, the most telling first. It says where, never why. */
export function ExplainPanel({ d, a, limits, change, onClose }: ExplainProps) {
  const { owner } = useWorkspace()
  const figures = d.measures.filter((m) => m.comparable)
  const [measure, setMeasure] = useState(() => a.measures.find((c) => figures.some((m) => m.code === c)) ?? figures[0]?.code ?? '')
  const choices = compareChoices(d, { ...a, measures: [measure] })
  const [chosen, setChosen] = useState(a.compare ?? '')
  const compare = choices.includes(chosen) ? chosen : choices[0] ?? ''
  const spec = explainSpec({ ...a, measures: [measure] }, compare)
  const query = useQuery({
    queryKey: queryKeys.team(owner, 'datascope-explain', JSON.stringify(spec), measure),
    queryFn: ({ signal }) => explainDataScope({ spec, measure }, signal),
    enabled: measure !== '' && compare !== '',
    placeholderData: keepPreviousData,
  })
  const data = query.data?.data
  const unit = data?.measure.unit ?? 'COUNT'
  const against = COMPARE_LABELS[data?.compare ?? compare] ?? ''

  return (
    <Panel title="Explain this number" subtext="Where the change is concentrated. It does not say what caused it." icon={Lightbulb} onClose={onClose}>
      {figures.length === 0 || compare === ''
        ? <p>There is nothing to compare these figures with. Choose other figures.</p>
        : (
          <div className="form-flow">
            <SelectField label="Figure" value={measure} options={figures.map((m) => ({ value: m.code, label: m.label }))} onChange={setMeasure} />
            <SelectField label="Against" value={compare} options={choices.map((c) => ({ value: c, label: COMPARE_LABELS[c] ?? c }))} onChange={setChosen} />
          </div>
        )}
      <p className="muted" role="status">{query.isFetching ? 'Trying each way of cutting it.' : data ? `${data.cutsTried} ways tried.` : ''}</p>
      {query.isError && <Banner kind="danger" title="It could not be explained"><p>{saveProblem(query.error)}</p></Banner>}
      {query.isPending && query.isFetching && <Skeleton height="8rem" />}
      {data && (
        <>
          <p><strong>{data.measure.label}: {formatValue(data.total.value, unit)}</strong>{data.total.compare === null || data.total.compare === undefined
            ? `. There is no ${against.toLowerCase()} for this period.`
            : `, ${against.toLowerCase()} ${formatValue(data.total.compare, unit)}, change ${formatVariance(data.total.change, undefined, unit)}.`}</p>
          {data.compareNote && <p className="muted">{data.compareNote}</p>}
          {data.total.change !== null && data.total.change !== undefined && data.cuts.length === 0 && <p>The change is spread evenly: no one field holds much more of it than the rest.</p>}
          {data.cuts.map((cut, i) => {
            const most = Math.max(...cut.members.map((m) => Math.abs(m.change)), 0)
            return (
              <section key={cut.field} aria-label={`By ${cut.label}`}>
                <h3>By {cut.label.toLowerCase()}</h3>
                {cut.mix !== null && cut.mix !== undefined && <p className="muted">From the mix {formatVariance(cut.mix, undefined, unit)}, from the rates {formatVariance(cut.rate, undefined, unit)}.</p>}
                <ul className="plain ds-cut">
                  {cut.members.map((m) => (
                    <li key={m.key}>
                      <span className="ds-cut__name">{m.label}</span>
                      <span className="ds-cut__figure">{formatVariance(m.change, undefined, unit)}</span>
                      <span className="ds-cut__bar" aria-hidden="true" style={{ ['--share' as string]: most === 0 ? 0 : Math.abs(m.change) / most }} />
                      {!m.isOther && (
                        <Button icon={ChevronRight} variant="secondary" aria-label={`Step in to ${m.label}`}
                          onClick={() => change(stepInFrom(a, cut.field, m.key, measure, compare, data.cuts.find((x, j) => j !== i && !a.filters.some((f) => f.dimension === x.field))?.field, limits))}>Step in</Button>
                      )}
                    </li>
                  ))}
                </ul>
              </section>
            )
          })}
        </>
      )}
    </Panel>
  )
}
