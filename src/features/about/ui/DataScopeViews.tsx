import { Link } from 'react-router'
import { PRODUCTS } from '../../../shared/product/product'
import { LinkButton } from '../../../shared/ui/Button'
import { BookOpen, ChartColumn, KeyRound, LogIn, Rocket, ShieldCheck, Telescope, Workflow } from '../../../shared/ui/icons'
import { SCOPE_PLANS, type ScopeAppId } from '../domain/datascope'
import { DEMOS, METHODS } from '../domain/datascope/showcase'
import type { ScopePlan } from '../domain/datascope/types'
import { SCOPE_FUTURE } from '../domain/future/datascope'
import type { SitePage } from '../domain/content'
import { isExtension } from '../../../shared/product/product'
import { Cards } from './AgentViews'
import { Band, Checklist, Chips, FaqList, Hero, SiteTable } from './Blocks'
import { ThemeBand, WalkBands } from './CollaborationViews'
import { FutureBands } from './FutureBands'
import { HERO_LOGOS } from './heroLogos'
import { BuildBadge, BuildKey } from './NextPages'
import { ScopeShowcase } from './ScopeShowcase'
import { Tabs } from './Tabs'

export function ScopeStats({ stats }: { stats: ScopePlan['stats'] }) {
  return (
    <section className="mk-stats" aria-label="DataScope in numbers">
      <ul className="mk-wrap mk-stats__list">{stats.map((s) => <li key={s.label}><strong>{s.value}</strong><span>{s.label}</span></li>)}</ul>
    </section>
  )
}

function Overview({ app, plan }: { app: string; plan: ScopePlan }) {
  const demos = plan.demos.map((d) => DEMOS[d]!)
  return (
    <>
      {demos.length > 0 && (
        <Band id="ds-see" title="See it answer" lead="Pick a question. Switch the view, point at a value, or open the table, as you would in the product.">
          <ScopeShowcase label="Choose a question" items={demos} />
        </Band>
      )}
      <Band id="ds-questions" tone="warm" title={demos.length > 0 ? 'Questions it is for' : 'Questions it could answer'}>
        <Chips items={plan.questions} />
      </Band>
      <Band id="ds-why" title={'Why exploring matters in ' + app} lead={plan.lead}><Checklist items={plan.why} /></Band>
      <Band id="ds-principles" tone="warm" title="What we hold to"><Cards items={plan.principles} /></Band>
      <Band id="ds-moments" title="The same moment, two ways" lead="Illustrative situations with fictional people and places.">
        <SiteTable caption="The same moment with the usual tools and with DataScope" head={['The moment', 'With the usual tools', 'With DataScope']} rows={plan.moments.map((m) => [m.title, m.before, m.after])} />
      </Band>
    </>
  )
}

function Data({ app, plan, built }: { app: string; plan: ScopePlan; built: boolean }) {
  return (
    <>
      <Band id="ds-data" title={built ? 'What you can explore' : 'What it could explore'} lead={built ? 'Each dataset is named, defined and scoped on the server.' : 'Proposed datasets. None exists for ' + app + ' yet.'}>
        <SiteTable caption="Datasets, what they answer, how they break down and who may use them" head={['Dataset', 'What it answers', 'Break it down by', 'Who']} rows={plan.datasets.map((d) => [d.name, d.answers, d.splitBy, d.who])} />
      </Band>
      <Band id="ds-people" tone="warm" title="What each person gets"><Cards items={plan.people} /></Band>
    </>
  )
}

/** The DataScope page of one app. Campus One tells the suite-wide version (suite/ui/SuiteDataScope.tsx). */
export function AppDataScopePage({ id, page }: { id: ScopeAppId; page: SitePage }) {
  const app = PRODUCTS[id].name
  const plan = SCOPE_PLANS[id]
  const built = !isExtension(id)
  return (
    <>
      <Hero page={page} pose="idea" kicker={app + ' · DataScope'} logo={HERO_LOGOS.datascope}>
        <p className="mk-hero__lead">{built ? 'See the figure. Then take it apart.' : 'Proposed: DataScope is not built for this app. This is what it could be.'}</p>
        <p className="mk-hero__link"><Link to="/one/datascope">See DataScope across the whole suite</Link></p>
      </Hero>
      <ScopeStats stats={plan.stats} />
      <Tabs page label="DataScope sections" tabs={[
        { label: 'Overview', icon: Telescope, content: <Overview app={app} plan={plan} /> },
        { label: built ? 'What You Can Do' : 'What It Would Do', icon: BookOpen, content: <><Band id="ds-key" title={'Exploring in ' + app} lead="Each card says how far it has got."><BuildKey /></Band>{plan.themes.map((t, i) => <ThemeBand key={t.id} t={t} tone={i % 2 ? 'warm' : undefined} />)}</> },
        ...(id === 'insights' ? [{ label: 'Methods', icon: ChartColumn, content: <Band id="ds-methods" title="Eleven ways to look at it" lead="Pick a method to see the kind of answer it gives."><ScopeShowcase label="Choose a method" items={METHODS} /></Band> }] : []),
        { label: 'Walkthroughs', icon: Workflow, content: <WalkBands items={plan.walkthroughs} /> },
        { label: 'Data And Access', icon: KeyRound, content: <Data app={app} plan={plan} built={built} /> },
        { label: 'Safeguards', icon: ShieldCheck, content: <Band id="ds-safe" title="The limits that keep it trustworthy" lead="Exploring never widens what anyone may see."><Checklist items={plan.safeguards} /></Band> },
        {
          label: "What's Next", icon: Rocket, content: (
            <>
              <Band id="ds-next" title="Still to come" lead="Labelled against what the demonstration does today.">
                <BuildKey />
                <ul className="mk-grid mk-grid--3">{plan.next.map((n) => <li key={n.title} className="mk-tile"><BuildBadge status={n.status} /><h3>{n.title}</h3><p>{n.text}</p></li>)}</ul>
              </Band>
              <FutureBands id="ds-future" title={'Where DataScope could take ' + app} plan={SCOPE_FUTURE[id]} />
              <Band id="ds-faq" tone="warm" title="Questions people ask"><FaqList items={plan.faq} /></Band>
              {built && <Band id="ds-try" title="Try it"><div className="row"><LinkButton icon={LogIn} to={PRODUCTS[id].signInPath}>Sign in to {app}</LinkButton></div></Band>}
            </>
          ),
        },
      ]} />
    </>
  )
}
