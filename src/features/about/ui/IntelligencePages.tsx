import { LinkButton } from '../../../shared/ui/Button'
import { LogIn, Radar, MessageSquare } from '../../../shared/ui/icons'
import type { SitePage } from '../domain/content'
import { APP_INTELLIGENCE, APP_PROTECTIONS, INTELLIGENCE_DETAILS, INTELLIGENCE_FUTURE, INTELLIGENCE_NEXT, INTELLIGENCE_FIGURES, BENEFITS, COMMITMENTS, DATA_PROMISES, KINDS, LOOP } from '../domain/intelligence'
import { MYCROFT_AUTONOMY } from '../domain/engines'
import { INSIGHTS_SITE, sitePath } from '../domain/siteConfig'
import { DetailsView, NextView, SubPages } from './EnginePages'
import { Band, Checklist, Hero, PointGrid, SiteTable, StepList } from './Blocks'
import { HERO_LOGOS } from './heroLogos'

const SignIn = () => <div className="row"><LinkButton icon={LogIn} to="/sign-in" className="mk-hero__btn">Try it in the demo</LinkButton></div>

function Overview() {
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
      <Band id="in-apps" title="Across six apps, with care in proportion" lead="The more a person is exposed to the product, the more of it runs on rules they could read. A model is used in one place only.">
        <SiteTable caption="What each kind does in each app today" head={['App', 'Procedural', 'Fixed knowledge', 'Generative']} rows={APP_INTELLIGENCE.map((a) => [a.app, a.procedural, a.fixed, a.generative])} />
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

export function Intelligence({ page }: { page: SitePage }) {
  const details = <DetailsView name="Intelligence" blocks={INTELLIGENCE_DETAILS} intro="How it was designed, where each kind is used, how a person stays in control and how we know it works. Where a part is not finished it is labelled in What’s Next." />
  const next = (
    <NextView name="Intelligence" planned={INTELLIGENCE_NEXT} plannedLead="What the Mycroft and Winston plans still have to deliver, and where more generative help is expected to arrive."
      future={INTELLIGENCE_FUTURE} futureLead="Where the intelligence could go next, each idea keeping the limits above."
      extra={<><h3 className="mk-h3">How much freedom it has</h3><SiteTable caption={MYCROFT_AUTONOMY.caption} head={MYCROFT_AUTONOMY.head} rows={MYCROFT_AUTONOMY.rows} /></>} />
  )
  return (
    <>
      <Hero page={page} pose="idea" kicker="Intelligence" logo={HERO_LOGOS.intelligence}><SignIn /></Hero>
      <SubPages label="Intelligence sections" overview={<Overview />} details={details} next={next} />
    </>
  )
}
