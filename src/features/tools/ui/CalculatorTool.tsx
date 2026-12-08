import { useId, useRef, type FormEvent } from 'react'
import { Button } from '../../../shared/ui/Button'
import { addToTape, describeChange, evaluate, showNumber, tidy, MAX_EXPRESSION, type TapeLine } from '../logic/calculator'
import { valueText } from '../logic/figures'
import { usePageFigures } from './usePageFigures'
import { useToolState } from './useToolState'
import type { ToolViewProps } from './toolViews'
import { Trash2 } from '../../../shared/ui/icons'

interface CalculatorState {
  expression: string
  error: string | null
  tape: TapeLine[]
  memory: number
  from: string
  to: string
  percentages: boolean
}

const EMPTY: CalculatorState = { expression: '', error: null, tape: [], memory: 0, from: '', to: '', percentages: false }
const KEYS = ['7', '8', '9', '÷', '4', '5', '6', '×', '1', '2', '3', '−', '0', '.', '%', '+', '(', ')']
const KEY_NAMES: Readonly<Record<string, string>> = { '÷': 'Divide', '×': 'Multiply', '−': 'Minus', '+': 'Plus', '%': 'Percent', '.': 'Decimal point', '(': 'Open bracket', ')': 'Close bracket' }

export default function CalculatorTool({ memory }: ToolViewProps) {
  const [s, update] = useToolState(memory, 'calc', EMPTY)
  const input = useRef<HTMLInputElement>(null)
  const id = useId()
  const figures = usePageFigures().cards.filter((c) => typeof c.metric.value === 'number')
  const last = s.tape[0]?.value
  const change = s.from.trim() && s.to.trim() ? describeChange(s.from, s.to, s.percentages) : null

  const append = (text: string) => update({ expression: (s.expression + text).slice(0, MAX_EXPRESSION), error: null })
  const submit = (e: FormEvent) => {
    e.preventDefault()
    const r = evaluate(s.expression, { ans: last, memory: s.memory })
    if (r.ok) update({ expression: '', error: null, tape: addToTape(s.tape, s.expression, r.value) })
    else update({ error: r.error })
    input.current?.focus()
  }
  const remember = (sign: 1 | -1) => { if (last !== undefined) update({ memory: tidy(s.memory + sign * last) }) }

  return (
    <div className="stack">
      <form onSubmit={submit} noValidate>
        <div className="field">
          <div className="field__top"><label htmlFor={`${id}-sum`}>Sum</label></div>
          <input ref={input} id={`${id}-sum`} className="field__input" autoComplete="off" spellCheck={false} value={s.expression} maxLength={MAX_EXPRESSION}
            onChange={(e) => update({ expression: e.target.value, error: null })} aria-invalid={s.error ? true : undefined} aria-describedby={`${id}-help${s.error ? ` ${id}-err` : ''}`} />
          <p id={`${id}-help`} className="muted">Type or tap a sum, then press = or Enter. For example 15% of 1,200, or 940 + 3%.</p>
          {s.error && <p id={`${id}-err`} className="field__error" role="alert"><span>{s.error}</span></p>}
        </div>
        <p role="status" className="calc-result tool-card tool-card--answer">{s.tape[0] ? <>{s.tape[0].expression} = <strong>{showNumber(s.tape[0].value)}</strong></> : 'No result yet.'}</p>
        <div className="calc-keys" role="group" aria-label="Keypad">
          {KEYS.map((k) => <button key={k} type="button" className="chip" aria-label={KEY_NAMES[k] ?? k} onClick={() => append(k)}>{k}</button>)}
          <button type="button" className="chip" aria-label="Delete last character" onClick={() => update({ expression: s.expression.slice(0, -1), error: null })}>⌫</button>
          <button type="button" className="chip" aria-label="Clear the sum" onClick={() => update({ expression: '', error: null })}>C</button>
          <button type="submit" className="chip calc-keys__equals" aria-label="Equals">=</button>
        </div>
      </form>
      {figures.length > 0 && (
        <div className="field">
          <div className="field__top"><label htmlFor={`${id}-figure`}>Use a figure from this page</label></div>
          <select id={`${id}-figure`} className="field__input" value="" onChange={(e) => {
            const m = figures.find((c) => c.key === e.target.value)?.metric
            // A percentage arrives as a decimal, so it goes in as "92.5%", which the calculator reads back as the same number.
            if (m && typeof m.value === 'number') { append(m.unit === 'PERCENT' ? `${tidy(m.value * 100)}%` : String(m.value)); input.current?.focus() }
          }}>
            <option value="" disabled>Choose a figure</option>
            {figures.map((c) => <option key={c.key} value={c.key}>{c.title}: {valueText(c.metric)}</option>)}
          </select>
        </div>
      )}
      <p className="muted">In a sum, ans is the last result and m is the memory.</p>
      <div className="row" role="group" aria-label={`Memory, now ${showNumber(s.memory)}`}>
        <span className="muted">Memory {showNumber(s.memory)}</span>
        <button type="button" className="chip" aria-label="Add the result to memory" disabled={last === undefined} onClick={() => remember(1)}>M+</button>
        <button type="button" className="chip" aria-label="Take the result from memory" disabled={last === undefined} onClick={() => remember(-1)}>M−</button>
        <button type="button" className="chip" aria-label="Put the memory in the sum" onClick={() => append('m')}>MR</button>
        <button type="button" className="chip" aria-label="Clear the memory" onClick={() => update({ memory: 0 })}>MC</button>
      </div>

      <section aria-labelledby={`${id}-change`} className="tool-card">
        <h4 id={`${id}-change`}>Change between two figures</h4>
        <div className="calc-change">
          <label htmlFor={`${id}-from`}>From</label>
          <input id={`${id}-from`} className="field__input" inputMode="decimal" autoComplete="off" value={s.from} onChange={(e) => update({ from: e.target.value })} />
          <label htmlFor={`${id}-to`}>To</label>
          <input id={`${id}-to`} className="field__input" inputMode="decimal" autoComplete="off" value={s.to} onChange={(e) => update({ to: e.target.value })} />
        </div>
        <label className="row"><input type="checkbox" checked={s.percentages} onChange={(e) => update({ percentages: e.target.checked })} /> <span>These are percentages</span></label>
        <div role="status">
          {change && (change.ok ? <ul>{change.lines?.map((l) => <li key={l}>{l}</li>)}</ul> : <p className="muted">{change.error}</p>)}
        </div>
      </section>

      {s.tape.length > 0 && (
        <section aria-labelledby={`${id}-tape`} className="tool-card">
          <h4 id={`${id}-tape`}>Tape</h4>
          <ol className="calc-tape">
            {s.tape.map((line) => (
              <li key={line.id}>
                <span className="muted">{line.expression} =</span>
                <button type="button" className="chip" aria-label={`Use ${showNumber(line.value)} in the sum`} onClick={() => append(String(line.value))}>{showNumber(line.value)}</button>
              </li>
            ))}
          </ol>
          <Button icon={Trash2} variant="tertiary" onClick={() => update({ tape: [] })}>Clear the tape</Button>
        </section>
      )}
    </div>
  )
}
