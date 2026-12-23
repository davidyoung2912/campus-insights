import { Link } from 'react-router'
import { PRODUCTS, type ProductId } from '../../../shared/product/product'
import { BookOpen, Handshake, Rocket, ShieldCheck, Users, Workflow } from '../../../shared/ui/icons'
import { COLLAB_PLANS } from '../domain/collaboration'
import { COLLAB_FUTURE } from '../domain/future/collaboration'
import { FutureBands } from './FutureBands'
import type { CollabPlan, Theme, Walkthrough } from '../domain/collaboration/types'
import type { SitePage } from '../domain/content'
import { Cards } from './AgentViews'
import { Band, Checklist, FaqList, Hero, SiteTable, StepList } from './Blocks'
import { HERO_LOGOS } from './heroLogos'
import { BuildBadge, BuildKey } from './NextPages'
import { Tabs } from './Tabs'

export function ThemeBand({ t, tone }: { t: Theme; tone?: 'warm' }) {
  return (
    <Band id={'co-' + t.id} title={t.title} lead={t.lead} tone={tone}>
      <ul className="mk-agents">
        {t.ways.map((w) => (
          <li key={w.title} className="mk-agent">
            <header><h3>{w.title}</h3><BuildBadge status={w.status} /></header>
            <p>{w.text}</p>
            <ul className="mk-checks">{w.points.map((p) => <li key={p}>{p}</li>)}</ul>
          </li>
        ))}
      </ul>
    </Band>
  )
}

export function WalkBands({ items }: { items: readonly Walkthrough[] }) {
  return <>{items.map((w, i) => (
    <Band key={w.title} id={'co-walk-' + i} title={w.title} lead={w.lead} tone={i % 2 ? 'warm' : undefined}>
      <StepList steps={w.steps} />
    </Band>
  ))}</>
}

function Overview({ app, plan }: { app: string; plan: CollabPlan }) {
  return (
    <>
      <Band id="co-why" title={'Why working together matters in ' + app} lead={plan.lead}>
        <Checklist items={plan.why} />
      </Band>
      <Band id="co-principles" tone="warm" title="What we hold to">
        <Cards items={plan.principles} />
      </Band>
      <Band id="co-moments" title="The same moment, two ways" lead="Illustrative situations with fictional people and places.">
        <SiteTable caption="The same moment with the usual tools and here" head={['The moment', 'With the usual tools', 'Here']} rows={plan.moments.map((m) => [m.title, m.before, m.after])} />
      </Band>
    </>
  )
}

function Who({ app, plan }: { app: string; plan: CollabPlan }) {
  return (
    <>
      <Band id="co-links" title="Who you work with" lead={'What passes between ' + app + ' and everyone beside it, how it travels, and what stays where it is.'}>
        <SiteTable caption="Who works with whom, what crosses and what never does" head={['With', 'What crosses', 'How', 'What never crosses']} rows={plan.links.map((l) => [l.with, l.crosses, l.how, l.never])} />
      </Band>
      <Band id="co-people" tone="warm" title="What each person gets">
        <Cards items={plan.people} />
      </Band>
    </>
  )
}

/** The Collaboration page of one app. Campus One tells the suite-wide version (suite/ui/SuiteCollaboration.tsx). */
export function AppCollaborationPage({ id, page }: { id: ProductId; page: SitePage }) {
  const app = PRODUCTS[id].name
  const plan = COLLAB_PLANS[id]
  return (
    <>
      <Hero page={page} pose="presenting" kicker={app + ' · Collaboration'} logo={HERO_LOGOS.collaboration}>
        <p className="mk-hero__lead">Working together is part of Campus One.</p>
        <p className="mk-hero__link"><Link to="/one/collaboration">See how it works across the whole suite</Link></p>
      </Hero>
      <Tabs page label="Collaboration sections" tabs={[
        { label: 'Overview', icon: Handshake, content: <Overview app={app} plan={plan} /> },
        { label: 'What You Can Do', icon: BookOpen, content: <><Band id="co-key" title={'How people work together in ' + app} lead="Each card says how far it has got."><BuildKey /></Band>{plan.themes.map((t, i) => <ThemeBand key={t.id} t={t} tone={i % 2 ? 'warm' : undefined} />)}</> },
        { label: 'Walkthroughs', icon: Workflow, content: <WalkBands items={plan.walkthroughs} /> },
        { label: 'Who You Work With', icon: Users, content: <Who app={app} plan={plan} /> },
        { label: 'Safeguards', icon: ShieldCheck, content: <Band id="co-safe" title="The limits that keep it trustworthy" lead="Working together never widens what anyone may see."><Checklist items={plan.safeguards} /></Band> },
        {
          label: "What's Next", icon: Rocket, content: (
            <>
              <Band id="co-next" title="Still to come" lead="Labelled against what the demonstration does today.">
                <BuildKey />
                <ul className="mk-grid mk-grid--3">{plan.next.map((n) => <li key={n.title} className="mk-tile"><BuildBadge status={n.status} /><h3>{n.title}</h3><p>{n.text}</p></li>)}</ul>
              </Band>
              <FutureBands id="co-future" title={'Where working together could take ' + app} plan={COLLAB_FUTURE[id]} />
              <Band id="co-faq" tone="warm" title="Questions people ask"><FaqList items={plan.faq} /></Band>
            </>
          ),
        },
      ]} />
    </>
  )
}
