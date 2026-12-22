/* Rows and marks are focus stops so their figures can be read with the keyboard; they are not controls. */
/* oxlint-disable jsx-a11y/no-noninteractive-tabindex */
import { useState } from 'react'
import type { ChartSeriesInput } from '../logic/chart'
import { formatValue, NOT_AVAILABLE } from '../logic/format'
import {
  boxRows, bubbles, bumpLines, divergingRows, dumbbellRows, histogramBars, hourText, horizonRows, marimekkoColumns, metricTree, pathTasks, processMap, punchcard, roomFloors,
  scheduleRows, sitePlaces, stripMarks, survivalCurves, tornadoRows, uptimeRows, waffle, type MoreFormKind, type TreeNode,
} from '../logic/formsMore'
import { STATES, valueText } from '../logic/formsShared'
import '../../../styles/forms.css'

type One = { series: ChartSeriesInput | undefined }
type Many = { series: readonly ChartSeriesInput[] }

/** Series and parts take a theme colour in turn; each drawing adds a second cue (a shape, a dash, a label or its place). */
const COLOURS = ['var(--primary)', 'var(--teal)', 'var(--pink)', 'var(--plum)', 'var(--gold-text)']
const colour = (i: number) => COLOURS[i % COLOURS.length]!
const DASHES = ['', '6 4', '2 3', '10 4 2 4', '']
const W = 640
const unitOf = (s: ChartSeriesInput | undefined) => s?.unit ?? 'COUNT'

const Svg = ({ height, width = W, children }: { height: number; width?: number; children: React.ReactNode }) => (
  <svg className="chart__svg" viewBox={`0 0 ${width} ${height}`} aria-hidden="true" focusable="false">{children}</svg>
)
const Note = ({ children }: { children: React.ReactNode }) => <p className="muted">{children}</p>
const Key = ({ names }: { names: readonly string[] }) => (
  <ul className="form-key">{names.map((n, i) => <li key={n}><span className="form-key__swatch" style={{ background: colour(i) }} aria-hidden="true" />{n}</li>)}</ul>
)
const StateKey = () => <p className="muted">{STATES.slice(0, 3).map((s) => `${s.mark} ${s.word}`).join('   ')}</p>

/** One row: its name, a small drawing on a 0 to 100 scale, and its figures in words. */
function Row({ label, value, height = 14, children }: { label: string; value: React.ReactNode; height?: number; children: React.ReactNode }) {
  return (
    <li className="spans__row" tabIndex={0}>
      <span>{label}</span>
      <svg className="spans__svg" style={{ height }} viewBox={`0 0 100 ${height}`} preserveAspectRatio="none" aria-hidden="true" focusable="false">{children}</svg>
      <span className="spans__value">{value}</span>
    </li>
  )
}

function Survival({ series }: Many) {
  const curves = survivalCurves(series)
  const unit = unitOf(series[0])
  const count = Math.max(2, ...curves.map((c) => c.points.length))
  const top = Math.max(0, ...curves.flatMap((c) => c.points.map((p) => p.value))) || 1
  const x = (i: number) => 56 + ((W - 68) * i) / (count - 1)
  const y = (v: number) => 10 + 190 * (1 - v / top)
  return (
    <>
      <Svg height={228}>
        {[0, top / 2, top].map((v) => <g key={v}><line x1={56} x2={W - 12} y1={y(v)} y2={y(v)} className="chart__grid" /><text x={50} y={y(v)} textAnchor="end" dominantBaseline="middle" className="chart__tick">{formatValue(v, unit, { compact: true })}</text></g>)}
        {curves.map((c, i) => (
          <path key={c.id} fill="none" stroke={colour(i)} strokeWidth={2.5} strokeDasharray={DASHES[i % 5]} d={c.points.map((p, n) => (n === 0 ? `M${x(0)} ${y(p.value)}` : `H${x(n)} V${y(p.value)}`)).join(' ')} />
        ))}
        {curves[0]?.points.map((p, i) => (i % Math.ceil(count / 8) === 0 ? <text key={p.label} x={x(i)} y={220} textAnchor="middle" className="chart__tick">{p.label}</text> : null))}
      </Svg>
      <Key names={curves.map((c) => `${c.name}: ${formatValue(c.points.at(-1)!.value, unit)} still in place`)} />
    </>
  )
}

function Boxes({ series }: One) {
  const unit = unitOf(series)
  const x = (v: number) => 2 + v * 96
  return (
    <>
      <ul className="spans">
        {boxRows(series).map((r) => (
          <Row key={r.label} label={r.label} height={18} value={<>median {formatValue(r.median, unit)} <span className="muted">half between {formatValue(r.q1, unit)} and {formatValue(r.q3, unit)}, of {valueText(r.n, 'COUNT')}</span></>}>
            <rect x={x(r.at.low)} y="8.5" width={Math.max(0.3, x(r.at.high) - x(r.at.low))} height="1" className="form-ink" />
            <rect x={x(r.at.q1)} y="3" width={Math.max(0.5, x(r.at.q3) - x(r.at.q1))} height="12" className="form-box" />
            <rect x={x(r.at.median) - 0.5} y="2" width="1" height="14" className="form-ink" />
            {r.at.outliers.map((o, i) => <rect key={i} x={x(o) - 0.7} y="6" width="1.4" height="6" className="form-outlier" />)}
          </Row>
        ))}
      </ul>
      <Note>The box holds the middle half; the line runs to the ends; marks beyond it are outliers.</Note>
    </>
  )
}

function Histogram({ series }: One) {
  const bars = histogramBars(series)
  const unit = unitOf(series)
  const w = (W - 16) / Math.max(1, bars.length)
  return (
    <Svg height={220}>
      {bars.map((b, i) => (
        <g key={b.label}>
          <rect x={8 + i * w} y={190 - b.height * 165} width={Math.max(1, w - 1)} height={b.height * 165} className="form-fill" />
          <text x={8 + i * w + w / 2} y={184 - b.height * 165} textAnchor="middle" className="chart__tick">{formatValue(b.value, unit, { compact: true })}</text>
          {i % Math.ceil(bars.length / 8) === 0 && <text x={8 + i * w + w / 2} y={210} textAnchor="middle" className="chart__tick">{b.label}</text>}
        </g>
      ))}
    </Svg>
  )
}

function Dumbbell({ series }: Many) {
  const unit = unitOf(series[0])
  const names = series.slice(0, 2).map((s) => s.name)
  return (
    <>
      <ul className="spans">
        {dumbbellRows(series).map((r) => (
          <Row key={r.label} label={r.label} value={<>{formatValue(r.first, unit)} <span className="muted">then</span> {formatValue(r.second, unit)}</>}>
            <rect x={3 + Math.min(r.firstAt, r.secondAt) * 94} y="6" width={Math.abs(r.secondAt - r.firstAt) * 94} height="2" className="form-muted" />
            <rect x={3 + r.firstAt * 94 - 1.2} y="2" width="2.4" height="10" className="form-hollow" />
            <rect x={3 + r.secondAt * 94 - 1.2} y="2" width="2.4" height="10" className="form-fill" />
          </Row>
        ))}
      </ul>
      <Note>The outlined mark is {names[0]}; the solid mark is {names[1]}.</Note>
    </>
  )
}

function Diverging({ series }: Many) {
  const unit = unitOf(series[0])
  const [left, right] = series[1] ? [series[0]!.name, series[1].name] : ['Below zero', 'Zero or above']
  return (
    <>
      <ul className="spans">
        {divergingRows(series).map((r) => (
          <Row key={r.label} label={r.label} value={<>{left} {valueText(r.left, unit)}, {right} {valueText(r.right, unit)}</>}>
            <rect x={50 - r.leftWidth * 50} y="3" width={r.leftWidth * 50} height="8" className="spans__bar spans__bar--down" />
            <rect x="50" y="3" width={r.rightWidth * 50} height="8" className="spans__bar" />
            <rect x="49.8" y="0" width="0.4" height="14" className="form-ink" />
          </Row>
        ))}
      </ul>
      <Note>{left} goes left (outlined); {right} goes right (solid).</Note>
    </>
  )
}

function Bump({ series }: Many) {
  const b = bumpLines(series)
  const [lit, setLit] = useState(b.lines[0]?.id)
  const x = (v: number) => 24 + v * (W - 190)
  const y = (v: number) => 14 + v * (b.lines.length - 1) * 20
  const height = 40 + (b.lines.length - 1) * 20
  return (
    <>
      <Svg height={height}>
        {b.lines.map((l) => (
          <g key={l.id} className={l.id === lit ? 'form-line form-line--lit' : 'form-line'}>
            <path d={l.points.map((p, i) => (p ? `${i === 0 || !l.points[i - 1] ? 'M' : 'L'}${x(p.x)} ${y(p.y)}` : '')).join(' ')} />
            {l.points.map((p, i) => (p ? <g key={i}><circle cx={x(p.x)} cy={y(p.y)} r="8" /><text x={x(p.x)} y={y(p.y)} textAnchor="middle" dominantBaseline="central">{p.rank}</text></g> : null))}
            {l.points.at(-1) && <text x={W - 154} y={y(l.points.at(-1)!.y)} dominantBaseline="central" className="chart__tick">{l.name}</text>}
          </g>
        ))}
        {b.cols.map((c, i) => (i % Math.ceil(b.cols.length / 8) === 0 ? <text key={c} x={x(i / Math.max(1, b.cols.length - 1))} y={height - 2} textAnchor="middle" className="chart__tick">{c}</text> : null))}
      </Svg>
      <div className="chart__views" role="group" aria-label="Line to pick out">
        {b.lines.map((l) => <button key={l.id} type="button" className="chip" aria-pressed={l.id === lit} onClick={() => setLit(l.id)}>{l.name}</button>)}
      </div>
    </>
  )
}

function Tornado({ series }: Many) {
  const unit = unitOf(series[0])
  const names = series.slice(0, 2).map((s) => s.name)
  return (
    <>
      <ul className="spans">
        {tornadoRows(series).map((r) => (
          <Row key={r.label} label={r.label} value={<>{names[0]} {formatValue(r.low, unit)}, {names[1]} {formatValue(r.high, unit)}</>}>
            <rect x={Math.min(r.lowAt, r.baseAt) * 100} y="3" width={Math.abs(r.baseAt - r.lowAt) * 100} height="8" className="spans__bar spans__bar--down" />
            <rect x={Math.min(r.highAt, r.baseAt) * 100} y="3" width={Math.abs(r.highAt - r.baseAt) * 100} height="8" className="spans__bar" />
            <rect x={r.baseAt * 100 - 0.3} y="0" width="0.6" height="14" className="form-ink" />
          </Row>
        ))}
      </ul>
      <Note>{tornadoRows(series)[0] ? `The line is the base, ${formatValue(tornadoRows(series)[0]!.base, unit)}. Each assumption is changed on its own.` : null}</Note>
    </>
  )
}

function Marimekko({ series }: Many) {
  const columns = marimekkoColumns(series)
  return (
    <>
      <Svg height={240}>
        {columns.map((c) => (
          <g key={c.label}>
            {c.parts.map((p) => <rect key={p.series} x={4 + c.left * (W - 8)} y={4 + p.top * 200} width={c.width * (W - 8) - 2} height={p.height * 200} fill={colour(p.series)} className="form-part" />)}
            <text x={4 + (c.left + c.width / 2) * (W - 8)} y={220} textAnchor="middle" className="chart__tick">{c.label}</text>
            <text x={4 + (c.left + c.width / 2) * (W - 8)} y={235} textAnchor="middle" className="chart__tick">{formatValue(c.total, unitOf(series[0]), { compact: true })}</text>
          </g>
        ))}
      </Svg>
      <Key names={series.map((s) => s.name)} />
      <Note>A column’s width is its share of the whole; its parts are in the order of the key.</Note>
    </>
  )
}

function Bubbles({ series }: One) {
  const items = bubbles(series)
  return (
    <Svg height={260}>
      <line x1="40" x2={W - 20} y1="236" y2="236" className="chart__grid" />
      <line x1="40" x2="40" y1="10" y2="236" className="chart__grid" />
      {items.map((b) => (
        <g key={b.label}>
          <circle cx={70 + b.cx * (W - 140)} cy={206 - b.cy * 170} r={Math.max(3, b.r * 28)} className="form-bubble" />
          <text x={70 + b.cx * (W - 140)} y={206 - b.cy * 170} textAnchor="middle" dominantBaseline="central" className="chart__tick">{b.label}</text>
        </g>
      ))}
    </Svg>
  )
}

function Punchcard({ series }: Many) {
  const g = punchcard(series)
  const step = (W - 90) / Math.max(1, g.cols.length)
  return (
    <>
      <Svg height={24 + g.rows.length * 24}>
        {g.rows.map((r, y) => (
          <g key={r.id}>
            <text x="0" y={14 + y * 24} dominantBaseline="middle" className="chart__tick">{r.name}</text>
            {r.cells.map((c, x) => (c.r > 0 ? <circle key={x} cx={90 + (x + 0.5) * step} cy={14 + y * 24} r={Math.max(1.5, c.r * Math.min(11, step / 2))} className="form-fill" />
              : <rect key={x} x={90 + (x + 0.5) * step - 1} y={14 + y * 24} width="2" height="1" className="form-muted" />))}
          </g>
        ))}
        {g.cols.map((c, x) => (x % Math.ceil(g.cols.length / 12) === 0 ? <text key={c} x={90 + (x + 0.5) * step} y={20 + g.rows.length * 24} textAnchor="middle" className="chart__tick">{c}</text> : null))}
      </Svg>
      <Note>A bigger dot is more.</Note>
    </>
  )
}

function Uptime({ series }: Many) {
  return (
    <>
      <ul className="uptime">
        {uptimeRows(series).map((r) => (
          <li key={r.id} tabIndex={0}>
            <span>{r.name} <span className="muted">{r.days.filter((d) => d.state.key === 'bad').length} problem days of {r.days.length}</span></span>
            <span className="uptime__days" aria-hidden="true">{r.days.map((d) => <span key={d.date} className={`uptime__day uptime__day--${d.state.key}`} title={`${d.date}: ${d.state.word}`} />)}</span>
          </li>
        ))}
      </ul>
      <Note>One block a day, oldest first. A full block is good, a half block is to watch, a marked block is a problem.</Note>
    </>
  )
}

function Strip({ series }: One) {
  const marks = stripMarks(series)
  const unit = unitOf(series)
  const x = (v: number) => 20 + v * (W - 40)
  const ends = [marks[0], marks.at(-1)].filter((m) => m !== undefined)
  const picked = marks.find((m) => m.selected)
  return (
    <>
      <Svg height={64}>
        <line x1="20" x2={W - 20} y1="32" y2="32" className="chart__grid" />
        {marks.map((m) => (m.selected ? <rect key={m.label} x={x(m.at) - 7} y="25" width="14" height="14" className="form-fill" /> : <circle key={m.label} cx={x(m.at)} cy="32" r="5" className="form-hollow" />))}
        {ends.map((m, i) => <text key={m.label} x={x(m.at)} y="56" textAnchor={i === 0 ? 'start' : 'end'} className="chart__tick">{m.label}: {formatValue(m.value, unit)}</text>)}
        {picked && <text x={x(picked.at)} y="16" textAnchor="middle" className="chart__tick">{picked.label}: {formatValue(picked.value, unit)}</text>}
      </Svg>
      <Note>One circle for each item; the square is the selected one.</Note>
    </>
  )
}

function Waffle({ series }: One) {
  const w = waffle(series)
  const unit = unitOf(series)
  const PART_CLASS = ['form-fill', 'form-part-2', 'form-part-3', 'form-part-4']
  return (
    <div className="waffle">
      <svg className="waffle__grid" viewBox="0 0 100 100" aria-hidden="true" focusable="false">
        {w.cells.map((part, i) => <rect key={i} x={(i % 10) * 10 + 0.6} y={90 - Math.floor(i / 10) * 10 + 0.6} width="8.8" height="8.8" className={part < 0 ? 'form-empty' : PART_CLASS[part]} />)}
      </svg>
      <ul className="form-key form-key--column">{w.parts.map((p, i) => <li key={p.label}><svg width="12" height="12" aria-hidden="true"><rect width="12" height="12" className={PART_CLASS[i]} /></svg>{p.label}: {formatValue(p.value, unit)} <span className="muted">{p.squares} of 100</span></li>)}</ul>
    </div>
  )
}

function Horizon({ series }: Many) {
  const unit = unitOf(series[0])
  return (
    <>
      <ul className="spans">
        {horizonRows(series).map((r) => (
          <Row key={r.id} label={r.name} height={22} value={<>latest {valueText(r.latest, unit)}</>}>
            {r.cells.map((c, i) => {
              if (!c) return null
              const w = 100 / r.cells.length
              return (
                <g key={i} className={c.below ? 'form-horizon form-horizon--below' : 'form-horizon'}>
                  {c.band > 0 && <rect x={i * w} y="0" width={w} height="22" opacity={c.band * 0.3} />}
                  <rect x={i * w} y={22 - c.fill * 22} width={w} height={c.fill * 22} opacity={(c.band + 1) * 0.3} />
                </g>
              )
            })}
          </Row>
        ))}
      </ul>
      <Note>Each row is cut into three layers laid over one another: darker means higher, on one scale for all rows.</Note>
    </>
  )
}

function SitePlan({ series }: One) {
  return (
    <>
      <Svg height={360}>
        <rect x="4" y="4" width={W - 8} height="352" className="form-plan" />
        {sitePlaces(series).map((p) => (
          <g key={p.key} transform={`translate(${30 + (p.x / 100) * (W - 60)} ${30 + (p.y / 100) * 290})`}>
            <rect x="-13" y="-13" width="26" height="26" rx="5" className={`form-state form-state--${p.state.key}`} />
            <text textAnchor="middle" dominantBaseline="central">{p.state.mark}</text>
            <text y="26" textAnchor="middle" className="chart__tick">{p.label}</text>
          </g>
        ))}
      </Svg>
      <StateKey />
      <Note>A schematic with invented positions, not a map.</Note>
    </>
  )
}

function RoomBoard({ series }: Many) {
  return (
    <>
      <ul className="stackplan">
        {roomFloors(series).map((floor) => (
          <li key={floor.id}>
            <strong>{floor.name}</strong>
            <ul className="rooms">
              {floor.units.map((u) => (
                <li key={u.code} className="rooms__unit">
                  <span>{u.code}</span>
                  <ul className="stackplan__units">{u.beds.map((b) => <li key={b.label} className={`state state--${b.state.key}`}><span aria-hidden="true">{b.state.mark} </span>{b.label}<span className="visually-hidden">, {b.state.word}</span></li>)}</ul>
                </li>
              ))}
            </ul>
          </li>
        ))}
      </ul>
      <StateKey />
    </>
  )
}

function CriticalPath({ series }: One) {
  const p = pathTasks(series)
  return (
    <>
      <ul className="spans">
        {p.tasks.map((t) => (
          <Row key={t.key} label={`${t.state.mark} ${t.label}`} value={<>{t.critical ? <strong>Sets the end date. </strong> : null}{t.after.length ? `After ${t.after.join(', ')}. ` : ''}{t.state.word}</>}>
            <rect x={t.left * 100} y="3" width={t.width * 100} height="8" className={t.critical ? 'spans__bar' : 'spans__bar spans__bar--down'} />
          </Row>
        ))}
      </ul>
      <Note>Solid bars are the chain that sets the end date; outlined bars have room to move.</Note>
    </>
  )
}

function ProcessMap({ series }: One) {
  const m = processMap(series)
  const colW = 170, rowH = 70
  const x = (col: number) => 8 + col * colW
  const y = (row: number) => 16 + row * rowH
  return (
    <div className="table-wrap">
      <svg className="process" viewBox={`0 0 ${m.columns * colW} ${m.rows * rowH + 24}`} style={{ minWidth: m.columns * 130 }} aria-hidden="true" focusable="false">
        {m.edges.map((e, i) => {
          const x1 = x(e.from.col) + 128, y1 = y(e.from.row) + 21, x2 = x(e.to.col), y2 = y(e.to.row) + 21
          const d = e.back ? `M${x1 - 64} ${y1 + 21} C ${x1 - 64} ${y1 + 56}, ${x2 + 64} ${y2 + 56}, ${x2 + 64} ${y2 + 21}` : `M${x1} ${y1} C ${x1 + 24} ${y1}, ${x2 - 24} ${y2}, ${x2} ${y2}`
          return (
            <g key={i}>
              <path d={d} className={e.back ? 'process__edge process__edge--back' : 'process__edge'} strokeWidth={1 + e.weight * 6} />
              {e.value !== null && <text x={(x1 + x2) / 2 - (e.back ? 64 : 0)} y={(y1 + y2) / 2 + (e.back ? 40 : -5)} textAnchor="middle" className="chart__tick">{formatValue(e.value, 'COUNT')}</text>}
            </g>
          )
        })}
        {m.nodes.map((n) => (
          <g key={n.key}>
            <rect x={x(n.col)} y={y(n.row)} width="128" height="42" rx="6" className="process__node" />
            <text x={x(n.col) + 64} y={y(n.row) + 17} textAnchor="middle" className="process__name">{n.label}</text>
            <text x={x(n.col) + 64} y={y(n.row) + 33} textAnchor="middle" className="chart__tick">{valueText(n.count, 'COUNT')}{n.days === null ? '' : `, ${formatValue(n.days, 'DAYS')}`}</text>
          </g>
        ))}
      </svg>
    </div>
  )
}

function Branch({ node }: { node: TreeNode }) {
  return (
    <li>
      <span className={node.related ? 'tree__node tree__node--related' : 'tree__node'} tabIndex={0}>{node.label} <strong>{valueText(node.value, node.unit)}</strong>{node.related && <span className="muted"> related, not proven</span>}</span>
      {node.children.length > 0 && <ul className="tree">{node.children.map((c) => <Branch key={c.key} node={c} />)}</ul>}
    </li>
  )
}
function MetricTree({ series }: One) {
  const tree = metricTree(series)
  if (!tree) return <Note>{NOT_AVAILABLE}</Note>
  return (
    <>
      <ul className="tree tree--root"><Branch node={tree} /></ul>
      <Note>A solid line is part of the figure above; a dashed line is only related to it.</Note>
    </>
  )
}

function ScheduleBoard({ series }: Many) {
  const b = scheduleRows(series)
  return (
    <>
      <ul className="schedule">
        {b.rows.map((r) => (
          <li key={r.id}>
            <strong>{r.name}</strong>
            <ul className="schedule__track">
              {r.blocks.map((k) => (
                <li key={k.key} tabIndex={0} className={`state state--${k.state.key}`} style={{ left: `${k.left * 100}%`, width: `${k.width * 100}%` }} title={`${k.label}, ${hourText(k.from)} to ${hourText(k.to)}`}>
                  <span aria-hidden="true">{k.state.mark} </span>{k.label}<span className="visually-hidden">, {hourText(k.from)} to {hourText(k.to)}, {k.state.word}</span>
                </li>
              ))}
            </ul>
          </li>
        ))}
      </ul>
      <Note>The day runs from {hourText(b.first)} to {hourText(b.last)}.</Note>
      <StateKey />
    </>
  )
}

export default function FormChartMore({ kind, series }: { kind: MoreFormKind; series: readonly ChartSeriesInput[] }) {
  const first = series[0]
  switch (kind) {
    case 'SURVIVAL': return <Survival series={series} />
    case 'BOXPLOT': return <Boxes series={first} />
    case 'HISTOGRAM': return <Histogram series={first} />
    case 'DUMBBELL': return <Dumbbell series={series} />
    case 'DIVERGING': return <Diverging series={series} />
    case 'BUMP': return <Bump series={series} />
    case 'TORNADO': return <Tornado series={series} />
    case 'MARIMEKKO': return <Marimekko series={series} />
    case 'BUBBLE': return <Bubbles series={first} />
    case 'PUNCHCARD': return <Punchcard series={series} />
    case 'UPTIME': return <Uptime series={series} />
    case 'STRIP': return <Strip series={first} />
    case 'WAFFLE': return <Waffle series={first} />
    case 'HORIZON': return <Horizon series={series} />
    case 'SITEPLAN': return <SitePlan series={first} />
    case 'ROOMBOARD': return <RoomBoard series={series} />
    case 'CRITICALPATH': return <CriticalPath series={first} />
    case 'PROCESSMAP': return <ProcessMap series={first} />
    case 'METRICTREE': return <MetricTree series={first} />
    case 'SCHEDULEBOARD': return <ScheduleBoard series={series} />
  }
}
