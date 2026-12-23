import { Link } from 'react-router'
import { PRODUCTS, type ProductId } from '../../../shared/product/product'
import { BookOpen, Bot, LogIn, ShieldCheck, Users } from '../../../shared/ui/icons'
import { LinkButton } from '../../../shared/ui/Button'
import { APP_PLANS } from '../domain/agents'
import { REACHES, REACH_MEANING, type Agent, type AppPlan, type Card } from '../domain/agents/types'
import type { SitePage } from '../domain/content'
import { Band, Checklist, FaqList, Hero, SiteTable } from './Blocks'
import { HERO_LOGOS } from './heroLogos'
import { BuildBadge, BuildKey } from './NextPages'
import { Tabs } from './Tabs'

export function Cards({ items }: { items: readonly Card[] }) {
  return <ul className="mk-grid mk-grid--3">{items.map((c) => <li key={c.title} className="mk-tile"><h3>{c.title}</h3><p>{c.text}</p></li>)}</ul>
}

function AgentCard({ a }: { a: Agent }) {
  return (
    <article className="mk-agent" aria-labelledby={'agent-' + a.key} id={'agent-' + a.key + '-card'}>
      <header>
        <h3 id={'agent-' + a.key}>{a.name}</h3>
        <BuildBadge status={a.status} />
      </header>
      <p className="mk-tile__lead">{a.role}</p>
      <dl>
        <dt>Who it helps</dt><dd>{a.helps}</dd>
        <dt>When it steps in</dt><dd>{a.wakes}</dd>
      </dl>
      <h4>What it does</h4>
      <ul className="mk-checks">{a.does.map((x) => <li key={x}>{x}</li>)}</ul>
      <dl>
        <dt>What you get</dt><dd>{a.hands}</dd>
        <dt>Why it matters</dt><dd>{a.value}</dd>
        <dt>How far it goes</dt><dd><strong>{a.reach}.</strong> {REACH_MEANING[a.reach]}</dd>
        <dt>It never</dt><dd>{a.never}</dd>
        {a.today && <><dt>Today</dt><dd>{a.today}</dd></>}
      </dl>
    </article>
  )
}

/** Every agent of one app: the count, a jump list and a card each. */
export function AgentRoster({ app, plan }: { app: string; plan: AppPlan }) {
  const count = (s: Agent['status']) => plan.agents.filter((a) => a.status === s).length
  return (
    <Band id="ag-roster" title={'The agents proposed for ' + app} lead={plan.agents.length + ' specialists: ' + count('Partly built') + ' with a foundation you can open today, ' + count('Proposed') + ' still ideas. Each has one job, and a line it does not cross.'}>
      <BuildKey />
      <ul className="mk-jumps" aria-label="Jump to an agent">
        {plan.agents.map((a) => <li key={a.key}><a className="chip" href={'#agent-' + a.key + '-card'}><Bot aria-hidden="true" focusable="false" className="btn__icon" />{a.name}</a></li>)}
      </ul>
      <div className="mk-agents">{plan.agents.map((a) => <AgentCard key={a.key} a={a} />)}</div>
      <h3 className="mk-h3">What “how far it goes” means</h3>
      <SiteTable caption="How far an agent may go" head={['Level', 'Meaning']} rows={REACHES.map((r) => [r, REACH_MEANING[r]])} />
    </Band>
  )
}

function Why({ app, plan }: { app: string; plan: AppPlan }) {
  return (
    <>
      <Band id="ag-why" title={'Why ' + app + ' benefits'} lead={plan.lead}>
        {plan.why.map((p) => <p key={p} className="mk-prose">{p}</p>)}
      </Band>
      <Band id="ag-tailored" tone="warm" title={'Shaped for ' + app} lead="The same foundation everywhere, tuned to these people, this work and these risks.">
        <Cards items={plan.tailored} />
      </Band>
      <Band id="ag-moments" title="Before and after" lead="Illustrations of the difference it is meant to make. They describe the proposal, not a measured result.">
        <SiteTable caption="The same moment without and with intelligence" head={['The moment', 'Without it', 'With it']} rows={plan.moments.map((m) => [m.title, m.before, m.after])} />
      </Band>
      <Band id="ag-connects" tone="warm" title="How it works with the other apps" lead="Each hand-off carries only what the receiving app is allowed to see.">
        <Cards items={plan.connects} />
      </Band>
    </>
  )
}

function Limits({ plan }: { plan: AppPlan }) {
  return (
    <>
      <Band id="ag-never" title="What it will never do" lead="These are limits to be built into the product, not good intentions.">
        <Checklist items={plan.never} />
      </Band>
      <Band id="ag-rollout" tone="warm" title="How we would introduce it" lead="Safest and most useful first, each step earning the next.">
        <Cards items={plan.rollout} />
      </Band>
      <Band id="ag-measures" title="How we would know it is worth it" lead="A goal, the number that shows it and the number that must not get worse.">
        <SiteTable caption="Goals, measures and guardrails" head={['Goal', 'Measure', 'Guardrail']} rows={plan.measures.map((m) => [m.goal, m.measure, m.guardrail])} />
      </Band>
      <Band id="ag-faq" tone="warm" title="Questions people ask">
        <FaqList items={plan.faq} />
      </Band>
    </>
  )
}

/** The Intelligence page of an app other than Campus Insights, which has its own built intelligence to show as well. */
export function AppIntelligencePage({ id, page }: { id: ProductId; page: SitePage }) {
  const app = PRODUCTS[id].name
  const plan = APP_PLANS[id]
  return (
    <>
      <Hero page={page} pose="idea" kicker={app + ' · Intelligence'} logo={HERO_LOGOS.intelligence}>
        <p className="mk-hero__lead">A proposal.</p>
        <p className="mk-hero__link"><Link to="/one/intelligence">See how intelligence works across Campus One</Link></p>
      </Hero>
      <Tabs page label="Intelligence sections" tabs={[
        { label: 'Why and how', icon: BookOpen, content: <Why app={app} plan={plan} /> },
        { label: 'The agents', icon: Users, content: <AgentRoster app={app} plan={plan} /> },
        { label: 'Limits and value', icon: ShieldCheck, content: <Limits plan={plan} /> },
      ]} />
    </>
  )
}

/** A short link row from a suite page to each app's Intelligence page. */
export function AppLinks({ ids }: { ids: readonly ProductId[] }) {
  return <div className="row">{ids.map((id) => <LinkButton key={id} icon={LogIn} to={PRODUCTS[id].aboutPath + '/intelligence'} variant="secondary">{PRODUCTS[id].name}</LinkButton>)}</div>
}
