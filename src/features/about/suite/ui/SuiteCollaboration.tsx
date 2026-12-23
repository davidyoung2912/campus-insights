import { PRODUCTS, CHOOSE_ORDER } from '../../../../shared/product/product'
import { BookOpen, Handshake, LogIn, Rocket, MessageSquare, ShieldCheck, Users, Workflow } from '../../../../shared/ui/icons'
import { LinkButton } from '../../../../shared/ui/Button'
import { COLLAB_PLANS } from '../../domain/collaboration'
import { COLLAB_FUTURE, SUITE_COLLAB_FUTURE } from '../../domain/future/collaboration'
import { FutureBands } from '../../ui/FutureBands'
import type { SitePage } from '../../domain/content'
import { Cards } from '../../ui/AgentViews'
import { Band, Checklist, FaqList, Hero, SiteTable, StepList } from '../../ui/Blocks'
import { ThemeBand, WalkBands } from '../../ui/CollaborationViews'
import { HERO_LOGOS } from '../../ui/heroLogos'
import { BuildBadge, BuildKey } from '../../ui/NextPages'
import { Tabs } from '../../ui/Tabs'
import {
  SUITE_COLLAB_FAQ, SUITE_COLLAB_JOURNEYS, SUITE_COLLAB_LEAD, SUITE_COLLAB_MATRIX, SUITE_COLLAB_MODEL, SUITE_COLLAB_MOMENTS, SUITE_COLLAB_NEXT, SUITE_COLLAB_PRINCIPLES, SUITE_COLLAB_SAFEGUARDS,
  SUITE_COLLAB_SLACK, SUITE_COLLAB_THEMES, SUITE_COLLAB_WHY,
} from '../domain/collaboration'

function Overview() {
  return (
    <>
      <Band id="sc-why" title="Why collaboration is a core feature" lead={SUITE_COLLAB_LEAD}><Checklist items={SUITE_COLLAB_WHY} /></Band>
      <Band id="sc-model" tone="warm" title="How every piece of work moves" lead="The same shape in every app.">
        <StepList steps={SUITE_COLLAB_MODEL} />
      </Band>
      <Band id="sc-principles" title="The rules we hold to"><Cards items={SUITE_COLLAB_PRINCIPLES} /></Band>
      <Band id="sc-moments" tone="warm" title="The same moment, two ways" lead="Illustrative situations with fictional people and places.">
        <SiteTable caption="The same moment with the usual tools and with Campus One" head={['The moment', 'With the usual tools', 'With Campus One']} rows={SUITE_COLLAB_MOMENTS.map((m) => [m.title, m.before, m.after])} />
      </Band>
    </>
  )
}

function AcrossApps() {
  return (
    <>
      <Band id="sc-matrix" title="Who sees what when we work together" lead="Each audience has its own door.">
        <SiteTable caption="What each audience shares and never sees" head={['Audience', 'What they share in', 'Where', 'What they never see']} rows={SUITE_COLLAB_MATRIX.map((l) => [l.with, l.crosses, l.how, l.never])} />
      </Band>
      <Band id="sc-apps" tone="warm" title="How each app uses it" lead="Every app has its own Collaboration page with the detail.">
        <SiteTable caption="Collaboration in each app" head={['App', 'What it means there']} rows={CHOOSE_ORDER.map((id) => [PRODUCTS[id].name, COLLAB_PLANS[id].headline])} />
        <div className="row">{CHOOSE_ORDER.map((id) => <LinkButton key={id} icon={LogIn} to={PRODUCTS[id].aboutPath + '/collaboration'} variant="secondary">{PRODUCTS[id].name}</LinkButton>)}</div>
      </Band>
    </>
  )
}

function Slacked() {
  return <ThemeBand t={{ id: 'slack', title: 'Slack, simulated', lead: SUITE_COLLAB_SLACK.lead, ways: SUITE_COLLAB_SLACK.does }} />
}

/** The Campus One Collaboration page: collaboration as a core feature of the whole suite. */
export function SuiteCollaboration({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="presenting" kicker="Campus One · Collaboration" logo={HERO_LOGOS.collaboration} />
      <Tabs page label="Collaboration sections" tabs={[
        { label: 'Overview', icon: Handshake, content: <Overview /> },
        { label: 'How It Works', icon: BookOpen, content: <><Band id="sc-key" title="What the suite does so people can work together" lead="Each card says how far it has got."><BuildKey /></Band>{SUITE_COLLAB_THEMES.map((t, i) => <ThemeBand key={t.id} t={t} tone={i % 2 ? 'warm' : undefined} />)}</> },
        { label: 'Work Together', icon: Workflow, content: <WalkBands items={SUITE_COLLAB_JOURNEYS} /> },
        { label: 'Across The Apps', icon: Users, content: <AcrossApps /> },
        { label: 'Slack', icon: MessageSquare, content: <Slacked /> },
        { label: 'Safeguards', icon: ShieldCheck, content: <Band id="sc-safe" title="The limits that keep it trustworthy" lead="Working together never widens what anyone may see."><Checklist items={SUITE_COLLAB_SAFEGUARDS} /></Band> },
        {
          label: "What's Next", icon: Rocket, content: (
            <>
              <Band id="sc-next" title="Still to come" lead="Labelled against what the demonstration does today.">
                <BuildKey />
                <ul className="mk-grid mk-grid--3">{SUITE_COLLAB_NEXT.map((n) => <li key={n.title} className="mk-tile"><BuildBadge status={n.status} /><h3>{n.title}</h3><p>{n.text}</p></li>)}</ul>
              </Band>
              <FutureBands id="sc-future" title="Design thoughts for Campus One" plan={SUITE_COLLAB_FUTURE} />
              <Band id="sc-future-apps" title="What it could do for each app" lead="One idea from each. Every app’s own Collaboration page has the rest.">
                <SiteTable caption="A future idea for each app" head={['App', 'Idea', 'What it would help']} rows={CHOOSE_ORDER.map((id) => [PRODUCTS[id].name, COLLAB_FUTURE[id].ideas[0]!.title, COLLAB_FUTURE[id].ideas[0]!.helps])} />
              </Band>
              <Band id="sc-faq" tone="warm" title="Questions people ask"><FaqList items={SUITE_COLLAB_FAQ} /></Band>
            </>
          ),
        },
      ]} />
    </>
  )
}
