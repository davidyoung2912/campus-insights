import { lazy, Suspense } from 'react'
/* Rows are focus stops so their figures can be read with the keyboard; they are not controls. */
/* oxlint-disable jsx-a11y/no-noninteractive-tabindex */
import { isPictureForm } from '../logic/pictureForms'
import type { ChartSeriesInput } from '../logic/chart'
import { formatValue, NOT_AVAILABLE } from '../logic/format'
import { isMore } from '../logic/formsMore'
import { controlPoints, dayText, grid, paretoRows, rangeRows, stateOf, STATES, steps, timeline, type FormKind } from '../logic/forms'
import FormChartMore from './FormChartMore'

// The picture kit is its own chunk: it loads only when one of its forms is drawn.
const PictureForm = lazy(() => import('./PictureForm'))

/** The forms in forms.ts, drawn. Every one prints its figures or marks as text; ChartWidget adds the spoken summary and the table. */
export default function FormChart({ kind, series, title, asOfUtc, id }: { kind: FormKind; series: readonly ChartSeriesInput[]; title: string; asOfUtc?: string; id: string }) {
  if (isPictureForm(kind)) return <Suspense fallback={<span className="skeleton" role="status" aria-label="Loading picture" />}><PictureForm kind={kind} series={series} title={title} asOfUtc={asOfUtc} id={id} /></Suspense>
  if (isMore(kind)) return <FormChartMore kind={kind} series={series} />
  if (kind === 'PARETO') return <Pareto series={series[0]} />
  if (kind === 'RANGE') return <Spread series={series[0]} />
  if (kind === 'TIMELINE') return <Spans series={series[0]} />
  if (kind === 'CONTROL') return <Control series={series[0]} />
  if (kind === 'WATERFALL') return <Bridge series={series[0]} />
  if (kind === 'STACK') return <Stack series={series} />
  return <Cells series={series} status={kind === 'STATUS'} />
}

function Pareto({ series }: { series: ChartSeriesInput | undefined }) {
  const unit = series?.unit ?? 'COUNT'
  return (
    <ul className="hbars">
      {paretoRows(series).map((r) => (
        <li key={r.label} className="hbars__row">
          <span className="hbars__label">{r.label}</span>
          <span className="hbars__track" aria-hidden="true"><span className="hbars__bar" style={{ width: `${r.width * 100}%` }} /></span>
          <span className="hbars__value">{formatValue(r.value, unit)} <span className="muted">{formatValue(r.running, 'PERCENT')} so far</span></span>
        </li>
      ))}
    </ul>
  )
}

function Spread({ series }: { series: ChartSeriesInput | undefined }) {
  const unit = series?.unit ?? 'COUNT'
  return (
    <>
      <ul className="spans">
        {rangeRows(series).map((r) => (
          <li key={r.label} className="spans__row" tabIndex={0}>
            <span>{r.label}</span>
            <svg className="spans__svg" viewBox="0 0 100 14" preserveAspectRatio="none" aria-hidden="true" focusable="false">
              <rect x={r.lowAt * 100} y="5" width={Math.max(0.5, (r.highAt - r.lowAt) * 100)} height="4" className="spans__bar spans__bar--soft" />
              {r.midAt !== null && <rect x={r.midAt * 100 - 0.6} y="1" width="1.2" height="12" className="spans__mid" />}
            </svg>
            <span className="spans__value">{formatValue(r.low, unit)} to {formatValue(r.high, unit)}<span className="muted">, middle {r.mid === null ? NOT_AVAILABLE : formatValue(r.mid, unit)}</span></span>
          </li>
        ))}
      </ul>
      <p className="muted">The line is the lowest to the highest; the tick is the middle value.</p>
    </>
  )
}

function Spans({ series }: { series: ChartSeriesInput | undefined }) {
  const t = timeline(series)
  return (
    <>
      <ul className="spans">
        {t.rows.map((r) => (
          <li key={`${r.label}-${r.from}`} className="spans__row" tabIndex={0}>
            <span>{r.label}</span>
            <svg className="spans__svg" viewBox="0 0 100 14" preserveAspectRatio="none" aria-hidden="true" focusable="false">
              <rect x={r.left * 100} y="3" width={r.width * 100} height="8" className="spans__bar" />
            </svg>
            <span className="spans__value">{dayText(r.from)} to {dayText(r.to)}</span>
          </li>
        ))}
      </ul>
      {t.rows.length > 0 && <p className="muted">Scale runs from {dayText(t.first)} to {dayText(t.last)}.</p>}
    </>
  )
}

function Bridge({ series }: { series: ChartSeriesInput | undefined }) {
  const unit = series?.unit ?? 'COUNT'
  return (
    <ul className="spans">
      {steps(series).map((r) => (
        <li key={r.label} className="spans__row" tabIndex={0}>
          <span>{r.label}</span>
          <svg className="spans__svg" viewBox="0 0 100 14" preserveAspectRatio="none" aria-hidden="true" focusable="false">
            <rect x={r.left * 100} y="3" width={r.width * 100} height="8" className={r.down ? 'spans__bar spans__bar--down' : 'spans__bar'} />
          </svg>
          <span className="spans__value">{r.value === null ? NOT_AVAILABLE : formatValue(r.value, unit)}</span>
        </li>
      ))}
    </ul>
  )
}

const W = 640
const H = 240
const PAD = { left: 56, right: 12, top: 10, bottom: 26 }

function Control({ series }: { series: ChartSeriesInput | undefined }) {
  const points = controlPoints(series)
  const unit = series?.unit ?? 'COUNT'
  const all = points.flatMap((p) => [p.value, p.low, p.high]).filter((v): v is number => v !== null)
  if (!all.length) return null
  const lo = Math.min(...all), hi = Math.max(...all), span = hi - lo || 1
  const x = (i: number) => PAD.left + ((W - PAD.left - PAD.right) * i) / Math.max(1, points.length - 1)
  const y = (v: number) => PAD.top + (H - PAD.top - PAD.bottom) * (1 - (v - lo) / span)
  const banded = points.flatMap((p, i) => (p.low !== null && p.high !== null ? [{ i, low: p.low, high: p.high }] : []))
  const band = banded.map((b) => `${x(b.i)},${y(b.high)}`).concat(banded.toReversed().map((b) => `${x(b.i)},${y(b.low)}`)).join(' ')
  const stride = Math.ceil(points.length / 7)
  return (
    <>
      <svg className="chart__svg" viewBox={`0 0 ${W} ${H}`} aria-hidden="true" focusable="false">
        {[lo, lo + span / 2, hi].map((v) => (
          <g key={v}>
            <line x1={PAD.left} x2={W - PAD.right} y1={y(v)} y2={y(v)} className="chart__grid" />
            <text x={PAD.left - 6} y={y(v)} textAnchor="end" dominantBaseline="middle" className="chart__tick">{formatValue(v, unit, { compact: true })}</text>
          </g>
        ))}
        {banded.length > 1 && <polygon points={band} className="control__band" />}
        {points.slice(1).map((p, i) => (p.value !== null && points[i]!.value !== null ? <line key={p.label} x1={x(i)} y1={y(points[i]!.value!)} x2={x(i + 1)} y2={y(p.value)} className="control__line" /> : null))}
        {points.map((p, i) => (p.value === null ? null
          : p.outside ? <rect key={p.label} x={x(i) - 5} y={y(p.value) - 5} width="10" height="10" className="control__out" />
            : <circle key={p.label} cx={x(i)} cy={y(p.value)} r="3" className="control__dot" />))}
        {points.map((p, i) => (i % stride === 0 ? <text key={p.label} x={x(i)} y={H - 8} textAnchor="middle" className="chart__tick">{p.label}</text> : null))}
      </svg>
      <p className="muted">The shaded band is what was expected. A square marks a period outside it.</p>
    </>
  )
}

function Cells({ series, status }: { series: readonly ChartSeriesInput[]; status: boolean }) {
  const g = grid(series)
  return (
    <>
      <div className="table-wrap">
        <table className="heat">
          <thead><tr><th scope="col"><span className="visually-hidden">Row</span></th>{g.cols.map((c) => <th key={c} scope="col">{c}</th>)}</tr></thead>
          <tbody>
            {g.rows.map((r) => (
              <tr key={r.id}>
                <th scope="row">{r.name}</th>
                {r.cells.map((c, i) => {
                  if (status) {
                    const state = stateOf(c.value)
                    return <td key={i} className={`heat__cell state state--${state.key}`} data-col={g.cols[i]}><span aria-hidden="true">{state.mark} </span>{c.note ?? state.word}</td>
                  }
                  return (
                    <td key={i} className={c.value === null ? 'heat__cell heat__cell--na' : 'heat__cell'} data-col={g.cols[i]} style={{ ['--level' as string]: c.level }}>
                      {c.value === null ? '' : formatValue(c.value, r.unit, { compact: true })}
                      {c.value !== null && <span className="heat__meter" aria-hidden="true" />}
                    </td>
                  )
                })}
              </tr>
            ))}
          </tbody>
        </table>
      </div>
      {status && <StateKey />}
    </>
  )
}

function Stack({ series }: { series: readonly ChartSeriesInput[] }) {
  return (
    <>
      <ul className="stackplan">
        {series.map((floor) => (
          <li key={floor.id}>
            <strong>{floor.name}</strong>
            <ul className="stackplan__units">
              {floor.points.map((p) => {
                const state = stateOf(p.y)
                return <li key={String(p.x)} className={`state state--${state.key}`}><span aria-hidden="true">{state.mark} </span>{p.label ?? p.x}<span className="visually-hidden">, {state.word}</span></li>
              })}
            </ul>
          </li>
        ))}
      </ul>
      <StateKey />
    </>
  )
}

const StateKey = () => <p className="muted">{STATES.slice(0, 3).map((s) => `${s.mark} ${s.word}`).join('   ')}</p>
