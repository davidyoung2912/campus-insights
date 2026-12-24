import { Link } from 'react-router'
import { PRODUCTS, type ProductId } from '../../../shared/product/product'
import { BookOpen, LayoutGrid, PencilRuler, Rocket, ShieldCheck, Users, Workflow } from '../../../shared/ui/icons'
import { TOOL_PLANS } from '../domain/tools'
import { TOOL_CATALOGUES } from '../domain/tools/catalogue.gen'
import { TOOL_COUNTS, TOOL_TOTAL } from '../domain/tools/counts.gen'
import type { DirectionKey, ToolPlan } from '../domain/tools/types'
import type { SitePage } from '../domain/content'
import { Cards } from './AgentViews'
import { Band, Checklist, FaqList, Hero, SiteTable } from './Blocks'
import { ThemeBand, WalkBands } from './CollaborationViews'
import { HERO_LOGOS } from './heroLogos'
import { BedsToTargetPreview } from './Interactive'
import { BuildBadge, BuildKey } from './NextPages'
import { Tabs } from './Tabs'
import { ToolCatalogueBrowser } from './ToolCatalogueBrowser'

export interface Figure { value: number | string; label: string }

export function Figures({ items }: { items: readonly Figure[] }) {
  return <ul className="mk-grid mk-grid--3">{items.map((f) => <li key={f.label} className="mk-tile"><p className="mk-figure"><strong>{f.value}</strong></p><p>{f.label}</p></li>)}</ul>
}

const DIRECTION_NAMES: Readonly<Record<DirectionKey, string>> = {
  helper: 'Your helper inside the drawer', mycroft: 'Mycroft behind the tools', context: 'More of the context, already in hand',
  action: 'Act from the result', navigation: 'Take me there', interaction: 'Tools you can work with',
}

export function Directions({ directions }: { directions: ToolPlan['directions'] }) {
  return (
    <>
      <Band id="tl-ideas" title="Where the drawer could go" lead="Six directions for making each tool do more. These are design ideas: none is scheduled or promised."><BuildKey /></Band>
      {directions.map((t, i) => <ThemeBand key={t.id} t={{ ...t, id: 'dir-' + t.id, title: DIRECTION_NAMES[t.id] + ': ' + t.title }} tone={i % 2 ? undefined : 'warm'} />)}
    </>
  )
}

function Overview({ id, app, plan }: { id: ProductId; app: string; plan: ToolPlan }) {
  const shelves = TOOL_CATALOGUES[id]
  return (
    <>
      <Band id="tl-numbers" title={TOOL_COUNTS[id] + ' tools at your fingertips'} lead={plan.lead}>
        <Figures items={[
          { value: TOOL_COUNTS[id], label: 'different tools in the ' + app + ' drawer' },
          ...shelves.map((s) => ({ value: s.tools.length, label: s.title })),
          { value: TOOL_TOTAL, label: 'across the whole of Campus One' },
        ]} />
        <p className="muted">What you are offered depends on the page you are on and what your account may see. Nobody is shown all of them at once.</p>
      </Band>
      {id === 'insights' && <Band id="tl-try" title="Try one" lead="Drag the sliders and watch the working change."><BedsToTargetPreview /></Band>}
      <Band id="tl-why" tone="warm" title={'Why the drawer matters in ' + app}><Checklist items={plan.why} /></Band>
      <Band id="tl-principles" title="What we hold to"><Cards items={plan.principles} /></Band>
      <Band id="tl-moments" tone="warm" title="The same moment, two ways" lead="Illustrative situations with fictional people and places.">
        <SiteTable caption="The same moment with the usual tools and with the drawer" head={['The moment', 'With the usual tools', 'With the drawer']} rows={plan.moments.map((m) => [m.title, m.before, m.after])} />
      </Band>
    </>
  )
}

function InTheDrawer({ app, plan }: { app: string; plan: ToolPlan }) {
  return (
    <>
      <Band id="tl-drawer" title={'How the drawer works in ' + app} lead={app === PRODUCTS.insights.name ? 'Open it from the top bar, the Workbench or Alt+T.' : 'Open it from the top bar, the tab on the right edge, or Alt+T.'}><Cards items={plan.drawer} /></Band>
      <Band id="tl-key" tone="warm" title="What you can do with it" lead="Each card says how far it has got."><BuildKey /></Band>
      {plan.themes.map((t, i) => <ThemeBand key={t.id} t={t} tone={i % 2 ? 'warm' : undefined} />)}
    </>
  )
}

function Kits({ id, plan }: { id: ProductId; plan: ToolPlan }) {
  const today = new Set(TOOL_CATALOGUES[id].flatMap((s) => s.tools.map(([, title]) => title)))
  return (
    <Band id="tl-kits" title="A kit for every person" lead="The tools each would reach for first, by name. One marked “with lists” needs a list on screen that this app does not have yet.">
      <ul className="mk-agents">
        {plan.kits.map((k) => (
          <li key={k.who} className="mk-agent">
            <header><h3>{k.who}</h3></header>
            <p>{k.text}</p>
            <ul className="mk-checks">{k.tools.map((t) => <li key={t}>{today.has(t) ? t : t + ' (with lists)'}</li>)}</ul>
          </li>
        ))}
      </ul>
    </Band>
  )
}

/** The sections of one app's Tools: a page of its own, or inside the Workbench page. */
export function AppToolsSections({ id, param }: { id: ProductId; param?: string }) {
  const app = PRODUCTS[id].name
  const plan = TOOL_PLANS[id]
  return (
    <Tabs page param={param} label="Tools sections" tabs={[
      { label: 'Overview', icon: PencilRuler, content: <Overview id={id} app={app} plan={plan} /> },
      { label: 'What You Can Do', icon: BookOpen, content: <InTheDrawer app={app} plan={plan} /> },
      { label: 'Every Tool', icon: LayoutGrid, content: <Band id="tl-all" title={'All ' + TOOL_COUNTS[id] + ' tools, by name'} lead="Read from the code, so the list cannot claim a tool that is not there."><ToolCatalogueBrowser shelves={TOOL_CATALOGUES[id]} /></Band> },
      { label: 'Walkthroughs', icon: Workflow, content: <WalkBands items={plan.walkthroughs} /> },
      { label: 'Your Kit', icon: Users, content: <Kits id={id} plan={plan} /> },
      { label: 'Safeguards', icon: ShieldCheck, content: <Band id="tl-safe" title="The limits that keep it trustworthy" lead="A tool never widens what anyone may see."><Checklist items={plan.safeguards} /></Band> },
      {
        label: "What's Next", icon: Rocket, content: (
          <>
            <Band id="tl-next" title="Still to come" lead="Labelled against what the demonstration does today.">
              <BuildKey />
              <ul className="mk-grid mk-grid--3">{plan.next.map((n) => <li key={n.title} className="mk-tile"><BuildBadge status={n.status} /><h3>{n.title}</h3><p>{n.text}</p></li>)}</ul>
            </Band>
            <Directions directions={plan.directions} />
            <Band id="tl-faq" tone="warm" title="Questions people ask"><FaqList items={plan.faq} /></Band>
          </>
        ),
      },
    ]} />
  )
}

/** The Tools page of one app. Campus One tells the suite-wide version (suite/ui/SuiteTools.tsx). */
export function AppToolsPage({ id, page }: { id: ProductId; page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="calculating" logo={HERO_LOGOS.tools}>
        <p className="mk-hero__lead">The right tools, right when you need them.</p>
        <p className="mk-hero__link"><Link to="/one/workbench?view=tools">See tools across the whole suite</Link></p>
      </Hero>
      <AppToolsSections id={id} />
    </>
  )
}
