import { useQuery } from '@tanstack/react-query'
import { useId, useState, type FormEvent } from 'react'
import { runTool } from '../../../shared/api/endpoints'
import { isApiError } from '../../../shared/api/errors'
import { queryKeys } from '../../../shared/api/queryKeys'
import type { Envelope, ToolResultData } from '../../../shared/api/types'
import { asOfText } from '../../../shared/context/contextModel'
import { Button } from '../../../shared/ui/Button'
import { Field } from '../../../shared/ui/Field'
import { TrustBadge } from '../../../shared/widgets/ui/TrustBadge'
import { unavailableText } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { buildRequest, pageValue, toolDelta, toolValue, type TypedValues } from '../logic/calcTool'
import type { ToolViewProps } from './toolViews'
import { useToolState } from './useToolState'

interface CalcState {
  /** What is in the boxes, and what the figures on show were worked out from. */
  typed: TypedValues
  applied: TypedValues
  picked: string[] | null
  compared: string[] | null
}

const failure = (e: unknown): string => {
  if (!isApiError(e)) return 'That did not work. Try again.'
  // The server writes these two for the reader.
  if (e.code === 'invalid' || e.code === 'conflict') return e.message
  if (e.code === 'forbidden' || e.code === 'notFound') return 'That is not available to you.'
  return 'That did not work. Try again.'
}

/** One form and one result for every calculating tool the server offers, drawn from the tool's own description. It runs with the page's values as soon as it opens. */
export default function CalcTool({ context, memory, tool }: ToolViewProps) {
  const { owner, filters } = useWorkspace()
  const inputs = tool.inputs ?? []
  const wantsProperties = (tool.maxProperties ?? 0) > 0
  const [state, update] = useToolState<CalcState>(memory, `calc:${tool.code}`, { typed: {}, applied: {}, picked: null, compared: null })
  const [problems, setProblems] = useState<Record<string, string>>({})
  const listId = useId()
  const picked = state.picked ?? (context.propertyId ? [context.propertyId] : [])
  const compared = state.compared ?? []

  const built = buildRequest(context, inputs, state.applied, wantsProperties ? compared : undefined)
  const ready = !wantsProperties || compared.length >= (tool.minProperties ?? 0)
  const run = useQuery({
    queryKey: queryKeys.tools(owner, tool.code, JSON.stringify(built.request)),
    queryFn: ({ signal }) => runTool(tool.code, built.request, signal),
    enabled: ready,
    retry: false,
  })

  const submit = (e: FormEvent) => {
    e.preventDefault()
    const checked = buildRequest(context, inputs, state.typed)
    setProblems(checked.problems)
    if (Object.keys(checked.problems).length > 0) return
    update({ applied: state.typed, ...(wantsProperties ? { picked, compared: picked } : {}) })
  }
  const reset = () => {
    setProblems({})
    update({ typed: {}, applied: {} })
  }

  const ranWith = new Map(run.data?.data.inputs.map((i) => [i.key, i]))
  const changed = Object.values(state.typed).some((v) => v.trim() !== '')

  return (
    <div className="stack">
      {(inputs.length > 0 || wantsProperties) && (
        <form className="stack" onSubmit={submit} noValidate>
          {wantsProperties && (
            <fieldset className="tool-pick">
              <legend>Choose {tool.minProperties} to {tool.maxProperties} properties</legend>
              {(filters?.properties ?? []).map((p) => {
                const on = picked.includes(p.propertyId)
                return (
                  <label key={p.propertyId} className="row">
                    <input type="checkbox" checked={on} disabled={!on && picked.length >= (tool.maxProperties ?? 0)}
                      onChange={() => update({ picked: on ? picked.filter((x) => x !== p.propertyId) : [...picked, p.propertyId] })} />
                    <span>{p.propertyName}</span>
                  </label>
                )
              })}
            </fieldset>
          )}
          {inputs.map((input) => {
            const typed = state.typed[input.key]
            const value = typed ?? pageValue(ranWith.get(input.key)?.value)
            const yours = typed !== undefined && typed.trim() !== ''
            const set = (v: string) => update({ typed: { ...state.typed, [input.key]: v } })
            const hint = [yours ? 'Your value.' : undefined, input.hint].filter(Boolean).join(' ') || undefined
            return input.kind === 'RANGE' ? (
              <div key={input.key} className="field">
                <div className="field__top"><label htmlFor={`${listId}-${input.key}`}>{input.label}: <output>{value || '0'}</output></label></div>
                <input id={`${listId}-${input.key}`} type="range" className="tool-range" min={input.min} max={input.max} step={0.5} value={value || '0'} onChange={(e) => set(e.target.value)} />
              </div>
            ) : (
              <Field key={input.key} label={input.label} hint={hint} error={problems[input.key]} inputMode={input.kind === 'INTEGER' ? 'numeric' : 'decimal'} autoComplete="off"
                value={value} onChange={(e) => set(e.target.value)} />
            )
          })}
          <div className="row">
            <Button type="submit" disabled={wantsProperties && picked.length < (tool.minProperties ?? 0)}>{wantsProperties ? 'Compare' : 'Update figures'}</Button>
            {changed && <Button variant="tertiary" onClick={reset}>Use page values</Button>}
          </div>
        </form>
      )}
      <p role="status" className="muted">{ready && run.isFetching ? 'Working…' : run.data ? <span className="visually-hidden">Figures updated.</span> : ''}</p>
      {run.isError && (
        <div role="alert" className="stack">
          <p>{failure(run.error)}</p>
          <div><Button variant="secondary" onClick={() => void run.refetch()}>Try again</Button></div>
        </div>
      )}
      {run.data && !run.isError && <Result envelope={run.data} />}
    </div>
  )
}

function Result({ envelope }: { envelope: Envelope<ToolResultData> }) {
  const { data, meta } = envelope
  const currency = data.currencyCode
  const asOf = asOfText(meta.asOfUtc)
  return (
    <div className="stack">
      {data.hypothetical && <p><span className="badge badge--watch">Hypothetical</span> Not a forecast or a commitment.</p>}
      {data.facts.length > 0 && (
        <dl className="tool-facts">
          {data.facts.map((f) => (
            <div key={f.key}>
              <dt>{f.label}</dt>
              <dd>{toolValue(f.value, f.unit, currency)}{f.value === undefined && <span className="muted"> {unavailableText(f.reason)}</span>}</dd>
            </div>
          ))}
        </dl>
      )}
      {data.comparison && (
        <dl className="tool-facts">
          {data.comparison.lines.map((l) => {
            const delta = toolDelta(l.delta, l.unit, currency)
            return (
              <div key={l.key}>
                <dt>{l.label}</dt>
                <dd>{data.comparison?.scenarioLabel}: {toolValue(l.scenario, l.unit, currency)}</dd>
                <dd className="muted">{data.comparison?.baseLabel}: {toolValue(l.base, l.unit, currency)}{delta ? ` (${delta})` : ''}</dd>
              </div>
            )
          })}
        </dl>
      )}
      {data.table && (
        <section aria-label={data.table.caption} className="stack">
          {data.table.rows.map((row) => (
            <div key={row.key}>
              <h4>{row.label}</h4>
              <dl className="tool-pairs">
                {data.table?.columns.map((column, i) => (
                  <div key={column}><dt>{column}</dt><dd>{toolValue(row.values[i], row.unit, currency)}</dd></div>
                ))}
              </dl>
            </div>
          ))}
        </section>
      )}
      <p><TrustBadge status={meta.dataStatus} />{asOf && <span className="muted"> As of {asOf}.</span>}</p>
      <details>
        <summary>How this was worked out</summary>
        <ul>{data.working.map((w) => <li key={w}>{w}</li>)}</ul>
        <p className="muted">{data.basis}</p>
      </details>
      {(meta.warnings?.length ?? 0) > 0 && (
        <details>
          <summary>Things to know about the data ({meta.warnings?.length})</summary>
          <ul>{meta.warnings?.map((w) => <li key={w}>{w}</li>)}</ul>
        </details>
      )}
    </div>
  )
}
