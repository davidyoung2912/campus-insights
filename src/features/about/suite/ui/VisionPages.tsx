import { Link } from 'react-router'
import { LinkButton } from '../../../../shared/ui/Button'
import { BookOpen, Compass, Layers, Lightbulb, ShieldCheck, Star, Workflow } from '../../../../shared/ui/icons'
import { CHOOSE_ORDER, PRODUCTS } from '../../../../shared/product/product'
import northStarLogo from '../../../../assets/logos/north-star-logo.webp'
import type { SitePage } from '../../domain/content'
import { Band, Checklist, Chips, Hero, SiteTable, StepList } from '../../ui/Blocks'
import { Tabs } from '../../ui/Tabs'
import { bySection } from '../../domain/appGroups'
import { SUITE_NAME } from '../domain/content'
import {
  VISION_AMBITION, VISION_APPS, VISION_BETS, VISION_FURTHER, VISION_HORIZONS, VISION_LOOP, VISION_NETWORK, VISION_NOTICE, VISION_PATH, VISION_PREMISE, VISION_STORIES, VISION_TRUST, VISION_UNCOVERED, isVisionApp,
  type VisionAppId,
} from '../domain/vision'
import { VisionLadder } from './VisionLadder'

const art = <img src={northStarLogo} alt="" width={240} height={240} className="mk-hero__art mk-hero__art--logo" />

/** The suite's North Star page (/one/north-star): long, so it is split into sub pages (kept in the address as ?view=) under one hero that carries the notice. */
export function VisionPage({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="idea" kicker={SUITE_NAME + ' · Vision, not built'} art={art}>
        <p className="mk-hero__body">{VISION_PREMISE}</p>
      </Hero>
      <Tabs page label="North Star sections" tabs={[
          { label: 'Overview', icon: Compass, content: (
            <>
              <Band id="ns-ambition" tone="warm" title="The ambition" lead={VISION_AMBITION}>
                <p>One loop, repeated, each pass a little better informed.</p>
                <Chips items={VISION_LOOP} />
              </Band>
              <VisionLadder here="vision" links={{ today: '/one', next: '/one/next' }} />
              <Band id="ns-apps" tone="warm" title="Each app’s part" lead={VISION_UNCOVERED}>
                {bySection(CHOOSE_ORDER, (id) => id).map((g) => (
                  <div key={g.id}>
                    <h3 className="mk-h3">{g.title}</h3>
                    <ul className="mk-grid mk-grid--3">
                      {g.items.map((id) => isVisionApp(id)
                        ? <li key={id} className="mk-tile"><h4><Link to={PRODUCTS[id].aboutPath + '/' + VISION_PATH}>{PRODUCTS[id].name}</Link></h4><p>{VISION_APPS[id].part}</p></li>
                        : <li key={id} className="mk-tile"><h4>{PRODUCTS[id].name}</h4><p className="muted">Proposed app. Not covered by the North Star yet.</p></li>)}
                    </ul>
                  </div>
                ))}
              </Band>
            </>
          ) },
          { label: 'The network', icon: Workflow, content: (
            <>
              <Band id="ns-network" title={VISION_NETWORK.title} lead={VISION_NETWORK.lead}>
                <SiteTable caption="The part each app would play in the network" head={['App', 'Future role', 'What it would add']} rows={VISION_NETWORK.windows} />
                <p>{VISION_NETWORK.shared}</p>
        <p>{VISION_UNCOVERED}</p>
              </Band>
              <Band id="ns-outcomes" tone="warm" title={VISION_NETWORK.outcomesTitle} lead={VISION_NETWORK.outcomesLead}>
                <SiteTable caption="The screen we might build, and the result we would aim for" head={['Not just', 'But']} rows={VISION_NETWORK.outcomes} />
              </Band>
              <Band id="ns-graph" title={VISION_NETWORK.graphTitle} lead={VISION_NETWORK.graphLead}>
                <ul className="mk-grid mk-grid--3">{VISION_NETWORK.graph.map((g) => <li key={g.title} className="mk-tile"><h3>{g.title}</h3><p>{g.text}</p></li>)}</ul>
                <Checklist items={VISION_NETWORK.graphRules} />
              </Band>
              <Band id="ns-time" tone="warm" title={VISION_NETWORK.timeTitle} lead={VISION_NETWORK.timeLead}><Checklist items={VISION_NETWORK.time} /></Band>
            </>
          ) },
          { label: 'The big bets', icon: Lightbulb, content: (
            <>
              <Band id="ns-bets" title="Ten big bets" lead="Not ten more apps. Capabilities that would sit on top of the ones there are. None exists.">
                <ul className="mk-grid mk-grid--3">{Object.values(VISION_BETS).map((b) => <li key={b.title} className="mk-tile"><h3>{b.title}</h3><p>{b.text}</p></li>)}</ul>
              </Band>
              <Band id="ns-further" tone="warm" title="Further out" lead="Five more experimental ideas, worth exploring only once the big bets have proved their worth.">
                <ul className="mk-grid mk-grid--3">{VISION_FURTHER.map((f) => <li key={f.title} className="mk-tile"><h3>{f.title}</h3><p>{f.text}</p></li>)}</ul>
              </Band>
            </>
          ) },
          { label: 'Stories', icon: BookOpen, content: (
            <>
              {VISION_STORIES.map((s, i) => (
                <Band key={s.id} id={'ns-' + s.id} tone={i % 2 === 0 ? undefined : 'warm'} title={s.title} lead="A story of how it might work. It does not work this way today."><StepList steps={s.steps} /></Band>
              ))}
            </>
          ) },
          { label: 'Path and trust', icon: ShieldCheck, content: (
            <>
              <Band id="ns-order" tone="warm" title="The order we would take it in" lead="Each stage would have to prove itself before the next. No dates are set."><StepList steps={VISION_HORIZONS} /></Band>
              <Band id="ns-trust" title="Ambition without losing trust" lead="Lines the North Star would not cross."><Checklist items={VISION_TRUST} /></Band>
            </>
          ) },
      ]} />
    </>
  )
}

/** One working app's North Star page (<app>/about/north-star). */
export function VisionAppPage({ id, page }: { id: VisionAppId; page: SitePage }) {
  const app = PRODUCTS[id]
  const vision = VISION_APPS[id]
  return (
    <>
      <Hero page={page} pose="idea" kicker={VISION_NOTICE} art={art}>
        <p className="mk-hero__body">{vision.part}</p>
        <div className="row"><LinkButton icon={Star} to={'/one/' + VISION_PATH} className="mk-hero__btn">The whole North Star</LinkButton></div>
      </Hero>
      <VisionLadder here="vision" links={{ today: app.aboutPath, next: app.aboutPath + '/next' }} />
      <Band id="ns-ideas" tone="warm" title={'What ' + app.shortName + ' could become'} lead="Ideas, not features. None of these exists today.">
        <ul className="mk-grid">{vision.ideas.map((i) => <li key={i.title} className="mk-tile"><p className="mk-tag">{VISION_BETS[i.bet].title}</p><h3>{i.title}</h3><p>{i.text}</p></li>)}</ul>
      </Band>
      <Band id="ns-keeps" title="What would not change">
        <Checklist items={vision.keeps} />
        <div className="row"><LinkButton icon={Layers} to={app.aboutPath} variant="secondary">What is built today</LinkButton></div>
      </Band>
    </>
  )
}
