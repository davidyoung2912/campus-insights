import { Link, useParams } from 'react-router'
import { LinkButton } from '../../../shared/ui/Button'
import { ArrowLeft, ArrowRight, BadgeCheck, BookOpen, ChartColumn, Compass, Gauge, Layers, Lightbulb, ListChecks, Radar, Rocket, Target, Users, Workflow, type LucideIcon } from '../../../shared/ui/icons'
import { NotFound } from '../../../shared/ui/NotFound'
import agentic from '../../../assets/logos/agentic-operations-logo.webp'
import asset from '../../../assets/logos/asset-investment-intelligence-logo.webp'
import charts from '../../../assets/logos/insight-charts-logo.webp'
import development from '../../../assets/logos/development-capital-intelligence-logo.webp'
import market from '../../../assets/logos/market-revenue-intelligence-logo.webp'
import mycroft from '../../../assets/logos/mycroft-logo.webp'
import partnerships from '../../../assets/logos/partnerships-p3-intelligence-logo.webp'
import strategy from '../../../assets/logos/portfolio-strategy-studio-logo.webp'
import whatsNext from '../../../assets/logos/whats-next-logo.webp'
import winston from '../../../assets/logos/winston-logo.webp'
import { INSIGHTS_SITE, sitePath } from '../domain/siteConfig'
import { SITE_PAGES, type SitePage } from '../domain/content'
import { BUILD_LABELS, CONCEPTS, NEXT_HUB, buildCounts, conceptFor, nextConcept, previousConcept, type Build, type Capability, type Concept } from '../domain/next'
import { Band, Checklist, Hero, SiteTable } from './Blocks'
import { Tabs } from './Tabs'
import { VisionLadder } from '../suite/ui/VisionLadder'
import { TryAs } from './TryAs'

const LOGOS: Record<Concept['logo'], string> = { market, agentic, asset, development, partnerships, strategy }
const BUILD_ICON: Record<Build, LucideIcon> = { Built: BadgeCheck, 'Partly built': Gauge, Proposed: Lightbulb }
const BUILD_CLASS: Record<Build, string> = { Built: 'built', 'Partly built': 'partly', Proposed: 'proposed' }
const conceptPath = (slug: string) => sitePath(INSIGHTS_SITE, `next/${slug}`)

/** A label that says how much of something exists: icon and words, never colour alone. */
export function BuildBadge({ status }: { status: Build }) {
  const Icon = BUILD_ICON[status]
  return <span className={`mk-build mk-build--${BUILD_CLASS[status]}`}><Icon aria-hidden="true" className="mk-build__icon" />{status}</span>
}

/** What the three labels mean, so a reader never has to guess. */
export function BuildKey() {
  return (
    <dl className="mk-key">
      <div><dt><BuildBadge status="Built" /></dt><dd>You can open it in the demonstration today, on synthetic data.</dd></div>
      <div><dt><BuildBadge status="Partly built" /></dt><dd>Part of it works today. The note says which part and what is missing.</dd></div>
      <div><dt><BuildBadge status="Proposed" /></dt><dd>An idea on the roadmap. Nothing of it exists yet.</dd></div>
    </dl>
  )
}

function CountChips({ concept }: { concept: Concept }) {
  const n = buildCounts(concept)
  return (
    <ul className="mk-counts" aria-label="Capabilities by build status">
      {BUILD_LABELS.map((l) => <li key={l} className={`mk-counts__item mk-build--${BUILD_CLASS[l]}`}><strong>{n[l]}</strong> {l}</li>)}
    </ul>
  )
}

const Logo = ({ src, size = 64 }: { src: string; size?: number }) => <img src={src} alt="" width={size} height={size} className="mk-logo" />

/** Where each engine's logo leads: Insight Charts and Winston have their own About pages; Mycroft, Insight Charts and Winston each have an About page. */
const ENGINE_PAGES = [
  { name: 'Mycroft', path: 'mycroft' },
  { name: 'Insight Charts', path: 'charts' },
  { name: 'Winston', path: 'assistant' },
] as const

const EngineLogo = ({ src, size, index }: { src: string; size: number; index: number }) => {
  const e = ENGINE_PAGES[index]!
  return <Link to={sitePath(INSIGHTS_SITE, e.path)} className="mk-logo-link" aria-label={`Read about ${e.name}`}><Logo src={src} size={size} /></Link>
}

const Tiles = ({ items }: { items: readonly { title: string; text: string }[] }) => (
  <ul className="mk-grid mk-grid--3">
    {items.map((i) => <li key={i.title} className="mk-tile"><h3>{i.title}</h3><p>{i.text}</p></li>)}
  </ul>
)

/** The hub: all six concepts, how they connect, what they stand on and how they would be delivered. */
export function NextHub({ page }: { page: SitePage }) {
  const h = NEXT_HUB
  return (
    <>
      <Hero page={page} pose="presenting" art={<img src={whatsNext} alt="" width={240} height={240} className="mk-hero__art mk-hero__art--logo" />} />
      <VisionLadder here="next" links={{ today: '/about', vision: '/about/north-star' }} />
      <Band id="nx-intro" title="Six ideas, one connected cycle" lead={h.intro}>
        <BuildKey />
      </Band>
      <Band id="nx-six" title="The six concepts" lead="Open one for the full picture: the vision, what it would answer, the capabilities and how much of each exists today." tone="warm">
        <ul className="mk-grid mk-grid--3">
          {CONCEPTS.map((c) => (
            <li key={c.slug} className="mk-tile mk-concept">
              <Logo src={LOGOS[c.logo]} size={144} />
              <p className="mk-tag">{c.wave}</p>
              <h3>{c.name}</h3>
              <p>{c.short}</p>
              <p className="mk-concept__value"><strong>Value:</strong> {c.value}</p>
              <CountChips concept={c} />
              <LinkButton icon={ArrowRight} to={conceptPath(c.slug)} variant="secondary" aria-label={`Read about ${c.name}`}>Read more</LinkButton>
            </li>
          ))}
        </ul>
      </Band>
      <Band id="nx-more" title="The whole picture">
        <Tabs label="The whole picture" tabs={[
          { label: 'How they connect', icon: Workflow, content: <Connect /> },
          { label: 'What they stand on', icon: Layers, content: <Foundation /> },
          { label: 'Delivery', icon: ListChecks, content: <Delivery /> },
          { label: 'Rules we keep', icon: BadgeCheck, content: <Rules /> },
        ]} />
      </Band>
      <Band id="nx-scrub" title="How this page was prepared" tone="info">
        <p>These pages come from an internal strategy roadmap. They keep its ideas and drop what a product page should not carry: named competitors, named people, market statistics without a source, sales slides and business-case formulae with no data behind them. Every capability is checked against what the demonstration really does, so a roadmap sentence never reads as a feature. Nothing here is a commitment, and all the figures in the demonstration are fictional.</p>
      </Band>
    </>
  )
}

/** A strip on the overview: the six logos, each a link, so a visitor sees the roadmap exists without leaving the page. */
export function NextTeaser() {
  return (
    <Band id="nx-teaser" title="Where it goes next" lead="Six proposed concepts, each labelled for what the demonstration can do today and what is still an idea.">
      <ul className="mk-teaser">
        {CONCEPTS.map((c) => (
          <li key={c.slug}>
            <Link to={conceptPath(c.slug)} className="mk-teaser__link"><Logo src={LOGOS[c.logo]} size={88} /><span>{c.name}</span></Link>
          </li>
        ))}
      </ul>
      <div className="row"><LinkButton icon={Rocket} to={sitePath(INSIGHTS_SITE, 'next')} variant="secondary">See what is next</LinkButton></div>
    </Band>
  )
}

function Connect() {
  const h = NEXT_HUB
  return (
    <>
      <h3 className="mk-h3">One lifecycle, six lenses</h3>
      <ol className="mk-chain">
        {h.lifecycle.map((l) => (
          <li key={l.step}><Link to={conceptPath(l.concept)}>{l.step}</Link></li>
        ))}
      </ol>
      <h3 className="mk-h3">Which question does each concept answer?</h3>
      <SiteTable caption="Business questions, the concept that answers them and the concepts that feed it" head={['Question', 'Answered by', 'Fed by']}
        rows={h.questions.map((q) => [q[0], conceptFor(q[1])?.name ?? q[1], q[2]])} />
    </>
  )
}

function Foundation() {
  const h = NEXT_HUB
  return (
    <>
      <h3 className="mk-h3">The three engines under every concept</h3>
      <ul className="mk-grid mk-grid--3">
        {h.foundation.map((f, i) => (
          <li key={f.title} className="mk-tile">
            <EngineLogo src={[mycroft, charts, winston][i]!} size={72} index={i} />
            <h3>{f.title}</h3>
            <p>{f.text}</p>
            <BuildBadge status={f.status} />
            <p className="muted">{f.today}</p>
          </li>
        ))}
      </ul>
      <h3 className="mk-h3">Shared services every concept would reuse</h3>
      <SiteTable caption="Shared services and how far each exists today" head={['Service', 'What it does', 'Status', 'Today']}
        rows={h.shared.map((s) => [s[0], s[1], s[2], s[3]])} />
    </>
  )
}

function Delivery() {
  const h = NEXT_HUB
  return (
    <>
      <h3 className="mk-h3">Delivered in waves</h3>
      <SiteTable caption="Delivery waves, their focus and the concepts in each" head={['Wave', 'Focus', 'Concepts', 'Why this order', 'Status']}
        rows={h.waves.map((w) => [w.wave, w.focus, w.concepts, w.why, w.status])} />
      <h3 className="mk-h3">Before anything is built</h3>
      <p>Each proposal would start only when all of these are true.</p>
      <Checklist items={h.conditions} />
    </>
  )
}

function Rules() {
  const h = NEXT_HUB
  return (
    <>
      <Tiles items={h.principles} />
      <h3 className="mk-h3">Always a human decision</h3>
      <p>Whatever the engines can prepare, these stay with people who are authorized to decide them.</p>
      <Checklist items={h.humanAuthority} />
      <h3 className="mk-h3">Governance</h3>
      <Tiles items={h.governance} />
    </>
  )
}

export function RoadmapCard({ cap }: { cap: Capability }) {
  return (
    <article className="mk-cap" aria-labelledby={`cap-${cap.key}-${cap.title.length}`}>
      <header className="mk-cap__head">
        <span className="mk-cap__key" aria-hidden="true">{cap.key}</span>
        <h3 id={`cap-${cap.key}-${cap.title.length}`}>{cap.title}</h3>
        <BuildBadge status={cap.status} />
      </header>
      <p className="mk-cap__lead">{cap.lead}</p>
      {cap.items.length > 0 && <ul className="mk-checks">{cap.items.map((i) => <li key={i}>{i}</li>)}</ul>}
      {cap.table && <SiteTable caption={cap.title} head={cap.table.head} rows={cap.table.rows} />}
      {cap.today && <p className="mk-cap__note mk-cap__note--today"><strong>In the demonstration today.</strong> {cap.today}</p>}
      {cap.missing && <p className="mk-cap__note"><strong>{cap.status === 'Proposed' ? 'Not built yet.' : 'Still to build.'}</strong> {cap.missing}</p>}
    </article>
  )
}

const Engines = ({ c }: { c: Concept }) => (
  <>
    <p>Each concept uses the same three engines. This is the part each one plays here.</p>
    <div className="mk-engines">
      {([['Mycroft: detects', mycroft, c.engine.mycroft, 'Proposed', 'Today the same watching is done by exception rules and Winston\'s briefing.'], ['Insight Charts: shows', charts, c.engine.charts, 'Built', 'The chart views already work on the app\'s own data.'], ['Winston: explains', winston, c.engine.winston, 'Built', 'For the areas the app covers. Read-only, with proposals you confirm.']] as const).map(([title, src, items, status, note], i) => (
        <section key={title} className="mk-engine">
          <EngineLogo src={src} size={144} index={i} />
          <h3>{title}</h3>
          <ul className="mk-checks">{items.map((i) => <li key={i}>{i}</li>)}</ul>
          <p className="mk-engine__note"><BuildBadge status={status} /><span className="muted">{note}</span></p>
        </section>
      ))}
    </div>
  </>
)

/** One concept, folded into tabs so the page stays readable and every panel still prints. */
export function ConceptPage() {
  const { slug } = useParams()
  const c = conceptFor(slug)
  if (!c) return <NotFound />
  const page: SitePage = { path: `next/${c.slug}`, label: c.name, title: c.name, summary: c.tagline }
  const prev = previousConcept(c.slug)
  const next = nextConcept(c.slug)
  return (
    <>
      <Hero page={page} pose="presenting" art={<img src={LOGOS[c.logo]} alt="" width={240} height={240} className="mk-hero__art mk-hero__art--logo" />}>
        <p className="mk-hero__body"><strong>{c.wave}</strong></p>
        <p className="mk-hero__body">{c.value}</p>
        <CountChips concept={c} />
      </Hero>
      <Band id="nx-status" title="What is real today" lead="Proposals on this page are labelled. Everything marked Built or Partly built is in the demonstration now, on synthetic data.">
        <BuildKey />
        <div className="row mk-tryrow">
          {c.tryAs.map((u) => <TryAs key={u} username={u} />)}
        </div>
      </Band>
      <Band id="nx-detail" title={c.name} tone="warm">
        <Tabs label={`${c.name} in detail`} tabs={[
          { label: 'Vision', icon: Compass, content: (
            <>
              {c.vision.map((p) => <p key={p} className="mk-lead">{p}</p>)}
              <Tiles items={c.disciplines} />
              <h3 className="mk-h3">Principles</h3>
              <Tiles items={c.principles} />
            </>) },
          { label: 'Questions', icon: BookOpen, content: (
            <>
              <h3 className="mk-h3">The problem</h3>
              <p className="mk-lead">{c.problem}</p>
              <h3 className="mk-h3">What it would answer</h3>
              <Checklist items={c.questions} />
            </>) },
          { label: 'Capabilities', icon: Target, content: (
            <>
              <p>{c.capabilities.length} capabilities, each labelled with how much of it exists today.</p>
              <div className="mk-caps">{c.capabilities.map((k) => <RoadmapCard key={k.key} cap={k} />)}</div>
              {c.autonomy && (
                <>
                  <h3 className="mk-h3">How much freedom an agent has</h3>
                  <SiteTable caption="Autonomy levels and what exists today" head={c.autonomy.head} rows={c.autonomy.rows} />
                </>
              )}
            </>) },
          { label: 'Three engines', icon: Radar, content: <Engines c={c} /> },
          { label: 'Example', icon: Workflow, content: (
            <>
              <h3 className="mk-h3">{c.workflow.title}</h3>
              <ol className="mk-seq">{c.workflow.steps.map((s, i) => <li key={i}><p>{s}</p></li>)}</ol>
              <p className="mk-quote">{c.workflow.takeaway}</p>
              <p className="muted">An illustration of the idea, not a recording of the demonstration.</p>
            </>) },
          { label: 'People and data', icon: Users, content: (
            <>
              <h3 className="mk-h3">Who would use it</h3>
              <ul className="mk-chips">{c.people.roles.map((r) => <li key={r}>{r}</li>)}</ul>
              <h3 className="mk-h3">Sources it would need</h3>
              <Checklist items={c.people.sources} />
              <h3 className="mk-h3">What it depends on</h3>
              <Checklist items={c.people.needs} />
            </>) },
          { label: 'Measures and delivery', icon: ChartColumn, content: (
            <>
              <h3 className="mk-h3">How success would be measured</h3>
              <Checklist items={c.measures} />
              <h3 className="mk-h3">Delivery path</h3>
              <SiteTable caption={`${c.name} delivery path`} head={['Stage', 'What', 'Status', 'Detail']} rows={c.delivery.map((d) => [d.stage, d.title, d.status, d.text])} />
            </>) },
        ]} />
      </Band>
      <Band id="nx-close" title="Where this leads">
        <p className="mk-lead">{c.closing}</p>
        <p className="muted">{SITE_PAGES.find((p) => p.path === 'value') ? 'To see what such a capability might be worth for your own portfolio, use the value calculator.' : ''}</p>
        <div className="row">
          <LinkButton icon={ArrowRight} to={sitePath(INSIGHTS_SITE, 'value')} variant="secondary">Value calculator</LinkButton>
        </div>
      </Band>
      <nav className="mk-next" aria-label="More concepts">
        <div className="mk-wrap mk-next__row">
          {prev ? <LinkButton icon={ArrowLeft} to={conceptPath(prev.slug)} variant="secondary">{prev.name}</LinkButton> : <LinkButton icon={ArrowLeft} to={sitePath(INSIGHTS_SITE, 'next')} variant="secondary">All six concepts</LinkButton>}
          {next ? <LinkButton icon={ArrowRight} to={conceptPath(next.slug)}>{next.name}</LinkButton> : <LinkButton icon={ArrowRight} to={sitePath(INSIGHTS_SITE, 'next')}>All six concepts</LinkButton>}
        </div>
      </nav>
    </>
  )
}
