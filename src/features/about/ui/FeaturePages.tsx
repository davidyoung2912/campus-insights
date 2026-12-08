import { LinkButton } from '../../../shared/ui/Button'
import { LogIn } from '../../../shared/ui/icons'
import { KIND_LABEL } from '../../../shared/widgets/logic/chartViews'
import type { SitePage } from '../domain/content'
import {
  ACTION_POINTS, CHART_POINTS, EVERYDAY_TOOLS, KEEPING_UP, LOOP, REVIEW_CARDS, ROOM_POINTS, SPOTLIGHTS, TAKE_AWAY, TOOL_POINTS, TOOL_SHELVES,
} from '../domain/latest'
import type { MascotPose } from '../../../shared/ui/mascotPoses'
import { Band, Checklist, Chips, Hero, PointGrid, SiteIcon, SpotlightRow, StepList } from './Blocks'

const POSES: Readonly<Record<string, MascotPose>> = { pricing: 'upward-trend', collections: 'calculating', turns: 'checklist', maintenance: 'analyzing' }

function SignIn() {
  return <div className="row"><LinkButton icon={LogIn} to="/" className="mk-hero__btn">Try it in the demo</LinkButton></div>
}

export function Operations({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="upward-trend" kicker="Operations"><SignIn /></Hero>
      <Band id="loop" title="From a number to something done" lead="A dashboard ends at the figure. Campus Insights carries on to the decision, the approval and the check afterwards.">
        <StepList steps={LOOP} />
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
    </>
  )
}

export function Tools({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="calculating" kicker="Tools and charts"><SignIn /></Hero>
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
      <Band id="charts" title="Charts that work as hard as you do" lead="The same figure can be a line, a bridge, a heat map or a timeline, whenever that reading is true.">
        <Chips items={Object.values(KIND_LABEL)} />
      </Band>
      <Band id="explore" tone="warm" title="Explore, present and share" lead="Everything here works on the charts already on your pages.">
        <PointGrid points={CHART_POINTS} />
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
