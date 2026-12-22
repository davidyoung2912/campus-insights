import { LinkButton } from '../../../shared/ui/Button'
import { BookOpen, ChartColumn, Compass, LayoutGrid, ListOrdered, LogIn, MessageSquare, Rocket } from '../../../shared/ui/icons'
import { PhoneMenu } from '../../../shared/ui/PhoneMenu'
import type { SitePage } from '../domain/content'
import { MYCROFT_AUTONOMY, MYCROFT_DETAILS, MYCROFT_DOES, MYCROFT_FUTURE, MYCROFT_HUMAN, MYCROFT_LOOP, MYCROFT_NEXT, type DetailBlock } from '../domain/engines'
import type { Capability } from '../domain/next'
import { Band, Checklist, FaqList, Hero, PointGrid, SiteTable, StepList } from './Blocks'
import { HERO_LOGOS } from './heroLogos'
import { BuildKey, RoadmapCard } from './NextPages'
import { Tabs, type Tab } from './Tabs'
import { INSIGHTS_SITE, sitePath } from '../domain/siteConfig'

/** One section of a Details sub page. The parts draw in a fixed order so every engine reads the same way. */
function DetailSection({ b }: { b: DetailBlock }) {
  return (
    <section className="mk-detail" aria-labelledby={b.id}>
      <h3 id={b.id} className="mk-h3">{b.title}</h3>
      {b.lead && <p className="mk-lead">{b.lead}</p>}
      {b.paragraphs?.map((p) => <p key={p}>{p}</p>)}
      {b.steps && <StepList steps={b.steps} />}
      {b.tiles && <ul className="mk-grid mk-grid--3">{b.tiles.map((i) => <li key={i.title} className="mk-tile"><h4>{i.title}</h4><p>{i.text}</p></li>)}</ul>}
      {b.items && <Checklist items={b.items} />}
      {b.table && <SiteTable caption={b.table.caption} head={b.table.head} rows={b.table.rows} />}
      {b.faq && <FaqList items={b.faq} />}
      {b.note && <p className="mk-quote">{b.note}</p>}
    </section>
  )
}

/** The Details sub page: a row of jump links, then every section. */
export function DetailsView({ name, blocks, intro }: { name: string; blocks: readonly DetailBlock[]; intro: string }) {
  return (
    <Band id={`${name}-details`} title={`${name} in detail`} lead={intro}>
      <PhoneMenu label={`Sections about ${name}`} current="Jump to a section" icon={ListOrdered}>
        <ul className="mk-jumps" aria-label={`Sections about ${name}`}>
          {blocks.map((b) => <li key={b.id}><a className="chip" href={`#${b.id}`}>{b.title}</a></li>)}
        </ul>
      </PhoneMenu>
      {blocks.map((b) => <DetailSection key={b.id} b={b} />)}
    </Band>
  )
}

function Cards({ caps }: { caps: readonly Capability[] }) {
  return <div className="mk-caps">{caps.map((k) => <RoadmapCard key={k.key} cap={k} />)}</div>
}

/** What's Next: what the existing plans still have to deliver, then ideas that are in no plan yet. Both are labelled for how much exists. */
export function NextView({ name, planned, plannedLead, future, futureLead, extra }: { name: string; planned: readonly Capability[]; plannedLead: string; future: readonly Capability[]; futureLead: string; extra?: React.ReactNode }) {
  return (
    <>
      <Band id={`${name}-planned`} title="Planned and in progress" lead={plannedLead}>
        <BuildKey />
        <Cards caps={planned} />
        {extra}
      </Band>
      <Band id={`${name}-future`} tone="warm" title="Further ahead" lead={futureLead}>
        <p className="muted">None of these is in a plan yet. They are directions to choose between, each labelled Proposed, and each would keep the rules above: nothing decided by a model, nothing outside a person’s scope, nothing changed without a person confirming.</p>
        <Cards caps={future} />
      </Band>
    </>
  )
}

export function SubPages({ label, overview, details, next, examples }: { label: string; overview: React.ReactNode; details: React.ReactNode; next: React.ReactNode; examples?: React.ReactNode }) {
  const tabs: Tab[] = [{ label: 'Overview', icon: Compass, content: overview }, { label: 'Details', icon: BookOpen, content: details }]
  if (examples) tabs.push({ label: 'Examples', icon: LayoutGrid, content: examples })
  tabs.push({ label: 'What’s Next', icon: Rocket, content: next, accent: true })
  return <Tabs page label={label} tabs={tabs} />
}

const SignIn = () => <div className="row"><LinkButton icon={LogIn} to="/sign-in" className="mk-hero__btn">Try it in the demo</LinkButton></div>

export function Mycroft({ page }: { page: SitePage }) {
  const overview = (
    <>
      <Band id="my-sentence" title="In one sentence" lead="A change in the data is captured, checked by a rule, kept as a finding with its evidence, sent to the people who may see it, and watched until it recovers.">
        <StepList steps={MYCROFT_LOOP} />
      </Band>
      <Band id="my-does" tone="warm" title="What Mycroft does" lead="Mycroft watches, Winston helps, and the person decides.">
        <PointGrid points={MYCROFT_DOES} />
      </Band>
      <Band id="my-engines" title="One of three engines" lead="Mycroft detects, the charts show and Winston explains. Each has its own page.">
        <div className="row">
          <LinkButton icon={ChartColumn} to={sitePath(INSIGHTS_SITE, 'charts')} variant="secondary">Charts</LinkButton>
          <LinkButton icon={MessageSquare} to={sitePath(INSIGHTS_SITE, 'assistant')} variant="secondary">Winston</LinkButton>
        </div>
      </Band>
      <Band id="my-trust-short" tone="warm" title="Where it is honest about itself">
        <Checklist items={[
          'The demonstration’s change capture is a simulation of SQL Server change data capture, and every screen says so.',
          'Starting thresholds are untuned and flagged as such.',
          'A model, where used, explains and suggests. It never decides, and everything works without one.',
          'Autonomy stops at preparing a step for a person to confirm.',
        ]} />
      </Band>
    </>
  )
  const details = <DetailsView name="Mycroft" blocks={MYCROFT_DETAILS} intro="How it works, what it watches, how it was designed and how far it is meant to go. Where a part is not finished it is labelled in What’s Next." />
  const next = (
    <NextView name="Mycroft" planned={MYCROFT_NEXT} plannedLead="The build plan runs from the first monitors to a production path. These are the parts still to come."
      future={MYCROFT_FUTURE} futureLead="Where Mycroft could go once the plan is done."
      extra={<><h3 className="mk-h3">How much freedom Mycroft has</h3><SiteTable caption={MYCROFT_AUTONOMY.caption} head={MYCROFT_AUTONOMY.head} rows={MYCROFT_AUTONOMY.rows} /><h3 className="mk-h3">Always a human decision</h3><Checklist items={MYCROFT_HUMAN} /></>} />
  )
  return (
    <>
      <Hero page={page} pose="idea" kicker="Mycroft" logo={HERO_LOGOS.mycroft}><SignIn /></Hero>
      <SubPages label="Mycroft sections" overview={overview} details={details} next={next} />
    </>
  )
}
