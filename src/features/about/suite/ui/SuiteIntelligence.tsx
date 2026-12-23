import { CHOOSE_ORDER, PRODUCTS } from '../../../../shared/product/product'
import { Compass, Layers, BookOpen, Rocket, ShieldCheck } from '../../../../shared/ui/icons'
import { APP_PLANS } from '../../domain/agents'
import type { SitePage } from '../../domain/content'
import { AppLinks, Cards } from '../../ui/AgentViews'
import { Band, Checklist, FaqList, Hero, SiteTable, StepList } from '../../ui/Blocks'
import { bySection } from '../../domain/appGroups'
import { HERO_LOGOS } from '../../ui/heroLogos'
import { LinkButton } from '../../../../shared/ui/Button'
import { BuiltDetails, BuiltNext, BuiltOverview } from '../../ui/IntelligencePages'
import { Tabs } from '../../ui/Tabs'
import { SUITE_APPROVALS, SUITE_FAIRNESS, SUITE_FAQ, SUITE_FIRST, SUITE_FLOW, SUITE_GOALS, SUITE_JOURNEYS, SUITE_NOW, SUITE_PRINCIPLES, SUITE_PROVING, SUITE_REACH, SUITE_WHY, SUITE_WHY_LEAD } from '../domain/intelligence'

function Why() {
  return (
    <>
      <Band id="si-why" title="Why add intelligence to Campus One" lead={SUITE_WHY_LEAD}>
        {SUITE_WHY.map((p) => <p key={p} className="mk-prose">{p}</p>)}
      </Band>
      <Band id="si-goals" tone="warm" title="What it is for" lead="Five goals. Anything that serves none of them does not get built.">
        <Cards items={SUITE_GOALS} />
      </Band>
      <Band id="si-flow" title="From a change to a useful step" lead="The same path in every app. A conversation is only one way in.">
        <StepList steps={SUITE_FLOW} />
      </Band>
      <Band id="si-now" title="Already true today" lead="These run in Campus Insights now, each keeping the principles.">
        <Cards items={SUITE_NOW} />
        <div className="row"><LinkButton icon={Rocket} to="/one/work" variant="secondary">What you can do</LinkButton></div>
      </Band>
      <Band id="si-first" tone="warm" title="Where we would start" lead="Prove it on a few things that matter before adding more. Trusted agents beat a long list.">
        <StepList steps={SUITE_FIRST} />
      </Band>
    </>
  )
}

function Principles() {
  return (
    <>
      <Band id="si-principles" title="Design principles" lead="Twelve rules every agent in every app must keep, and the reason for each.">
        <ul className="mk-grid mk-grid--3">{SUITE_PRINCIPLES.map((p) => <li key={p.title} className="mk-tile"><h3>{p.title}</h3><p>{p.text}</p><p className="muted"><strong>Why:</strong> {p.because}</p></li>)}</ul>
      </Band>
      <Band id="si-reach" tone="warm" title="How far it may go" lead="Most of the value is in explaining and preparing. The last row is not a setting anyone can switch on.">
        <SiteTable caption={SUITE_REACH.caption} head={SUITE_REACH.head} rows={SUITE_REACH.rows} />
        <h3 className="mk-h3">Always needs an authorized person</h3>
        <Checklist items={SUITE_APPROVALS} />
      </Band>
      <Band id="si-fair" title="Fairness, privacy and safety" lead="The people most affected are often the ones with the least say, so the protections are explicit.">
        <Cards items={SUITE_FAIRNESS} />
      </Band>
      <Band id="si-prove" tone="warm" title="How trust is earned" lead="Intelligence is judged like any other investment.">
        <Cards items={SUITE_PROVING} />
      </Band>
    </>
  )
}

function Apps() {
  return (
    <>
      <Band id="si-apps" title="Tailored to each app" lead="Each app has its own people and its own risks, so each has its own agents. Open one to read them in full.">
        {bySection(CHOOSE_ORDER, (id) => id).map((g) => (
          <div key={g.id}>
            <h3 className="mk-h3">{g.title}</h3>
            <SiteTable caption={'What intelligence is for in each app, and its agents: ' + g.title} head={['App', 'What it is for', 'Proposed agents']} rows={g.items.map((id) => [PRODUCTS[id].name, APP_PLANS[id].headline, APP_PLANS[id].agents.map((a) => a.name).join(', ')])} />
            <p>Read each proposal:</p>
            <AppLinks ids={g.items} />
          </div>
        ))}
      </Band>
      <Band id="si-journeys" tone="warm" title="Journeys no single app could do" lead="This is where a connected suite earns its keep. Each hand-off is a tracked step, not agents chatting to one another.">
        <ul className="mk-grid mk-grid--3">{SUITE_JOURNEYS.map((j) => <li key={j.title} className="mk-tile"><h3>{j.title}</h3><p>{j.text}</p><ol>{j.steps.map((s) => <li key={s}>{s}</li>)}</ol></li>)}</ul>
      </Band>
      <Band id="si-faq" title="Questions people ask">
        <FaqList items={SUITE_FAQ} />
      </Band>
    </>
  )
}

/** The Campus One Intelligence page: the rationale and principles for the whole suite, then what Campus Insights has built today. */
export function SuiteIntelligence({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="idea" kicker="Campus One · Intelligence" logo={HERO_LOGOS.intelligence} />
      <Tabs page label="Intelligence sections" tabs={[
        { label: 'Why', icon: Compass, content: <Why /> },
        { label: 'Principles', icon: ShieldCheck, content: <Principles /> },
        { label: 'Across the apps', icon: Layers, content: <Apps /> },
        { label: 'Built today', icon: BookOpen, content: <><BuiltOverview /><BuiltDetails /></> },
        { label: 'What’s Next', icon: Rocket, content: <BuiltNext />, accent: true },
      ]} />
    </>
  )
}
