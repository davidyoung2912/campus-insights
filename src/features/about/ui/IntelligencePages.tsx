import { LinkButton } from '../../../shared/ui/Button'
import { BookOpen, Compass, LogIn, Radar, MessageSquare, Rocket, Users } from '../../../shared/ui/icons'
import { INSIGHTS_PLAN } from '../domain/agents/insights'
import { AgentRoster, Cards } from './AgentViews'
import { Tabs } from './Tabs'
import type { SitePage } from '../domain/content'
import { APP_INTELLIGENCE, APP_PROTECTIONS, INTELLIGENCE_DETAILS, INTELLIGENCE_FUTURE, INTELLIGENCE_NEXT, INTELLIGENCE_FIGURES, BENEFITS, COMMITMENTS, DATA_PROMISES, KINDS, LOOP } from '../domain/intelligence'
import { MYCROFT_AUTONOMY } from '../domain/engines'
import { INSIGHTS_SITE, sitePath } from '../domain/siteConfig'
import { DetailsView, NextView } from './EnginePages'
import { Band, Checklist, Hero, PointGrid, SiteTable, StepList } from './Blocks'
import { appByName, bySection } from '../domain/appGroups'
import { HERO_LOGOS } from './heroLogos'

const SignIn = () => <div className="row"><LinkButton icon={LogIn} to="/sign-in" className="mk-hero__btn">Try it in the demo</LinkButton></div>

export function BuiltOverview() {
  return (
    <>
      <Band id="in-sentence" title="In one sentence" lead="Intelligence finds the problem, explains it, prepares the fix and waits for you.">
        <p className="mk-lead">Campus Insights uses software intelligence the way a very good chief of staff would: it watches everything, reads the small print, drafts the follow-up and brings you the decision. It never makes the decision.</p>
        <StepList steps={LOOP} />
      </Band>
      <Band id="in-numbers" title="At a glance" lead="Counted from the code. A test fails if any figure here runs ahead of what is built.">
        <ul className="mk-figs">
          {INTELLIGENCE_FIGURES.map((f) => (
            <li key={f.label} className="mk-fig"><span className="mk-fig__v">{f.value}</span><span className="mk-fig__l">{f.label}</span><span className="mk-fig__n">{f.note}</span></li>
          ))}
        </ul>
      </Band>
      <Band id="in-kinds" tone="warm" title="Three kinds, each where it is strongest" lead="The right tool for each job, rather than one tool for every job.">
        <ul className="mk-grid mk-grid--3">
          {KINDS.map((k) => (
            <li key={k.name} className="mk-tile">
              <h3>{k.name}</h3>
              <p className="mk-tag">{k.tag}</p>
              <p>{k.text}</p>
              <ul className="mk-list">{k.used.map((u) => <li key={u}>{u}</li>)}</ul>
              <p className="muted">You see it in: {k.seen}</p>
            </li>
          ))}
        </ul>
      </Band>
      <Band id="in-apps" title="Across eleven apps, with care in proportion" lead="The more a person is exposed to the product, the more of it runs on rules they could read. A model is used in one place only.">
        {bySection(APP_INTELLIGENCE, (a) => appByName(a.app)).map((g) => (
          <div key={g.id}>
            <h3 className="mk-h3">{g.title}</h3>
            <SiteTable caption={'What each kind does in each app today: ' + g.title} head={['App', 'Procedural', 'Fixed knowledge', 'Generative']} rows={g.items.map((a) => [a.app, a.procedural, a.fixed, a.generative])} />
          </div>
        ))}
        <h3 className="mk-h3">Protections written as code</h3>
        <ul className="mk-grid mk-grid--3">{APP_PROTECTIONS.slice(0, 6).map((t) => <li key={t.title} className="mk-tile"><h4>{t.title}</h4><p>{t.text}</p></li>)}</ul>
      </Band>
      <Band id="in-benefits" tone="warm" title="What it gives you" lead="The benefits are the point. This is what the intelligence is for.">
        <PointGrid points={BENEFITS} />
      </Band>
      <Band id="in-data" title="Your data stays yours" lead="Personal details, company-internal material and secrets are kept away from the model by how the product is built. The full account is under Details.">
        <Checklist items={DATA_PROMISES} />
      </Band>
      <Band id="in-power" tone="warm" title="Great power, used responsibly" lead="The more capable the intelligence, the firmer the limits. These are built in, not promised.">
        <Checklist items={COMMITMENTS} />
        <p className="mk-quote">The person is always in control. The intelligence prepares; people decide.</p>
      </Band>
      <Band id="in-engines" title="Meet the two who do the work" lead="Mycroft watches and Winston helps. Each has its own page.">
        <div className="row">
          <LinkButton icon={Radar} to={sitePath(INSIGHTS_SITE, 'mycroft')} variant="secondary">Mycroft</LinkButton>
          <LinkButton icon={MessageSquare} to={sitePath(INSIGHTS_SITE, 'assistant')} variant="secondary">Winston</LinkButton>
        </div>
      </Band>
    </>
  )
}

/** The parts of what is built, shared with the Campus One page. */
export function BuiltDetails() {
  return <DetailsView name="Intelligence" blocks={INTELLIGENCE_DETAILS} intro="How it was designed, where each kind is used, how a person stays in control and how we know it works. Where a part is not finished it is labelled in What’s Next." />
}

export function BuiltNext() {
  return (
    <NextView name="Intelligence" planned={INTELLIGENCE_NEXT} plannedLead="What the Mycroft and Winston plans still have to deliver, and where more generative help is expected to arrive."
      future={INTELLIGENCE_FUTURE} futureLead="Where the intelligence could go next, each idea keeping the limits above."
      extra={<><h3 className="mk-h3">How much freedom it has</h3><SiteTable caption={MYCROFT_AUTONOMY.caption} head={MYCROFT_AUTONOMY.head} rows={MYCROFT_AUTONOMY.rows} /></>} />
  )
}

export function Intelligence({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="idea" kicker="Intelligence" logo={HERO_LOGOS.intelligence}><SignIn /></Hero>
      <Tabs page label="Intelligence sections" tabs={[
        { label: 'Overview', icon: Compass, content: <BuiltOverview /> },
        { label: 'The agents', icon: Users, content: <><Band id="in-tailored" title="Shaped for Campus Insights" lead={INSIGHTS_PLAN.lead}>{INSIGHTS_PLAN.why.map((p) => <p key={p} className="mk-prose">{p}</p>)}<Cards items={INSIGHTS_PLAN.tailored} /></Band><Band id="in-moments" tone="warm" title="Before and after" lead="Illustrations of the difference it is meant to make, not measured results."><SiteTable caption="The same moment without and with the specialists" head={['The moment', 'Without', 'With']} rows={INSIGHTS_PLAN.moments.map((m) => [m.title, m.before, m.after])} /></Band><AgentRoster app="Campus Insights" plan={INSIGHTS_PLAN} /></> },
        { label: 'Details', icon: BookOpen, content: <BuiltDetails /> },
        { label: 'What’s Next', icon: Rocket, content: <BuiltNext />, accent: true },
      ]} />
    </>
  )
}
