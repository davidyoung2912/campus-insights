import { CHOOSE_ORDER, PRODUCTS } from '../../../../shared/product/product'
import { LinkButton } from '../../../../shared/ui/Button'
import { BookOpen, ChartColumn, LogIn, Rocket, ShieldCheck, Telescope, Users, Workflow } from '../../../../shared/ui/icons'
import { SCOPE_PLANS, type ScopeAppId } from '../../domain/datascope'
import { INSIGHTS_SCOPE } from '../../domain/datascope/insights'
import { DEMOS, METHODS } from '../../domain/datascope/showcase'
import { SCOPE_FUTURE, SUITE_SCOPE_FUTURE } from '../../domain/future/datascope'
import type { SitePage } from '../../domain/content'
import { Cards } from '../../ui/AgentViews'
import { Band, Checklist, Chips, FaqList, Hero, SiteTable, StepList } from '../../ui/Blocks'
import { ThemeBand, WalkBands } from '../../ui/CollaborationViews'
import { ScopeStats } from '../../ui/DataScopeViews'
import { FutureBands } from '../../ui/FutureBands'
import { HERO_LOGOS } from '../../ui/heroLogos'
import { BuildBadge, BuildKey } from '../../ui/NextPages'
import { ScopeShowcase } from '../../ui/ScopeShowcase'
import { Tabs } from '../../ui/Tabs'
import {
  SUITE_SCOPE_FAQ, SUITE_SCOPE_JOURNEYS, SUITE_SCOPE_LEAD, SUITE_SCOPE_MATRIX, SUITE_SCOPE_MODEL, SUITE_SCOPE_MOMENTS, SUITE_SCOPE_NEXT, SUITE_SCOPE_PRINCIPLES, SUITE_SCOPE_SAFEGUARDS,
  SUITE_SCOPE_STATS, SUITE_SCOPE_WHY,
} from '../domain/datascope'

const APPS = CHOOSE_ORDER.filter((id): id is ScopeAppId => id !== 'family')

function Overview() {
  return (
    <>
      <Band id="sd-see" title="Ask. Turn it. Explain it." lead="Pick a question and see the kind of answer DataScope gives.">
        <ScopeShowcase label="Choose a question" items={['expense', 'vendor', 'funnel', 'turns'].map((d) => DEMOS[d]!)} />
      </Band>
      <Band id="sd-ask" tone="warm" title="Questions people bring to it"><Chips items={INSIGHTS_SCOPE.questions} /></Band>
      <Band id="sd-why" title="Why it matters" lead={SUITE_SCOPE_LEAD}><Checklist items={SUITE_SCOPE_WHY} /></Band>
      <Band id="sd-model" tone="warm" title="From question to action" lead="The same shape wherever you are."><StepList steps={SUITE_SCOPE_MODEL} /></Band>
      <Band id="sd-principles" title="The rules we hold to"><Cards items={SUITE_SCOPE_PRINCIPLES} /></Band>
      <Band id="sd-moments" tone="warm" title="The same moment, two ways" lead="Illustrative situations with fictional people and places.">
        <SiteTable caption="The same moment with the usual tools and with DataScope" head={['The moment', 'With the usual tools', 'With DataScope']} rows={SUITE_SCOPE_MOMENTS.map((m) => [m.title, m.before, m.after])} />
      </Band>
    </>
  )
}

function AcrossApps() {
  return (
    <>
      <Band id="sd-matrix" title="Who can explore what" lead="Each audience has its own door.">
        <SiteTable caption="What each audience explores and never sees" head={['Audience', 'What they explore', 'Where', 'What they never see']} rows={SUITE_SCOPE_MATRIX.map((l) => [l.with, l.crosses, l.how, l.never])} />
      </Band>
      <Band id="sd-apps" tone="warm" title="How each app uses it" lead="Every app with DataScope, built or proposed, has its own page. Campus Family has none: families do not get DataScope.">
        <SiteTable caption="DataScope in each app" head={['App', 'What it means there']} rows={APPS.map((id) => [PRODUCTS[id].name, SCOPE_PLANS[id].headline])} />
        <div className="row">{APPS.map((id) => <LinkButton key={id} icon={LogIn} to={PRODUCTS[id].aboutPath + '/datascope'} variant="secondary">{PRODUCTS[id].name}</LinkButton>)}</div>
      </Band>
    </>
  )
}

/** The Campus One DataScope page: exploration across the whole suite. */
export function SuiteDataScope({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="idea" kicker="Campus One · DataScope" logo={HERO_LOGOS.datascope}>
        <p className="mk-hero__lead">See the figure. Then take it apart.</p>
      </Hero>
      <ScopeStats stats={SUITE_SCOPE_STATS} />
      <Tabs page label="DataScope sections" tabs={[
        { label: 'Overview', icon: Telescope, content: <Overview /> },
        { label: 'What It Does', icon: BookOpen, content: <><Band id="sd-key" title="What a person can do with it" lead="Built in Campus Insights; teams and partners get the focused part. Each card says how far it has got."><BuildKey /></Band>{INSIGHTS_SCOPE.themes.map((t, i) => <ThemeBand key={t.id} t={t} tone={i % 2 ? 'warm' : undefined} />)}</> },
        { label: 'Methods', icon: ChartColumn, content: <Band id="sd-methods" title="Eleven ways to look at it" lead="Pick a method to see the kind of answer it gives."><ScopeShowcase label="Choose a method" items={METHODS} /></Band> },
        { label: 'Walkthroughs', icon: Workflow, content: <WalkBands items={[...SUITE_SCOPE_JOURNEYS, ...INSIGHTS_SCOPE.walkthroughs]} /> },
        { label: 'Across The Apps', icon: Users, content: <AcrossApps /> },
        { label: 'Safeguards', icon: ShieldCheck, content: <Band id="sd-safe" title="The limits that keep it trustworthy" lead="Exploring never widens what anyone may see."><Checklist items={SUITE_SCOPE_SAFEGUARDS} /></Band> },
        {
          label: "What's Next", icon: Rocket, content: (
            <>
              <Band id="sd-next" title="Still to come" lead="Labelled against what the demonstration does today.">
                <BuildKey />
                <ul className="mk-grid mk-grid--3">{SUITE_SCOPE_NEXT.map((n) => <li key={n.title} className="mk-tile"><BuildBadge status={n.status} /><h3>{n.title}</h3><p>{n.text}</p></li>)}</ul>
              </Band>
              <FutureBands id="sd-future" title="Design thoughts for Campus One" plan={SUITE_SCOPE_FUTURE} />
              <Band id="sd-future-apps" title="What it could do for each app" lead="One idea from each. Every app’s own DataScope page has the rest.">
                <SiteTable caption="A future idea for each app" head={['App', 'Idea', 'What it would help']} rows={APPS.map((id) => [PRODUCTS[id].name, SCOPE_FUTURE[id].ideas[0]!.title, SCOPE_FUTURE[id].ideas[0]!.helps])} />
              </Band>
              <Band id="sd-faq" tone="warm" title="Questions people ask"><FaqList items={SUITE_SCOPE_FAQ} /></Band>
            </>
          ),
        },
      ]} />
    </>
  )
}
