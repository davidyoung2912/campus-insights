import { CHOOSE_ORDER, PRODUCTS } from '../../../../shared/product/product'
import { LinkButton } from '../../../../shared/ui/Button'
import { BookOpen, LayoutGrid, LogIn, PencilRuler, Rocket, ShieldCheck, Users, Workflow } from '../../../../shared/ui/icons'
import { TOOL_CATALOGUES } from '../../domain/tools/catalogue.gen'
import { TOOL_COUNTS, TOOL_TOTAL } from '../../domain/tools/counts.gen'
import { TOOL_PLANS } from '../../domain/tools'
import type { SitePage } from '../../domain/content'
import { Cards } from '../../ui/AgentViews'
import { Band, Checklist, FaqList, Hero, SiteTable } from '../../ui/Blocks'
import { ThemeBand, WalkBands } from '../../ui/CollaborationViews'
import { HERO_LOGOS } from '../../ui/heroLogos'
import { BuildBadge, BuildKey } from '../../ui/NextPages'
import { Tabs } from '../../ui/Tabs'
import { ToolCatalogueBrowser } from '../../ui/ToolCatalogueBrowser'
import { Directions, Figures } from '../../ui/ToolViews'
import {
  SUITE_TOOLS_DIRECTIONS, SUITE_TOOLS_DRAWER, SUITE_TOOLS_FAQ, SUITE_TOOLS_JOURNEYS, SUITE_TOOLS_LEAD, SUITE_TOOLS_MOMENTS, SUITE_TOOLS_NEXT, SUITE_TOOLS_PRINCIPLES, SUITE_TOOLS_SAFEGUARDS,
  SUITE_TOOLS_THEMES, SUITE_TOOLS_WHY,
} from '../domain/tools'

/** Every app's shelves, named for the app; apps with only the everyday set are told once. */
const EVERY_OTHER = TOOL_CATALOGUES.crew
const ALL_SHELVES = [
  ...(['insights', 'living', 'family', 'leasing'] as const).flatMap((id) => TOOL_CATALOGUES[id].filter((s) => id === 'insights' || !s.title.startsWith('Everyday')).map((s) => ({ ...s, title: PRODUCTS[id].name + ': ' + s.title }))),
  ...EVERY_OTHER.map((s) => ({ ...s, title: 'Every other app: ' + s.title })),
]

function Overview() {
  return (
    <>
      <Band id="st-numbers" title={TOOL_TOTAL + ' tools at your fingertips'} lead={SUITE_TOOLS_LEAD}>
        <Figures items={[{ value: TOOL_TOTAL, label: 'different tools across Campus One' }, ...CHOOSE_ORDER.map((id) => ({ value: TOOL_COUNTS[id], label: 'in ' + PRODUCTS[id].name }))]} />
      </Band>
      <Band id="st-why" tone="warm" title="Why a drawer of tools matters"><Checklist items={SUITE_TOOLS_WHY} /></Band>
      <Band id="st-principles" title="The rules we hold to"><Cards items={SUITE_TOOLS_PRINCIPLES} /></Band>
      <Band id="st-moments" tone="warm" title="The same moment, two ways" lead="Illustrative situations with fictional people and places.">
        <SiteTable caption="The same moment with the usual tools and with the drawer" head={['The moment', 'With the usual tools', 'With the drawer']} rows={SUITE_TOOLS_MOMENTS.map((m) => [m.title, m.before, m.after])} />
      </Band>
    </>
  )
}

function AcrossApps() {
  return (
    <Band id="st-apps" title="A drawer shaped for each app" lead="Every app has its own Tools page with the detail.">
      <SiteTable caption="Tools in each app" head={['App', 'Tools', 'What the drawer means there']} rows={CHOOSE_ORDER.map((id) => [PRODUCTS[id].name, String(TOOL_COUNTS[id]), TOOL_PLANS[id].headline])} />
      <div className="row">{CHOOSE_ORDER.map((id) => <LinkButton key={id} icon={LogIn} to={PRODUCTS[id].aboutPath + '/tools'} variant="secondary">{PRODUCTS[id].name}</LinkButton>)}</div>
    </Band>
  )
}

/** The Campus One Tools page: the drawer across the whole suite. */
export function SuiteTools({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="calculating" logo={HERO_LOGOS.tools}><p className="mk-hero__lead">{TOOL_TOTAL} tools beside the page, without leaving it.</p></Hero>
      <Tabs page label="Tools sections" tabs={[
        { label: 'Overview', icon: PencilRuler, content: <Overview /> },
        { label: 'What You Can Do', icon: BookOpen, content: <><Band id="st-drawer" title="How the drawer works" lead="One drawer, the same in every app."><Cards items={SUITE_TOOLS_DRAWER} /></Band><Band id="st-key" tone="warm" title="Four kinds of help" lead="Each card says how far it has got."><BuildKey /></Band>{SUITE_TOOLS_THEMES.map((t, i) => <ThemeBand key={t.id} t={t} tone={i % 2 ? 'warm' : undefined} />)}</> },
        { label: 'Every Tool', icon: LayoutGrid, content: <Band id="st-all" title={'All ' + TOOL_TOTAL + ' tools, by name'} lead="Read from the code, app by app."><ToolCatalogueBrowser shelves={ALL_SHELVES} /></Band> },
        { label: 'Walkthroughs', icon: Workflow, content: <WalkBands items={SUITE_TOOLS_JOURNEYS} /> },
        { label: 'Across The Apps', icon: Users, content: <AcrossApps /> },
        { label: 'Safeguards', icon: ShieldCheck, content: <Band id="st-safe" title="The limits that keep it trustworthy" lead="A tool never widens what anyone may see."><Checklist items={SUITE_TOOLS_SAFEGUARDS} /></Band> },
        {
          label: "What's Next", icon: Rocket, content: (
            <>
              <Band id="st-next" title="Still to come" lead="Labelled against what the demonstration does today.">
                <BuildKey />
                <ul className="mk-grid mk-grid--3">{SUITE_TOOLS_NEXT.map((n) => <li key={n.title} className="mk-tile"><BuildBadge status={n.status} /><h3>{n.title}</h3><p>{n.text}</p></li>)}</ul>
              </Band>
              <Directions directions={SUITE_TOOLS_DIRECTIONS} />
              <Band id="st-faq" tone="warm" title="Questions people ask"><FaqList items={SUITE_TOOLS_FAQ} /></Band>
            </>
          ),
        },
      ]} />
    </>
  )
}
