import { createElement, useId, useMemo, useState } from 'react'
import { useSearchParams } from 'react-router'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { PhoneMenu } from '../../../shared/ui/PhoneMenu'
import { ArrowLeft, ArrowRight, Bell, BadgeCheck, BookOpen, Bot, Compass, Database, ExternalLink, FlaskConical, Gauge, Grid3x3, KeyRound, Layers, LayoutGrid, List, Lock, Palette, Play, Search, ShieldCheck, Smartphone, Workflow, type LucideIcon } from '../../../shared/ui/icons'
import type { SitePage } from '../domain/content'
import {
  API_PARTS, DB_PARTS, ERDS, OVERVIEW_FIGURES, PLATFORM_APPS, PLATFORM_RULES, READING_PATHS, REQUEST_STEPS, RULES, TABLES_BY_SCHEMA, TECH_ROWS, UX_PARTS,
  type ArchBlock, type ArchIcon, type ArchPart, type Fig,
} from '../domain/architecture'
import { Band, Checklist, FaqList, Hero, SiteTable, StepList } from './Blocks'
import { appByName, bySection } from '../domain/appGroups'
import { ErdDiagram, DeviceDiagram, LayerDiagram } from './ArchDiagrams'
import { HERO_LOGOS } from './heroLogos'
import { Tabs, type Tab } from './Tabs'

const ICONS: Readonly<Record<ArchIcon, LucideIcon>> = {
  compass: Compass, database: Database, key: KeyRound, lock: Lock, layers: Layers, list: List, workflow: Workflow, shield: ShieldCheck, bot: Bot, gauge: Gauge, phone: Smartphone,
  palette: Palette, check: BadgeCheck, book: BookOpen, search: Search, layout: LayoutGrid, bell: Bell, table: Grid3x3, play: Play, flask: FlaskConical,
}

/** Big numbers, each with what it counts. */
function Figures({ figs }: { figs: readonly Fig[] }) {
  return (
    <ul className="mk-figs">
      {figs.map((f) => (
        <li key={f.label} className="mk-fig">
          <span className="mk-fig__v">{f.value}</span>
          <span className="mk-fig__l">{f.label}</span>
          {f.note && <span className="mk-fig__n">{f.note}</span>}
        </li>
      ))}
    </ul>
  )
}

/** Comments in a snippet are dimmed so the statement reads first. */
function CodeLine({ line }: { line: string }) {
  const m = /^(.*?)(\s*(?:--|\/\/).*)$/.exec(line)
  if (!m || /'[^']*(--|\/\/)/.test(m[1]!)) return <>{line}{'\n'}</>
  return <>{m[1]}<span className="mk-code__c">{m[2]}</span>{'\n'}</>
}

function Code({ language, code }: { language: string; code: string }) {
  return (
    <pre className="mk-code" aria-label={language.toUpperCase() + ' example'}>
      <code>{code.split('\n').map((l, i) => <CodeLine key={i} line={l} />)}</code>
    </pre>
  )
}

function Flow({ nodes }: { nodes: readonly { title: string; text: string }[] }) {
  return (
    <ol className="mk-flow">
      {nodes.map((n, i) => (
        <li key={n.title} className="mk-flow__node">
          <span className="mk-flow__n" aria-hidden="true">{i + 1}</span>
          <h4>{n.title}</h4>
          <p>{n.text}</p>
        </li>
      ))}
    </ol>
  )
}

/** Every table, by schema, with a filter. The names are read from the schema script by a test. */
function Catalogue() {
  const [schema, setSchema] = useState('all')
  const [q, setQ] = useState('')
  const id = useId()
  const total = Object.values(TABLES_BY_SCHEMA).reduce((a, t) => a + t.length, 0)
  const shown = useMemo(() => {
    const needle = q.trim().toLowerCase()
    return Object.entries(TABLES_BY_SCHEMA)
      .filter(([s]) => schema === 'all' || s === schema)
      .map(([s, names]) => [s, names.filter((n) => !needle || (s + '.' + n).toLowerCase().includes(needle))] as const)
      .filter(([, names]) => names.length > 0)
  }, [schema, q])
  const count = shown.reduce((a, [, n]) => a + n.length, 0)
  return (
    <div className="mk-cat">
      <h3 className="mk-h3">All {total} tables</h3>
      <p className="mk-lead">Every table in the schema script, grouped by schema. Filter by schema or type part of a name.</p>
      <div className="mk-cat__bar">
        <div className="mk-cat__chips" role="group" aria-label="Schema">
          {['all', ...Object.keys(TABLES_BY_SCHEMA)].map((s) => (
            <button key={s} type="button" className="chip" aria-pressed={schema === s} onClick={() => setSchema(s)}>
              <Database aria-hidden="true" className="btn__icon" />{s === 'all' ? 'All (' + total + ')' : s + ' (' + TABLES_BY_SCHEMA[s]!.length + ')'}
            </button>
          ))}
        </div>
        <label htmlFor={id} className="mk-cat__find"><span>Find a table</span><input id={id} type="search" value={q} onChange={(e) => setQ(e.target.value)} placeholder="Lease, Finding, Budget" /></label>
      </div>
      <p className="muted" role="status">{count} of {total} shown</p>
      {shown.map(([s, names]) => (
        <section key={s} aria-label={s + ' tables'} className="mk-cat__group">
          <h4>{s}<span className="muted"> · {names.length}</span></h4>
          <ul className="mk-cat__list">{names.map((n) => <li key={n}><code>{n}</code></li>)}</ul>
        </section>
      ))}
    </div>
  )
}

const SWAGGER_URL = '/swagger/index.html'

/** The API's own Swagger page, loaded only when asked for. */
function SwaggerFrame() {
  const [on, setOn] = useState(false)
  return (
    <div className="mk-swagger">
      <div className="row">
        {!on && <Button icon={Play} onClick={() => setOn(true)}>Load live Swagger here</Button>}
        <Button icon={ExternalLink} variant="secondary" onClick={() => window.open(SWAGGER_URL, '_blank', 'noopener')}>Open in a new tab</Button>
      </div>
      {on
        ? <iframe title="Campus Insights API: Swagger UI" src={SWAGGER_URL} className="mk-swagger__frame" referrerPolicy="no-referrer" />
        : <p className="muted">Nothing is loaded until you ask. If the frame stays blank, the demonstration API may be starting up, or this copy of the page has no API behind it. The API areas table lists the same operations.</p>}
    </div>
  )
}

function Block({ b }: { b: ArchBlock }) {
  switch (b.kind) {
    case 'text':
      return (
        <section className="mk-detail" aria-label={b.title}>
          {b.title && <h3 className="mk-h3">{b.title}</h3>}
          {b.lead && <p className="mk-lead">{b.lead}</p>}
          {b.paragraphs?.map((p) => <p key={p}>{p}</p>)}
        </section>
      )
    case 'stats':
      return <section className="mk-detail" aria-label={b.title ?? 'Figures'}>{b.title && <h3 className="mk-h3">{b.title}</h3>}{b.lead && <p className="mk-lead">{b.lead}</p>}<Figures figs={b.stats} /></section>
    case 'tiles':
      return <section className="mk-detail"><h3 className="mk-h3">{b.title}</h3>{b.lead && <p className="mk-lead">{b.lead}</p>}<ul className="mk-grid mk-grid--3">{b.tiles.map((t) => <li key={t.title} className="mk-tile"><h4>{t.title}</h4><p>{t.text}</p></li>)}</ul></section>
    case 'steps':
      return <section className="mk-detail"><h3 className="mk-h3">{b.title}</h3>{b.lead && <p className="mk-lead">{b.lead}</p>}<StepList steps={b.steps} /></section>
    case 'flow':
      return <section className="mk-detail"><h3 className="mk-h3">{b.title}</h3>{b.lead && <p className="mk-lead">{b.lead}</p>}<Flow nodes={b.nodes} /></section>
    case 'table':
      return <section className="mk-detail" aria-label={b.title ?? b.table.caption}>{b.title && <h3 className="mk-h3">{b.title}</h3>}{b.lead && <p className="mk-lead">{b.lead}</p>}<SiteTable caption={b.table.caption} head={b.table.head} rows={b.table.rows} /></section>
    case 'code':
      return <section className="mk-detail"><h3 className="mk-h3">{b.title}</h3>{b.lead && <p className="mk-lead">{b.lead}</p>}<Code language={b.language} code={b.code} />{b.after && <p>{b.after}</p>}</section>
    case 'checks':
      return <section className="mk-detail"><h3 className="mk-h3">{b.title}</h3>{b.lead && <p className="mk-lead">{b.lead}</p>}<Checklist items={b.items} /></section>
    case 'erd': {
      const erd = ERDS.find((e) => e.id === b.erd)
      return erd ? <section className="mk-detail" aria-labelledby={'erd-' + erd.id}><h3 id={'erd-' + erd.id} className="mk-h3">{erd.title}</h3><ErdDiagram erd={erd} /></section> : null
    }
    case 'layers':
      return <LayerDiagram />
    case 'devices':
      return <DeviceDiagram />
    case 'catalogue':
      return <Catalogue />
    case 'swagger':
      return <SwaggerFrame />
    case 'faq':
      return <section className="mk-detail"><h3 className="mk-h3">{b.title}</h3><FaqList items={b.items} /></section>
    case 'note':
      return <p className="mk-quote">{b.text}</p>
  }
}

/**
 * The third ribbon: the sections of one sub page, one at a time, kept in the address as ?part=. Only the open section is drawn, so a long
 * technical page stays light, and Previous and Next walk the sections in order.
 */
function SectionRibbon({ label, parts }: { label: string; parts: readonly ArchPart[] }) {
  const [params, setParams] = useSearchParams()
  const id = useId()
  const found = parts.findIndex((p) => p.id === params.get('part'))
  const at = found >= 0 ? found : 0
  const go = (i: number) => {
    setParams((p) => { const n = new URLSearchParams(p); if (i === 0) n.delete('part'); else n.set('part', parts[i]!.id); return n }, { replace: true })
    requestAnimationFrame(() => {
      const sticky = parseFloat(getComputedStyle(document.documentElement).getPropertyValue('--sticky-top')) || 0
      const top = document.getElementById(id)?.getBoundingClientRect().top ?? 0
      if (top < sticky + 72) window.scrollBy(0, top - sticky - 72)
    })
  }
  const part = parts[at]!
  return (
    <div className="mk-wrap mk-band mk-band--tight" id={id}>
      <PhoneMenu label={label} current={`${part.label} · ${at + 1} of ${parts.length}`} icon={ICONS[part.icon]}>
        <div className="mk-ribbon" role="tablist" aria-label={label}>
          {parts.map((p, i) => (
            <button key={p.id} type="button" role="tab" id={id + p.id} aria-selected={i === at} aria-controls={id + 'panel'} tabIndex={i === at ? 0 : -1} className="mk-tab mk-tab--sub"
              onClick={() => go(i)}
              onKeyDown={(e) => {
                const n = e.key === 'ArrowRight' ? (i + 1) % parts.length : e.key === 'ArrowLeft' ? (i - 1 + parts.length) % parts.length : e.key === 'Home' ? 0 : e.key === 'End' ? parts.length - 1 : null
                if (n === null) return
                e.preventDefault()
                go(n)
                requestAnimationFrame(() => document.getElementById(id + parts[n]!.id)?.focus())
              }}>
              {createElement(ICONS[p.icon], { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}{p.label}
            </button>
          ))}
        </div>
      </PhoneMenu>
      <div role="tabpanel" id={id + 'panel'} aria-labelledby={id + part.id} className="mk-ribbon__panel">
        {part.blocks.map((b, i) => <Block key={part.id + i} b={b} />)}
      </div>
      <div className="mk-ribbon__nav">
        {at > 0 ? <Button icon={ArrowLeft} variant="secondary" onClick={() => go(at - 1)}>{parts[at - 1]!.label}</Button> : <span />}
        {at < parts.length - 1 && <Button icon={ArrowRight} variant="secondary" onClick={() => go(at + 1)}>{parts[at + 1]!.label}</Button>}
      </div>
    </div>
  )
}

function Overview() {
  return (
    <>
      <Band id="arch-picture" title="The whole thing, in one picture" lead="A person on any device talks to one web app. It talks to one API. The API talks to one database. Everything else is detail.">
        <LayerDiagram />
      </Band>
      <Band id="arch-numbers" tone="warm" title="By the numbers" lead="Counted from the code, not estimated. A test fails if any figure here runs ahead of what is built.">
        <Figures figs={OVERVIEW_FIGURES} />
      </Band>
      <Band id="arch-apps" title="One platform, many apps" lead="Staff, residents, families, vendors, prospects and partners each get an app of their own, built on the same data and the same rules. Eleven apps in all: six working, and five proposed and shown as previews.">
        {bySection(PLATFORM_APPS.rows, (r) => appByName(r[0]!)).map((g) => (
          <div key={g.id}>
            <h3 className="mk-h3">{g.title}</h3>
            <SiteTable caption={PLATFORM_APPS.caption + ': ' + g.title} head={PLATFORM_APPS.head} rows={g.items} />
          </div>
        ))}
        <ul className="mk-grid mk-grid--3">{PLATFORM_RULES.map((t) => <li key={t.title} className="mk-tile"><h3>{t.title}</h3><p>{t.text}</p></li>)}</ul>
      </Band>
      <Band id="arch-request" tone="warm" title="What happens when you open a screen" lead="Eight steps, usually in well under a second.">
        <StepList steps={REQUEST_STEPS} />
      </Band>
      <Band id="arch-rules" title="Six rules that shape everything" lead="They are written down, and tests enforce them.">
        <ul className="mk-grid mk-grid--3">{RULES.map((t) => <li key={t.title} className="mk-tile"><h3>{t.title}</h3><p>{t.text}</p></li>)}</ul>
      </Band>
      <Band id="arch-tech" tone="warm" title="The technology, and why" lead="Each choice is plain on purpose, and each has a reason.">
        <SiteTable caption={TECH_ROWS.caption} head={TECH_ROWS.head} rows={TECH_ROWS.rows} />
      </Band>
      <Band id="arch-next" title="Where to go from here" lead="The next three tabs go as deep as you want.">
        <ul className="mk-grid mk-grid--2">{READING_PATHS.map((p) => <li key={p.audience} className="mk-tile"><h3>{p.audience}</h3><p>{p.text}</p></li>)}</ul>
        <div className="row">
          <LinkButton icon={Database} to="?view=database" variant="secondary">Database</LinkButton>
          <LinkButton icon={Workflow} to="?view=api" variant="secondary">API</LinkButton>
          <LinkButton icon={Smartphone} to="?view=ux" variant="secondary">UX</LinkButton>
        </div>
      </Band>
    </>
  )
}

const deep = (id: string, title: string, lead: string, label: string, parts: readonly ArchPart[]) => (
  <>
    <Band id={id} title={title} lead={lead}><p className="muted">Pick a section from the ribbon below.</p></Band>
    <SectionRibbon label={label} parts={parts} />
  </>
)

export function Architecture({ page }: { page: SitePage }) {
  const tabs: Tab[] = [
    { label: 'Overview', icon: Compass, content: <Overview /> },
    { label: 'Database', icon: Database, content: deep('arch-db', 'The database', 'SQL Server holds the facts, the rules that keep them honest, the work people do on them and the product’s memory of itself.', 'Database sections', DB_PARTS) },
    { label: 'API', icon: Workflow, content: deep('arch-api', 'The API', 'One REST API with a written contract, a short path from request to SQL, and a permission check on every route.', 'API sections', API_PARTS) },
    { label: 'UX', icon: Smartphone, content: deep('arch-ux', 'The user experience', 'One frame that fits a phone, a tablet and a desktop, with navigation the server decides and a design system built to be read.', 'UX sections', UX_PARTS) },
  ]
  return (
    <>
      <Hero page={page} pose="idea" kicker="Architecture" logo={HERO_LOGOS.architecture} />
      <Tabs page label="Architecture sections" tabs={tabs} />
    </>
  )
}
