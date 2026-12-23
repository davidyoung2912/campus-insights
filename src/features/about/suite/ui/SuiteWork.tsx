import { LinkButton } from '../../../../shared/ui/Button'
import { Bot, ClipboardCheck, FlaskConical, Layers, LogIn, Search, type LucideIcon } from '../../../../shared/ui/icons'
import { ChartLinkProvider } from '../../../../shared/widgets/ui/ChartLinkProvider'
import { ChartWidget } from '../../../../shared/widgets/ui/ChartWidget'
import type { ChartWidgetData } from '../../../../shared/api/types'
import type { SitePage } from '../../domain/content'
import { REVIEW_CARDS } from '../../domain/latest'
import { SAMPLE_GROUPS } from '../../domain/samples'
import { Band, Checklist, Hero } from '../../ui/Blocks'
import { Tabs } from '../../ui/Tabs'
import { SampleWorkspace } from '../../ui/SampleWorkspace'
import { HERO_LOGOS } from '../../ui/heroLogos'
import { SUITE_NAME } from '../domain/content'
import { AUTOMATE, BENCH, LIVE_FORMS, REVIEW_AREAS, LOOK_DEEPER, PLAN_AND_DECIDE, type Feature } from '../domain/work'

const AREAS = REVIEW_AREAS.map((a) => ({ title: a.title, reviews: a.codes.flatMap((code) => REVIEW_CARDS.filter((c) => c.code === code)) }))
const SAMPLES = LIVE_FORMS.flatMap((kind) => SAMPLE_GROUPS.flatMap((g) => g.samples).filter((s) => s.kind === kind).slice(0, 1))

function Features({ items }: { items: readonly Feature[] }) {
  return (
    <ul className="mk-grid mk-grid--3">
      {items.map((f) => (
        <li key={f.title} className="mk-tile">
          <h3>{f.title}</h3>
          <p>{f.text}</p>
          <Checklist items={f.items} />
          <p className="muted"><strong>Where:</strong> {f.where}. <strong>Who:</strong> {f.who}.</p>
        </li>
      ))}
    </ul>
  )
}

function Reviews() {
  return (
    <>
      <Band id="w-bench" title="A workbench on every review" lead="Reviews are where an area is looked into and acted on. They share one way of working.">
        <Features items={BENCH} />
      </Band>
      {AREAS.map((a, i) => (
        <Band key={a.title} id={'w-area-' + i} tone={i % 2 === 0 ? 'warm' : undefined} title={a.title} lead={a.reviews.length + ' reviews. Me, then Reviews, lists them under this heading.'}>
          <ul className="mk-grid mk-grid--3">
            {a.reviews.map((r) => (
              <li key={r.code} className="mk-tile">
                <h3>{r.title}</h3>
                <p>{r.see}</p>
                <Checklist items={r.act} />
              </li>
            ))}
          </ul>
        </Band>
      ))}
    </>
  )
}

function Deeper() {
  return (
    <SampleWorkspace>
      <Band id="w-deep" title="Look behind a figure" lead="Four places that answer what the numbers do not.">
        <Features items={LOOK_DEEPER} />
      </Band>
      <Band id="w-forms" tone="warm" title="Chart forms made for the new questions" lead={`All ${SAMPLES.length} newer views, live, over made-up figures. Tap, read the table or open the menu.`}>
        <ChartLinkProvider>
          <div className="mk-gallery">
            {SAMPLES.map((s) => <ChartWidget key={s.kind} chart={{ widgetType: s.kind as ChartWidgetData['widgetType'], title: s.title, description: s.use, series: s.series, xAxisLabel: s.xAxisLabel, yAxisLabel: s.yAxisLabel }} />)}
          </div>
        </ChartLinkProvider>
      </Band>
    </SampleWorkspace>
  )
}

const TABS: readonly { label: string; icon: LucideIcon; content: React.ReactNode }[] = [
  { label: 'Reviews', icon: ClipboardCheck, content: <Reviews /> },
  { label: 'Plan and decide', icon: FlaskConical, content: <Band id="w-plan" title="Plan, decide and rehearse" lead="Propose, compare and test before anything changes. A person accepts."><Features items={PLAN_AND_DECIDE} /></Band> },
  { label: 'Look deeper', icon: Search, content: <Deeper /> },
  { label: 'Automate and assist', icon: Bot, content: <Band id="w-auto" title="Help that stays in its lane" lead="Drafts, checklists, calculators and Winston. None of them acts on their own."><Features items={AUTOMATE} /></Band> },
]

export function SuiteWork({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="idea" kicker={SUITE_NAME} art={<img src={HERO_LOGOS.reviews} alt="" width={240} height={240} className="mk-hero__art mk-hero__art--logo" />}>
        <p className="mk-hero__body">Campus Insights used to be where the team read the numbers. It is now where much of the work is run: {REVIEW_CARDS.length} reviews, planners that propose, a season to rehearse in and a record of what findings came to.</p>
        <div className="row">
          <LinkButton icon={Layers} to="/one/together" className="mk-hero__btn">See it cross the apps</LinkButton>
          <LinkButton icon={LogIn} to="/" variant="secondary" className="mk-hero__btn">Choose your app</LinkButton>
        </div>
      </Hero>
      <Tabs page label="What you can do" tabs={TABS} />
    </>
  )
}
