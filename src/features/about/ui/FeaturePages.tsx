import { LinkButton } from '../../../shared/ui/Button'
import { ChartColumn, LogIn } from '../../../shared/ui/icons'
import { CAPABILITIES, type SitePage } from '../domain/content'
import { FORECAST_POINTS, RULE_GROUPS, YARDSTICK_ORDER } from '../domain/preview'
import { EVERYDAY } from '../domain/sections'
import { ApprovalPreview, ForecastPreview, ScorecardPreview } from './Previews'
import {
  ACTION_POINTS, EVERYDAY_TOOLS, KEEPING_UP, REVIEW_CARDS, ROOM_POINTS, SPOTLIGHTS, TAKE_AWAY, TOOL_POINTS, TOOL_SHELVES,
} from '../domain/latest'
import type { MascotPose } from '../../../shared/ui/mascotPoses'
import { Band, CapabilityCard, Checklist, Chips, Hero, PointGrid, SiteIcon, SpotlightRow } from './Blocks'

const POSES: Readonly<Record<string, MascotPose>> = { pricing: 'upward-trend', collections: 'calculating', turns: 'checklist', maintenance: 'analyzing' }

function SignIn() {
  return <div className="row"><LinkButton icon={LogIn} to="/" className="mk-hero__btn">Try it in the demo</LinkButton></div>
}

export function Product({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="upward-trend" kicker="Product"><SignIn /></Hero>
      <Band id="stands" title="Every figure says how it stands" lead="A number alone is not news. Each measure is judged against a stated yardstick, listed worst first, and has a page of its own with the properties behind it.">
        <ol className="mk-yard" aria-label="What a measure is judged against, in order">{YARDSTICK_ORDER.map((y) => <li key={y}>{y}</li>)}</ol>
        <ScorecardPreview />
      </Band>
      <Band id="daily" tone="warm" title="Four pages for the daily work" lead="Where property, leasing and facilities teams spend their week.">
        {SPOTLIGHTS.map((s) => <SpotlightRow key={s.id} spotlight={s} pose={POSES[s.id] ?? 'winston'} />)}
      </Band>
      <Band id="reviews" title="Eight reviews that end in a decision" lead="Each review is figures, charts and lists whose rows offer actions. You are offered only what your role may do, and the person who asks is never the one who approves.">
        <ul className="mk-grid mk-grid--3">
          {REVIEW_CARDS.map((r) => (
            <li key={r.code} className="mk-tile mk-tile--tall">
              <SiteIcon name={r.icon} />
              <h3>{r.title}</h3>
              <p className="mk-tile__lead">{r.see}</p>
              <ul className="mk-checks">{r.act.map((a) => <li key={a}>{a}</li>)}</ul>
            </li>
          ))}
        </ul>
      </Band>
      <Band id="watch" tone="warm" title="It watches so you do not have to" lead="Twenty-eight kinds of rule run every hour and raise an exception you can turn into an action. The thresholds are starting values a data administrator can change.">
        <div className="mk-grid">
          {RULE_GROUPS.map((g) => (
            <section key={g.title} className="mk-view">
              <h3>{g.title}</h3>
              <ul className="mk-checks">{g.rules.map((r) => <li key={r.kind}>{r.text}</li>)}</ul>
            </section>
          ))}
        </div>
      </Band>
      <Band id="forecasts" title="Forecasts that are marked against reality" lead="Most forecasts are never checked. These are.">
        <div className="mk-gallery">
          <ForecastPreview />
          <Checklist items={FORECAST_POINTS} />
        </div>
      </Band>
      <Band id="cap" tone="warm" title="Everything it covers" lead="One scope model, one set of definitions and one way of labelling a figure, so moving between areas feels like one product.">
        <ul className="mk-grid mk-grid--3">{CAPABILITIES.map((c) => <CapabilityCard key={c.title} c={c} />)}</ul>
      </Band>
      <Band id="everyday" title="The everyday tools around the numbers">
        <PointGrid points={EVERYDAY} />
      </Band>
    </>
  )
}

export function Tools({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="calculating" kicker="Tools"><SignIn /></Hero>
      <Band id="drawer" title="An instrument for the question in front of you" lead="Open the Tools drawer on any page. What it offers first depends on the page you are on and the role you hold.">
        <PointGrid points={TOOL_POINTS} />
      </Band>
      <Band id="shelves" tone="warm" title="On the shelves" lead="Six everyday tools for everyone, and thirty that calculate on the server for the roles that need them.">
        <section className="mk-group" aria-labelledby="shelf-everyday">
          <h3 id="shelf-everyday">Everyday</h3>
          <Chips items={EVERYDAY_TOOLS} />
        </section>
        {TOOL_SHELVES.map((s, i) => (
          <section key={s.title} className="mk-group" aria-labelledby={`shelf-${i}`}>
            <h3 id={`shelf-${i}`}>{s.title}</h3>
            <Chips items={s.tools} />
          </section>
        ))}
      </Band>
      <Band id="charts" title="And twenty-five ways to draw it" lead="Switch views, explore, present and share, wherever a reading is true.">
        <div className="row"><LinkButton icon={ChartColumn} to="/about/charts">Try the charts</LinkButton></div>
      </Band>
    </>
  )
}

export function Teamwork({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="celebration" kicker="Teamwork"><SignIn /></Hero>
      <Band id="actions" title="Actions more than one person can work" lead="Work does not stay with whoever noticed it.">
        <PointGrid points={ACTION_POINTS} />
      </Band>
      <Band id="two" title="Two people, enforced" lead="Play either person and try to approve.">
        <ApprovalPreview />
      </Band>
      <Band id="room" tone="warm" title="In the room and after it" lead="Meetings, decisions and what everyone saw at the time.">
        <PointGrid points={ROOM_POINTS} />
      </Band>
      <Band id="keeping" title="Keeping up without chasing" lead="The app brings you what moved, so you do not have to go looking.">
        <PointGrid points={KEEPING_UP} />
      </Band>
      <Band id="away" tone="warm" title="Taking it with you" lead="Delivery stays inside the app: no email and no public links.">
        <Checklist items={TAKE_AWAY} />
      </Band>
    </>
  )
}
