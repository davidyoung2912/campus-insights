import { LinkButton } from '../../../shared/ui/Button'
import { Layers, LogIn, Radar, Sparkles } from '../../../shared/ui/icons'
import type { SitePage } from '../domain/content'
import { BENEFITS, CONDUCT, DIVISION, DOORS, ENTRATA_DETAILS, ENTRATA_FUTURE, ENTRATA_NEXT, FLOW, GATES, GUARDRAILS, POSITION, SOURCES, TODAY } from '../domain/entrata'
import { INSIGHTS_SITE, sitePath } from '../domain/siteConfig'
import { DetailsView, NextView, SubPages } from './EnginePages'
import { Band, Checklist, Hero, PointGrid, SiteTable } from './Blocks'
import { HERO_LOGOS } from './heroLogos'

const SignIn = () => <div className="row"><LinkButton icon={LogIn} to="/sign-in" className="mk-hero__btn">Try it in the demo</LinkButton></div>

/** The path from the system of record to a person, as a row of linked stages. */
function FlowDiagram() {
  return (
    <ol className="mk-flow" aria-label="From Entrata to a person">
      {FLOW.map((n, i) => <li key={n.title} className="mk-flow__node"><span className="mk-flow__n" aria-hidden="true">{i + 1}</span><h4>{n.title}</h4><p>{n.text}</p></li>)}
    </ol>
  )
}

function Overview() {
  return (
    <>
      <Band id="en-position" title="Our position" lead="Campus Insights is designed to make an Entrata investment worth more, not to stand in its way.">
        <ul className="mk-grid">
          {POSITION.map((p) => <li key={p.title} className="mk-tile"><h3>{p.title}</h3><p>{p.text}</p></li>)}
        </ul>
      </Band>
      <Band id="en-labour" tone="warm" title="Each does what it does best" lead="A clear line between the system that records the business and the layer that helps people run it.">
        <SiteTable caption={DIVISION.caption} head={DIVISION.head} rows={DIVISION.rows} />
      </Band>
      <Band id="en-doors" title="Five ways in, and we plan to use all of them" lead="From reports and exports, through the API, webhooks and Data Direct, up to Data Share on Snowflake. Where a customer holds a route, we want to use it well.">
        <ul className="mk-grid mk-grid--3">
          {DOORS.map((d, i) => (
            <li key={d.name} className="mk-tile">
              <p className="mk-tag">Door {i + 1}: {d.tag}</p>
              <h3>{d.name}</h3>
              <p>{d.text}</p>
              <p className="muted">How we would use it: {d.use}</p>
            </li>
          ))}
        </ul>
      </Band>
      <Band id="en-flow" tone="warm" title="From the record to the decision" lead="One careful path, with a person at the end of it.">
        <FlowDiagram />
        <p className="muted">Approved actions travel back the other way, through Entrata’s supported interfaces, only after a person confirms. The first version writes nothing to Entrata.</p>
      </Band>
      <Band id="en-benefits" title="What it brings" lead="The upside, for the people who run the portfolio and for the system they already rely on.">
        <PointGrid points={BENEFITS} />
      </Band>
      <Band id="en-conduct" tone="warm" title="How we will behave as a guest" lead="Commitments, not aspirations. Each is something the design enforces.">
        <Checklist items={CONDUCT} />
      </Band>
      <Band id="en-today" title="Where it stands today" lead="Honest and specific: the demonstration never connects to a real system, but the receiving end is built.">
        <ul className="mk-grid mk-grid--3">
          {TODAY.map((t) => <li key={t.title} className="mk-tile"><h3>{t.title}</h3><p>{t.text}</p></li>)}
        </ul>
        <p className="mk-quote">The Entrata connection itself is a plan, labelled Proposed in What’s Next, to be agreed with the customer and with Entrata.</p>
        <div className="row">
          <LinkButton icon={Layers} to={sitePath(INSIGHTS_SITE, 'architecture')} variant="secondary">Architecture</LinkButton>
          <LinkButton icon={Sparkles} to={sitePath(INSIGHTS_SITE, 'intelligence')} variant="secondary">Intelligence</LinkButton>
          <LinkButton icon={Radar} to={sitePath(INSIGHTS_SITE, 'mycroft')} variant="secondary">Mycroft</LinkButton>
        </div>
      </Band>
    </>
  )
}

function Sources() {
  return (
    <Band id="en-sources" tone="warm" title="Sources" lead="Public material from Entrata and Snowflake, as read on 11 December 2026. Always check the current version, and the customer’s own agreement, before relying on any of it.">
      <ul className="mk-list">
        {SOURCES.map((s) => <li key={s.href}><a href={s.href} target="_blank" rel="noopener noreferrer">{s.label}</a></li>)}
      </ul>
    </Band>
  )
}

export function Entrata({ page }: { page: SitePage }) {
  const details = (
    <>
      <DetailsView name="Entrata" blocks={ENTRATA_DETAILS} intro="The doors, the API, the budgets, the pipeline, the questions we will ask and the proof we will run. Everything about Entrata comes from its public material, and every customer-specific fact is something to confirm." />
      <Sources />
    </>
  )
  const next = (
    <NextView name="Entrata" planned={ENTRATA_NEXT} plannedLead="The path from a conversation to a working connection. Parts of the receiving end exist; the connection to Entrata does not yet."
      future={ENTRATA_FUTURE} futureLead="Where working alongside Entrata could go once the connection is proven."
      extra={<><h3 className="mk-h3">The decisions along the way</h3><SiteTable caption={GATES.caption} head={GATES.head} rows={GATES.rows} /><h3 className="mk-h3">Guardrails we keep</h3><Checklist items={GUARDRAILS} /></>} />
  )
  return (
    <>
      <Hero page={page} pose="thumbs-up" kicker="Entrata" logo={HERO_LOGOS.entrata}><SignIn /></Hero>
      <SubPages label="Entrata sections" overview={<Overview />} details={details} next={next} />
    </>
  )
}
