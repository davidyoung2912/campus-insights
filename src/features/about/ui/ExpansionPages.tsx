import { createElement } from 'react'
import { Link } from 'react-router'
import type { ChartWidgetData } from '../../../shared/api/types'
import { LinkButton } from '../../../shared/ui/Button'
import { ArrowRight, BookOpen, LogIn, Workflow } from '../../../shared/ui/icons'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import type { SitePage } from '../domain/content'
import { EXPANSION_GAPS, OUTSIDE_STEPS, TOPICS, WALKTHROUGHS, WALK_PATH, type Area, type Topic } from '../domain/expansion'
import { SAMPLE_GROUPS } from '../domain/samples'
import { Band, Checklist, Hero, PointGrid, SiteIcon, SiteTable } from './Blocks'
import { SampleWorkspace } from './SampleWorkspace'
import { TOPIC_ICONS, TOPIC_POSES } from './topicArt'

const SAMPLES = SAMPLE_GROUPS.flatMap((g) => g.samples)

/** A live chart from the gallery's made-up figures, to show the shape a page draws. */
function AreaChart({ kind }: { kind: Area['chart'] }) {
  const sample = SAMPLES.find((s) => s.kind === kind)
  if (!sample) return null
  const chart: ChartWidgetData = { widgetType: sample.kind as ChartWidgetData['widgetType'], title: sample.title, description: `A sample with made-up figures. ${sample.use}`, series: sample.series, xAxisLabel: sample.xAxisLabel, yAxisLabel: sample.yAxisLabel }
  return <ChartWidget chart={chart} headingLevel={3} />
}

function AreaBand({ area, tone }: { area: Area; tone?: 'warm' }) {
  return (
    <Band id={area.id} tone={tone} title={area.title} lead={area.scene}>
      <p className="mk-tag"><SiteIcon name={area.icon} /> Led by: {area.who}</p>
      <div className="mk-gallery">
        <section className="mk-view" aria-label={`${area.title}: what you see`}>
          <h3>What you see</h3>
          <ul className="mk-checks">{area.see.map((s) => <li key={s}>{s}</li>)}</ul>
        </section>
        <section className="mk-view" aria-label={`${area.title}: what you can do`}>
          <h3>What you can do</h3>
          <ul className="mk-checks">{area.act.map((a) => <li key={a}>{a}</li>)}</ul>
        </section>
        <AreaChart kind={area.chart} />
        <AreaChart kind={area.also} />
      </div>
      <p><strong>Where to find it.</strong> {area.where}</p>
      <p className="muted"><strong>What it will not do.</strong> {area.guard}</p>
      {area.route && <div className="row"><LinkButton icon={LogIn} to={area.route} variant="secondary">Open it in the demo</LinkButton></div>}
    </Band>
  )
}

/** Links to the other pages about the work, shown at the foot of each and on the Overview. */
export function TopicCards({ except }: { except?: string }) {
  return (
    <ul className="mk-grid mk-grid--3">
      {TOPICS.filter((t) => t.path !== except).map((t) => (
        <li key={t.path} className="mk-tile mk-tile--link">
          <h3>{t.title}</h3>
          <p>{t.summary}</p>
          <LinkButton icon={TOPIC_ICONS[t.path] ?? BookOpen} to={`/about/${t.path}`} variant="secondary">{t.label}</LinkButton>
        </li>
      ))}
      {except !== WALK_PATH && (
        <li className="mk-tile mk-tile--link">
          <h3>Follow one problem</h3>
          <p>Step by step through the new pages, with the account to sign in as at each step.</p>
          <LinkButton icon={Workflow} to={`/about/${WALK_PATH}`} variant="secondary">Walkthroughs</LinkButton>
        </li>
      )}
    </ul>
  )
}

function TopicView({ topic, page }: { topic: Topic; page: SitePage }) {
  return (
    <SampleWorkspace>
      <Hero page={page} pose={TOPIC_POSES[topic.path] ?? 'presenting'} kicker={topic.kicker}>
        <p className="mk-hero__body">{topic.intro}</p>
      </Hero>
      <Band id="glance" title="At a glance" lead="Jump to any part."><PointGrid points={topic.glance} />
        <ul className="mk-jumps">
          {topic.areas.map((a) => <li key={a.id}><a className="chip" href={`#${a.id}`}>{createElement(ArrowRight, { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}{a.title}</a></li>)}
        </ul>
      </Band>
      <Band id="summary" tone="warm" title="The short version">
        <SiteTable caption={`${topic.title}: each part and the first thing you can do`} head={['Part', 'Led by', 'First thing you can do']} rows={topic.areas.map((a) => [a.title, a.who, a.act[0] ?? ''])} />
      </Band>
      {topic.areas.map((a, i) => <AreaBand key={a.id} area={a} tone={i % 2 ? 'warm' : undefined} />)}
      <Band id="next-part" title="More of the work"><TopicCards except={topic.path} /></Band>
    </SampleWorkspace>
  )
}

/** The page of the topic at this address. */
export function TopicPage({ page }: { page: SitePage }) {
  return <TopicView topic={TOPICS.find((t) => t.path === page.path) ?? TOPICS[0]!} page={page} />
}

export function Walkthroughs({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="searching" kicker="Walkthroughs">
        <p className="mk-hero__body">Each story crosses several of the new pages. Sign in as the account named at each step and follow along. The portfolio and every figure are made up.</p>
      </Hero>
      <Band id="pick" title="Pick a story">
        <ul className="mk-jumps">
          {WALKTHROUGHS.map((w) => <li key={w.id}><a className="chip" href={`#${w.id}`}>{createElement(Workflow, { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}{w.title}</a></li>)}
        </ul>
      </Band>
      {WALKTHROUGHS.map((w, i) => (
        <Band key={w.id} id={w.id} tone={i % 2 ? undefined : 'warm'} title={w.title} lead={w.problem}>
          <ol className="mk-steps">
            {w.steps.map((s) => (
              <li key={s.do}>
                <p className="mk-tag">{s.who} · {s.username}</p>
                <h3>{s.where}</h3>
                <p>{s.do} {s.see}</p>
              </li>
            ))}
          </ol>
          <p><strong>The point.</strong> {w.takeaway}</p>
          <div className="row"><LinkButton icon={LogIn} to="/sign-in">Try it in the demo</LinkButton></div>
        </Band>
      ))}
      <Band id="outside" tone="warm" title="From the other side" lead="Residents, prospects and crews have new steps in their own apps."><PointGrid points={OUTSIDE_STEPS} /></Band>
      <Band id="not-yet" title="What is not built" lead="So a walk through the demonstration holds no surprises."><Checklist items={EXPANSION_GAPS} /><p><Link to="/about/status">Read where it stands</Link></p></Band>
      <Band id="more-work" tone="warm" title="The pages behind the stories"><TopicCards except={WALK_PATH} /></Band>
    </>
  )
}
