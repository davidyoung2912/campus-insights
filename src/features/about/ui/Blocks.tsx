import { useContext, type ReactNode } from 'react'
import { statusCell } from '../domain/statusCell'
import { StatusBubble } from './StatusBubble'
import { Link } from 'react-router'
import { BadgeCheck, Bot, ChartColumn, ClipboardCheck, Database, FlaskConical, Gauge, HardHat, KeyRound, Landmark, Layers, Lock, Megaphone, ShieldCheck, Smartphone, Users, Workflow, Wrench, type LucideIcon } from '../../../shared/ui/icons'
import { PRODUCTS } from '../../../shared/product/product'
import { useProduct } from '../../../shared/product/useProduct'
import { Companion } from '../../../shared/ui/Companion'
import { COMPANION_FOR_MASCOT } from '../../../shared/ui/companionPoses'
import { Mascot } from '../../../shared/ui/Mascot'
import type { MascotPose } from '../../../shared/ui/mascotPoses'
import type { Capability, IconName, Point, SitePage } from '../domain/content'
import type { Spotlight } from '../domain/latest'
import { HeroContext } from './heroContext'

const ICONS: Readonly<Record<IconName, LucideIcon>> = {
  chart: ChartColumn, finance: Landmark, facilities: Wrench, marketing: Megaphone, asset: HardHat, actions: ClipboardCheck, forecast: FlaskConical, reports: Layers, data: Database,
  shield: ShieldCheck, lock: Lock, users: Users, badge: BadgeCheck, phone: Smartphone, bot: Bot, layers: Gauge, key: KeyRound, flow: Workflow,
}

export function SiteIcon({ name }: { name: IconName }) {
  const Icon = ICONS[name]
  return <span className="mk-icon"><Icon aria-hidden="true" /></span>
}

/** A pose drawn with the companion of the app whose pages these are. */
function Pose({ pose, size, className }: { pose: MascotPose; size: number; className: string }) {
  return PRODUCTS[useProduct().id].companion === 'owl'
    ? <Mascot pose={pose} size={size} className={className} />
    : <Companion pose={COMPANION_FOR_MASCOT[pose] ?? 'hello'} size={size} className={className} />
}

export function Hero({ page, pose, children, art, logo }: { page: SitePage; pose: MascotPose; children?: ReactNode; /** A round badge (assets/logos) shown as it is, instead of the owl. */ logo?: string; /** Replaces the companion, as the badges do on the Campus Living site. */ art?: ReactNode }) {
  // The app and the menu button's own name, so the two cannot drift apart.
  const kicker = useContext(HeroContext)
  return (
    <section className="mk-hero" aria-labelledby="mk-title">
      <div className="mk-wrap mk-hero__grid">
        <div>
          <p className="mk-kicker">{kicker}</p>
          <h1 id="mk-title" className="mk-h1">{page.title}</h1>
          <p className="mk-hero__lead">{page.summary}</p>
          {children}
        </div>
        {art ?? (logo ? <img src={logo} alt="" width={240} height={240} className="mk-hero__art mk-hero__art--logo" /> : <Pose pose={pose} size={240} className="mk-hero__art" />)}
      </div>
    </section>
  )
}

/** A feature told at length: the owl beside what it does. The sides alternate on a wide screen (styles/marketing.css). */
export function SpotlightRow({ spotlight, pose }: { spotlight: Spotlight; pose: MascotPose }) {
  return (
    <section className="mk-spot" aria-labelledby={`spot-${spotlight.id}`}>
      <Pose pose={pose} size={160} className="mk-spot__art" />
      <div>
        <p className="mk-tag">{spotlight.kicker}</p>
        <h3 id={`spot-${spotlight.id}`}>{spotlight.title}</h3>
        <p>{spotlight.text}</p>
        <ul className="mk-checks">{spotlight.items.map((i) => <li key={i}>{i}</li>)}</ul>
      </div>
    </section>
  )
}

/** Short names in a wrapping row. */
export function Chips({ items }: { items: readonly string[] }) {
  return <ul className="mk-chips">{items.map((i) => <li key={i}>{i}</li>)}</ul>
}

/** A band of the page. `tone` picks the background; `id` labels the region by its heading. */
export function Band({ id, title, lead, tone, logo, logoTo, logoLabel, children }: { id: string; title: string; lead?: string; tone?: 'warm' | 'info'; /** A mark drawn left of the title (the title keeps its size). */ logo?: string; /** Makes the mark a link (to the app's sign-in), named by `logoLabel`. */ logoTo?: string; logoLabel?: string; children: ReactNode }) {
  return (
    <section className={`mk-band${tone ? ` mk-band--${tone}` : ''}`} aria-labelledby={id}>
      <div className="mk-wrap">
        {logo ? (
          <div className="mk-band__head">
            {logoTo ? <Link to={logoTo} className="mk-band__logolink" aria-label={logoLabel}><img className="mk-band__logo" src={logo} alt="" /></Link> : <img className="mk-band__logo" src={logo} alt="" />}
            <div><h2 id={id} className="mk-h2">{title}</h2>{lead && <p className="mk-lead">{lead}</p>}</div>
          </div>
        ) : (
          <>
            <h2 id={id} className="mk-h2">{title}</h2>
            {lead && <p className="mk-lead">{lead}</p>}
          </>
        )}
        {children}
      </div>
    </section>
  )
}

export function PointGrid({ points }: { points: readonly Point[] }) {
  return (
    <ul className="mk-grid">
      {points.map((p) => (
        <li key={p.title} className="mk-tile">
          <SiteIcon name={p.icon} />
          <h3>{p.title}</h3>
          <p>{p.text}</p>
        </li>
      ))}
    </ul>
  )
}

export function CapabilityCard({ c }: { c: Capability }) {
  return (
    <li className="mk-tile mk-tile--tall">
      <SiteIcon name={c.icon} />
      <h3>{c.title}</h3>
      <p className="mk-tile__lead">{c.lead}</p>
      <ul className="mk-checks">{c.items.map((i) => <li key={i}>{i}</li>)}</ul>
    </li>
  )
}

/** A numbered sequence: each step has a title and a sentence. */
export function StepList({ steps }: { steps: readonly { title: string; text: string }[] }) {
  return (
    <ol className="mk-seq">
      {steps.map((s) => (
        <li key={s.title}>
          <h3>{s.title}</h3>
          <p>{s.text}</p>
        </li>
      ))}
    </ol>
  )
}

/** Questions and answers as native disclosures: keyboard and screen-reader friendly with no script. */
export function FaqList({ items }: { items: readonly { q: string; a: string }[] }) {
  return (
    <div className="mk-faq">
      {items.map((f) => (
        <details key={f.q}>
          <summary>{f.q}</summary>
          <p>{f.a}</p>
        </details>
      ))}
    </div>
  )
}

export function Checklist({ items }: { items: readonly string[] }) {
  return <ul className="mk-checks mk-checks--wide">{items.map((i) => <li key={i}>{i}</li>)}</ul>
}

/**
 * A simple two or three column table with a caption for screen readers. On a phone each row stacks, with the column heading above each value (styles/marketing.css); the roles are
 * stated because a restyled table can otherwise stop being read as one.
 */
/* oxlint-disable jsx-a11y/no-redundant-roles, jsx-a11y/no-interactive-element-to-noninteractive-role */
/** A status word is drawn as a label wherever it appears in a status column; anything else is left as written. */
function Cell({ head, value }: { head: string; value: string }) {
  const s = statusCell(head, value)
  return s ? <><StatusBubble status={s.word} />{s.rest && <span className="mk-table__why">{s.rest}</span>}</> : value
}

export function SiteTable({ caption, head, rows }: { caption: string; head: readonly string[]; rows: readonly (readonly ReactNode[])[] }) {
  return (
    <div className="mk-tablewrap">
      <table className="mk-table" role="table">
        <caption className="visually-hidden">{caption}</caption>
        <thead role="rowgroup"><tr role="row">{head.map((h) => <th key={h} role="columnheader" scope="col">{h}</th>)}</tr></thead>
        <tbody role="rowgroup">
          {rows.map((r) => (
            <tr key={String(r[0])} role="row">{r.map((c, i) => (i === 0 ? <th key={i} role="rowheader" scope="row">{c}</th> : <td key={i} role="cell" data-label={head[i]}>{typeof c === 'string' ? <Cell head={head[i]!} value={c} /> : c}</td>))}</tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
/* oxlint-enable jsx-a11y/no-redundant-roles, jsx-a11y/no-interactive-element-to-noninteractive-role */
