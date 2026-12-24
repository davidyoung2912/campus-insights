import { WINSTON_TOOLS } from '../domain/engines'
import { API_FIGURES, OVERVIEW_FIGURES, TABLES_BY_SCHEMA, type ErdColumn, type ErdEntity, type Erd } from '../domain/architecture'

/** Where the straight line from the middle of a box towards a point leaves the box. */
function edge(e: { x: number; y: number; w: number; h: number }, tx: number, ty: number): { x: number; y: number } {
  const cx = e.x + e.w / 2
  const cy = e.y + e.h / 2
  const dx = tx - cx
  const dy = ty - cy
  if (dx === 0 && dy === 0) return { x: cx, y: cy }
  const s = Math.min(dx === 0 ? Infinity : e.w / 2 / Math.abs(dx), dy === 0 ? Infinity : e.h / 2 / Math.abs(dy))
  return { x: cx + dx * s, y: cy + dy * s }
}

const HEAD = 26
const ROW = 18
const entityHeight = (e: ErdEntity): number => HEAD + e.cols.length * ROW + 6
const schemaOf = (table: string): string => (table.includes('.') ? table.split('.')[0]! : 'other')

function Column({ c, x, y }: { c: ErdColumn; x: number; y: number }) {
  return (
    <g>
      {c.key && <text x={x + 8} y={y} className={'erd__key erd__key--' + c.key.toLowerCase()}>{c.key}</text>}
      <text x={x + 34} y={y} className={c.key === 'PK' ? 'erd__col erd__col--pk' : 'erd__col'}>{c.name}</text>
    </g>
  )
}

/** One entity-relationship diagram, drawn from data. The relationships are also listed as text beneath it, so nothing depends on seeing the picture. */
export function ErdDiagram({ erd }: { erd: Erd }) {
  const boxes = new Map(erd.entities.map((e) => [e.id, { ...e, h: entityHeight(e) }]))
  return (
    <figure className="erd">
      <svg viewBox={'0 0 ' + erd.width + ' ' + erd.height} role="img" aria-label={erd.title + ': ' + erd.entities.map((e) => e.table).join(', ')} className="erd__svg">
        {erd.relations.map((r) => {
          const a = boxes.get(r.from)
          const b = boxes.get(r.to)
          if (!a || !b) return null
          const p = edge(a, b.x + b.w / 2, b.y + b.h / 2)
          const q = edge(b, a.x + a.w / 2, a.y + a.h / 2)
          const mx = p.x + (q.x - p.x) * 0.5
          const my = p.y + (q.y - p.y) * 0.5
          return (
            <g key={r.from + r.to + r.label}>
              <line x1={p.x} y1={p.y} x2={q.x} y2={q.y} className={r.dashed ? 'erd__rel erd__rel--dashed' : 'erd__rel'} />
              <circle cx={p.x + (q.x - p.x) * 0.06} cy={p.y + (q.y - p.y) * 0.06} r="3.5" className="erd__one" />
              <text x={q.x + (p.x - q.x) * 0.1} y={q.y + (p.y - q.y) * 0.1 - 4} className="erd__n" textAnchor="middle">N</text>
              <text x={mx} y={my - 4} className="erd__label" textAnchor="middle">{r.label}</text>
            </g>
          )
        })}
        {[...boxes.values()].map((e) => (
          <g key={e.id}>
            <rect x={e.x} y={e.y} width={e.w} height={e.h} rx="8" className="erd__box" />
            <path d={'M' + e.x + ',' + (e.y + HEAD) + 'V' + (e.y + 8) + 'a8,8 0 0 1 8,-8H' + (e.x + e.w - 8) + 'a8,8 0 0 1 8,8V' + (e.y + HEAD) + 'Z'} className={'erd__head erd__head--' + schemaOf(e.table)} />
            <text x={e.x + 10} y={e.y + 18} className="erd__title">{e.table}</text>
            {e.cols.map((c, i) => <Column key={c.name} c={c} x={e.x} y={e.y + HEAD + 14 + i * ROW} />)}
          </g>
        ))}
      </svg>
      <figcaption>
        <p className="mk-lead">{erd.lead}</p>
        <ul className="mk-checks">{erd.reading.map((t) => <li key={t}>{t}</li>)}</ul>
        <details className="erd__text">
          <summary>The relationships, as a list</summary>
          <ul>{erd.relations.map((r) => <li key={r.from + r.to + r.label}>{boxes.get(r.from)?.table} to {boxes.get(r.to)?.table}: {r.label}{r.dashed ? ' (no foreign key)' : ''}</li>)}</ul>
        </details>
      </figcaption>
    </figure>
  )
}

function Box({ x, y, w, h = 44, title, sub, tone = 'a', dashed }: { x: number; y: number; w: number; h?: number; title: string; sub?: string; tone?: 'a' | 'b' | 'c' | 'd' | 'e'; dashed?: boolean }) {
  return (
    <g>
      <rect x={x} y={y} width={w} height={h} rx="10" className={'lay__box lay__box--' + tone + (dashed ? ' lay__box--dashed' : '')} />
      <text x={x + w / 2} y={y + (sub ? h / 2 - 3 : h / 2 + 5)} textAnchor="middle" className="lay__t">{title}</text>
      {sub && <text x={x + w / 2} y={y + h / 2 + 14} textAnchor="middle" className="lay__s">{sub}</text>}
    </g>
  )
}

function Band({ y, h, label }: { y: number; h: number; label: string }) {
  return (
    <g>
      <rect x="8" y={y} width="944" height={h} rx="14" className="lay__band" />
      <text x="24" y={y + 20} className="lay__label">{label}</text>
    </g>
  )
}

function Arrow({ x, y1, y2, label }: { x: number; y1: number; y2: number; label: string }) {
  return (
    <g>
      <line x1={x} y1={y1} x2={x} y2={y2} className="lay__arrow" markerEnd="url(#arrowhead)" markerStart="url(#arrowtail)" />
      <text x={x + 10} y={(y1 + y2) / 2 + 4} className="lay__s">{label}</text>
    </g>
  )
}

/** A figure the page already states (and `gates/aboutArchitecture.test.ts` checks), so the picture cannot fall behind it. */
const stated = (figs: readonly { value: string; label: string }[], label: string): string => figs.find((f) => f.label === label)!.value

/** The whole system on one page, top to bottom. */
export function LayerDiagram() {
  return (
    <figure className="lay">
      <svg viewBox="0 0 960 600" role="img" aria-label="Phones, tablets and desktops use one web app, which calls one REST API, which reads SQL Server. Mycroft workers run beside the API, and Claude is optional." className="lay__svg">
        <defs>
          <marker id="arrowhead" markerWidth="8" markerHeight="8" refX="6" refY="4" orient="auto"><path d="M0,0 L8,4 L0,8 Z" className="lay__head" /></marker>
          <marker id="arrowtail" markerWidth="8" markerHeight="8" refX="2" refY="4" orient="auto-start-reverse"><path d="M0,0 L8,4 L0,8 Z" className="lay__head" /></marker>
        </defs>
        <Band y={8} h={84} label="People and devices" />
        <Box x={60} y={34} w={240} title="Phone" sub="installed, thumb-reach tab bar" tone="a" />
        <Box x={360} y={34} w={240} title="Tablet" sub="installed or in the browser" tone="a" />
        <Box x={660} y={34} w={240} title="Desktop" sub="left rail, docked panels" tone="a" />
        <Arrow x={480} y1={92} y2={128} label="HTTPS, JSON, a short-lived token in memory" />
        <Band y={128} h={118} label="Web app: React, TypeScript, plain CSS (a progressive web app)" />
        <Box x={24} y={156} w={220} title="App frame and router" sub={stated(OVERVIEW_FIGURES, 'screens') + ' lazy screens'} tone="b" />
        <Box x={256} y={156} w={220} title="Widgets and charts" sub={stated(OVERVIEW_FIGURES, 'chart views') + ' views, our own SVG'} tone="b" />
        <Box x={488} y={156} w={220} title="Typed API client" sub="generated from the contract" tone="b" />
        <Box x={720} y={156} w={220} title="Pure logic modules" sub="tested with no browser" tone="b" />
        <Arrow x={480} y1={246} y2={284} label={'/api/v1: ' + stated(API_FIGURES, 'operations') + ' operations, one contract'} />
        <Band y={284} h={150} label="REST API: C# on ASP.NET Core (.NET 9)" />
        <Box x={24} y={312} w={176} title="Endpoints" sub={stated(API_FIGURES, 'endpoint files') + ' files, by area'} tone="c" />
        <Box x={212} y={312} w={176} title="Services" sub="who is asking, what they may see" tone="c" />
        <Box x={400} y={312} w={176} title="Calculators" sub="ratio of sums, in one place" tone="c" />
        <Box x={588} y={312} w={176} title="Stores" sub="Dapper, hand-written SQL" tone="c" />
        <Box x={776} y={312} w={164} title="Winston" sub={WINSTON_TOOLS.rows.length + ' fixed read-only tools'} tone="c" />
        <Box x={24} y={372} w={364} h={46} title="Sign-in, tokens, permissions and scope" tone="c" />
        <Box x={400} y={372} w={364} h={46} title="Mycroft workers: capture, plan, evaluate, notify" sub="hosted in the API, durable state in SQL" tone="d" />
        <Box x={776} y={372} w={164} h={46} title="Claude" sub="optional, explains only" tone="e" dashed />
        <Arrow x={480} y1={434} y2={474} label="parameterised SQL, scope joined inside the query" />
        <Band y={474} h={118} label="SQL Server 2022: one database, CampusInsights" />
        {['ref', 'stg', 'dw', 'sem', 'app', 'ops', 'audit', 'mycroft', 'comm'].map((s, i) => (
          <Box key={s} x={24 + i * 103} y={504} w={94} h={70} title={s} sub={s === 'sem' ? 'views + functions' : (TABLES_BY_SCHEMA[s]?.length ?? 0) + ' tables'} tone={s === 'dw' || s === 'sem' ? 'b' : 'a'} />
        ))}
      </svg>
    </figure>
  )
}

function Cards({ x, y, w, rows = 2, cols = 2 }: { x: number; y: number; w: number; rows?: number; cols?: number }) {
  const gap = 6
  const cw = (w - gap * (cols - 1)) / cols
  const cells = []
  for (let r = 0; r < rows; r++) for (let c = 0; c < cols; c++) cells.push(<rect key={r + '-' + c} x={x + c * (cw + gap)} y={y + r * 38} width={cw} height="32" rx="5" className="dev__card" />)
  return <g>{cells}</g>
}

function Tabs5({ x, y, w }: { x: number; y: number; w: number }) {
  const colours = ['blue', 'teal', 'pink', 'gold', 'plum']
  const cw = w / 5
  return <g>{colours.map((c, i) => <g key={c}><rect x={x + i * cw + 3} y={y} width={cw - 6} height="26" rx="4" className={'dev__tab dev__tab--' + c + (i === 0 ? ' dev__tab--on' : '')} /></g>)}</g>
}

/** Three wireframes of the same frame at phone, tablet and desktop widths. */
export function DeviceDiagram() {
  return (
    <div className="dev">
      <figure className="dev__fig">
        <svg viewBox="0 0 200 380" role="img" aria-label="Phone: top bar of icons, a single context chip, stacked cards and a bottom tab bar" className="dev__svg">
          <rect x="6" y="4" width="188" height="372" rx="22" className="dev__body" />
          <rect x="14" y="16" width="172" height="30" rx="6" className="dev__top" />
          <circle cx="30" cy="31" r="8" className="dev__ico" /><circle cx="140" cy="31" r="6" className="dev__ico" /><circle cx="158" cy="31" r="6" className="dev__ico" />          <rect x="14" y="52" width="110" height="18" rx="9" className="dev__chip" />
          <rect x="14" y="78" width="172" height="40" rx="6" className="dev__card" />
          <Cards x={14} y={126} w={172} rows={2} cols={1} />
          <Cards x={14} y={204} w={172} rows={2} cols={2} />
          <Tabs5 x={10} y={338} w={180} />
        </svg>
        <figcaption><strong>Phone, under 600px</strong><span>Icon-only top bar, one context chip, one column, a bottom tab bar in thumb reach, sheets that rise from the bottom.</span></figcaption>
      </figure>
      <figure className="dev__fig dev__fig--wide">
        <svg viewBox="0 0 320 240" role="img" aria-label="Tablet: top bar with labels, a row of context chips, two columns of cards and a bottom tab bar" className="dev__svg">
          <rect x="4" y="4" width="312" height="232" rx="16" className="dev__body" />
          <rect x="12" y="12" width="296" height="26" rx="6" className="dev__top" />
          <circle cx="26" cy="25" r="7" className="dev__ico" /><rect x="190" y="19" width="34" height="12" rx="6" className="dev__ico" /><rect x="230" y="19" width="34" height="12" rx="6" className="dev__ico" /><circle cx="285" cy="25" r="7" className="dev__ico" />
          <rect x="12" y="44" width="52" height="16" rx="8" className="dev__chip" /><rect x="70" y="44" width="52" height="16" rx="8" className="dev__chip" /><rect x="128" y="44" width="52" height="16" rx="8" className="dev__chip" /><rect x="186" y="44" width="52" height="16" rx="8" className="dev__chip" />
          <rect x="12" y="68" width="296" height="34" rx="6" className="dev__card" />
          <Cards x={12} y={110} w={296} rows={2} cols={3} />
          <Tabs5 x={10} y={204} w={300} />
        </svg>
        <figcaption><strong>Tablet, 600px and up</strong><span>Labels return to the top bar, the context bar is a row of chips, cards flow into more columns, the tab bar stays at the bottom.</span></figcaption>
      </figure>
      <figure className="dev__fig dev__fig--desktop">
        <svg viewBox="0 0 560 320" role="img" aria-label="Desktop: a left rail of tabs, a top bar, a context row, a grid of cards and a docked right panel for Tools or Winston" className="dev__svg">
          <rect x="4" y="4" width="552" height="312" rx="10" className="dev__body" />
          <rect x="10" y="10" width="92" height="300" rx="6" className="dev__rail" />
          <circle cx="30" cy="30" r="12" className="dev__ico" />
          {['blue', 'teal', 'pink', 'gold', 'plum'].map((c, i) => <rect key={c} x="16" y={56 + i * 34} width="80" height="26" rx="5" className={'dev__tab dev__tab--' + c + (i === 0 ? ' dev__tab--on' : '')} />)}
          <rect x="108" y="10" width="440" height="24" rx="6" className="dev__top" />
          <rect x="108" y="40" width="48" height="14" rx="7" className="dev__chip" /><rect x="160" y="40" width="48" height="14" rx="7" className="dev__chip" /><rect x="212" y="40" width="48" height="14" rx="7" className="dev__chip" />
          <rect x="108" y="62" width="300" height="34" rx="6" className="dev__card" />
          <Cards x={108} y={104} w={300} rows={4} cols={3} />
          <rect x="416" y="62" width="132" height="248" rx="8" className="dev__dock" />
          <text x="482" y="82" textAnchor="middle" className="dev__txt">Winston or Tools</text>
          <rect x="426" y="92" width="112" height="22" rx="5" className="dev__card" /><rect x="426" y="120" width="112" height="22" rx="5" className="dev__card" /><rect x="426" y="148" width="112" height="60" rx="5" className="dev__card" />
        </svg>
        <figcaption><strong>Desktop, 1024px and up</strong><span>The tabs become a left rail. Tools or Winston docks beside the page rather than covering it, and stays open as you move between pages.</span></figcaption>
      </figure>
    </div>
  )
}
