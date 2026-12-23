import { LinkButton } from '../../../shared/ui/Button'
import { Bell, CalendarDays, ChartColumn, ClipboardCheck, Download, FlaskConical, LayoutGrid, Lightbulb, ListChecks, LogIn, Presentation, TrendingUp, TriangleAlert, Wrench } from '../../../shared/ui/icons'
import { Tabs } from './Tabs'
import { BedsToTargetPreview, TurnBoardPreview } from './Interactive'
import { CAPABILITIES, type SitePage } from '../domain/content'
import { FORECAST_POINTS, RULE_GROUPS, YARDSTICK_ORDER } from '../domain/preview'
import { EVERYDAY } from '../domain/sections'
import { ApprovalPreview, ForecastPreview, ScorecardPreview, ThresholdPreview } from './Previews'
import {
  ACTION_POINTS, EVERYDAY_TOOLS, HANDOFFS, KEEPING_UP, REVIEW_CARDS, ROOM_POINTS, SHARING_LIMITS, SPOTLIGHTS, TAKE_AWAY, TEAM_STORY, TOOL_POINTS, TOOL_SHELVES, TWO_PEOPLE,
} from '../domain/latest'
import type { MascotPose } from '../../../shared/ui/mascotPoses'
import { Band, CapabilityCard, Checklist, Chips, Hero, PointGrid, SiteIcon, SpotlightRow } from './Blocks'
import { HERO_LOGOS } from './heroLogos'
import { TopicCards } from './ExpansionPages'

const POSES: Readonly<Record<string, MascotPose>> = { pricing: 'upward-trend', collections: 'calculating', turns: 'checklist', maintenance: 'analyzing' }

function SignIn() {
  return <div className="row"><LinkButton icon={LogIn} to="/sign-in" className="mk-hero__btn">Try it in the demo</LinkButton></div>
}

export function Product({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="upward-trend" kicker="Products" logo={HERO_LOGOS.product}><SignIn /></Hero>
      <Band id="stands" title="Every figure says how it stands" lead="A number alone is not news. Each measure is judged against a stated yardstick, listed worst first, and has a page of its own with the properties behind it.">
        <ol className="mk-yard" aria-label="What a measure is judged against, in order">{YARDSTICK_ORDER.map((y) => <li key={y}>{y}</li>)}</ol>
        <ScorecardPreview />
      </Band>
      <Band id="work" tone="warm" title="Do the work" lead="The daily pages, the reviews that end in a decision and everything else it covers.">
        <Tabs label="Do the work" tabs={[
          { label: 'Daily pages', icon: CalendarDays, content: (
            <>
              <p className="mk-lead">Where property, leasing and facilities teams spend their week.</p>
              <TurnBoardPreview />
              {SPOTLIGHTS.map((s) => <SpotlightRow key={s.id} spotlight={s} pose={POSES[s.id] ?? 'winston'} />)}
            </>
          ) },
          { label: 'Reviews', icon: ClipboardCheck, content: (
            <>
              <p className="mk-lead">Each review is figures, charts and lists whose rows offer actions. You are offered only what your role may do, and the person who asks is never the one who approves.</p>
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
            </>
          ) },
          { label: 'Everything it covers', icon: LayoutGrid, content: (
            <>
              <p className="mk-lead">One scope model, one set of definitions and one way of labelling a figure, so moving between areas feels like one product.</p>
              <ul className="mk-grid mk-grid--3">{CAPABILITIES.map((c) => <CapabilityCard key={c.title} c={c} />)}</ul>
            </>
          ) },
          { label: 'Everyday tools', icon: Wrench, content: (
            <>
              <PointGrid points={EVERYDAY} />
            </>
          ) },
        ]} />
      </Band>
      <Band id="work-pages" title="The work, part by part" lead="Each part of the work has a page of its own, with what you see, what you can do, where to find it and what it will not do.">
        <TopicCards />
      </Band>
      <Band id="ahead" title="It looks ahead for you" lead="Warnings before you go looking, and forecasts that are checked.">
        <Tabs label="Looking ahead" tabs={[
          { label: 'Warning rules', icon: TriangleAlert, content: (
            <>
              <p className="mk-lead">Sixty kinds of rule run every hour and raise an exception you can turn into an action. The thresholds are starting values a data administrator can change.</p>
              <ThresholdPreview />
              <div className="mk-grid">
                {RULE_GROUPS.map((g) => (
                  <section key={g.title} className="mk-view">
                    <h3>{g.title}</h3>
                    <ul className="mk-checks">{g.rules.map((r) => <li key={r.kind}>{r.text}</li>)}</ul>
                  </section>
                ))}
              </div>
            </>
          ) },
          { label: 'Forecasts', icon: TrendingUp, content: (
            <>
              <p className="mk-lead">Most forecasts are never checked. These are.</p>
              <div className="mk-gallery">
                <ForecastPreview />
                <Checklist items={FORECAST_POINTS} />
              </div>
            </>
          ) },
        ]} />
      </Band>
    </>
  )
}

export function Tools({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="calculating" kicker="Tools" logo={HERO_LOGOS.tools}><SignIn /></Hero>
      <Band id="drawer" title="An instrument for the question in front of you" lead="Open the Tools drawer on any page. What it offers first depends on the page you are on and the role you hold.">
        <PointGrid points={TOOL_POINTS} />
      </Band>
      <Band id="try-one" title="Try one" lead="Drag the sliders and watch the working change.">
        <BedsToTargetPreview />
      </Band>
      <Band id="shelves" tone="warm" title="On the shelves" lead="Six everyday tools for everyone, and fifty-four that calculate on the server for the roles that need them.">
        <section className="mk-group" aria-labelledby="shelf-everyday">
          <h3 id="shelf-everyday">Everyday</h3>
          <Chips items={EVERYDAY_TOOLS} />
        </section>
        {TOOL_SHELVES.map((s, i) => (
          <section key={s.title} className="mk-group" aria-labelledby={`shelf-${i}`}>
            <h3 id={`shelf-${i}`}>{s.title}</h3>
            <Chips items={s.more ? [...s.tools, `And ${s.more} more`] : s.tools} />
          </section>
        ))}
      </Band>
      <Band id="planners-tools" tone="warm" title="When one answer is not enough" lead="Planners draft a whole schedule or choice for you to edit and accept, and automations draft the next step when a warning fires.">
        <div className="row"><LinkButton icon={Lightbulb} to="/about/planners">See the planners</LinkButton><LinkButton icon={FlaskConical} to="/about/rehearse" variant="secondary">Rehearse and predict</LinkButton></div>
      </Band>
      <Band id="charts" title="And fifty-five ways to draw it" lead="Switch views, explore, present and share, wherever a reading is true.">
        <div className="row"><LinkButton icon={ChartColumn} to="/about/charts">Try the charts</LinkButton></div>
      </Band>
    </>
  )
}

export function Teamwork({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="celebration" kicker="Teamwork" logo={HERO_LOGOS.together}><SignIn /></Hero>
      <Band id="two" title="Two people, enforced" lead="Play either person and try to approve.">
        <ApprovalPreview />
      </Band>
      <Band id="story" title="One problem, followed through" lead="A made-up Monday, from the signal to the proof. Each step is something the demonstration does today.">
        <ol className="mk-steps">
          {TEAM_STORY.map((s) => <li key={s.title}><p className="mk-tag">{s.who}</p><h3>{s.title}</h3><p>{s.text}</p></li>)}
        </ol>
      </Band>
      <Band id="together" tone="warm" title="Working together" lead="Actions, meetings, alerts and exports, all tied to the records they are about.">
        <Tabs label="Working together" tabs={[
          { label: 'Actions', icon: ListChecks, content: (
            <>
              <p className="mk-lead">Work does not stay with whoever noticed it.</p>
              <PointGrid points={ACTION_POINTS} />
            </>
          ) },
          { label: 'In the room', icon: Presentation, content: (
            <>
              <p className="mk-lead">Meetings, decisions and what everyone saw at the time.</p>
              <PointGrid points={ROOM_POINTS} />
            </>
          ) },
          { label: 'Keeping up', icon: Bell, content: (
            <>
              <p className="mk-lead">The app brings you what moved, so you do not have to go looking.</p>
              <PointGrid points={KEEPING_UP} />
            </>
          ) },
          { label: 'Taking it with you', icon: Download, content: (
            <>
              <p className="mk-lead">Delivery stays inside the app: no email and no public links.</p>
              <Checklist items={TAKE_AWAY} />
            </>
          ) },
        ]} />
      </Band>
      <Band id="second" title="Where a second person is required" lead="Self-approval is closed off in the server, in each of these places.">
        <PointGrid points={TWO_PEOPLE} />
      </Band>
      <Band id="handoffs" tone="warm" title="Who hands what to whom" lead="Typical routes between roles. Permissions decide what anyone can actually pick up.">
        <ul className="mk-grid mk-grid--3">
          {HANDOFFS.map((h) => <li key={h.from + h.to} className="mk-tile"><h3>{h.from} to {h.to}</h3><p>{h.what}</p></li>)}
        </ul>
      </Band>
      <Band id="limits" title="Sharing without leaking" lead="The limits that let people hand work around freely.">
        <Checklist items={SHARING_LIMITS} />
      </Band>
    </>
  )
}
