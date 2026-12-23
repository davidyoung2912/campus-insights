import { HERO_LOGOS } from '../../ui/heroLogos'
import { Link } from 'react-router'
import { useSession } from '../../../../shared/auth/useSession'
import { PRODUCTS } from '../../../../shared/product/product'
import { LinkButton } from '../../../../shared/ui/Button'
import { BookOpen, CalendarDays, CircleUser, ClipboardCheck, Compass, KeyRound, LogIn, Users, Wrench, type LucideIcon } from '../../../../shared/ui/icons'
import { Band, Checklist, FaqList, Hero } from '../../ui/Blocks'
import { SiteTable } from '../../ui/Blocks'
import { Tabs } from '../../ui/Tabs'
import { DataScopePromo } from '../../../../shared/datascope/DataScopePromo'
import { SCOPE_PLANS } from '../../domain/datascope'
import { NextPlanPage } from '../../constituent/ui/NextPlanPage'
import type { SitePage } from '../../domain/content'
import { LIVING_ACCOUNTS, LIVING_ROLE_ACCOUNTS } from '../../../../shared/living/livingAccounts'
import { chosenLivingState } from '../../../../shared/living/livingChosen'
import { LIVING_INTROS } from '../../../../shared/living/livingIntros'
import {
  ACK_RULES, CATALOGUE_COUNTS, CHANNELS, COMMUNITY_ITEMS, FIX_STEPS, GUARANTOR_ITEMS, NOTIFICATION_CATEGORIES, OVERVIEW_FAQ, OVERVIEW_POINTS, PHASE_ITEMS, LIVE_ROUTES, PREVIEW_ROUTES, PRIVACY_POINTS,
  ACCESS_ASKS, ACCESS_FAQ, ACCESS_PRIVACY, ASK_OPTIONS, ASK_RULES, ASK_SCENARIOS, ASK_STEPS, QUIET_HOURS, RENEW_ITEMS, TOUCHPOINT_KINDS, WORKING, type Availability, type Item,
} from '../domain/content'

const living = PRODUCTS.living

/** The badge from assets/logos that each Campus Living About page shows in its banner. */
const Badge2 = ({ src }: { src: string }) => <img src={src} alt="" width={240} height={240} className="mk-hero__art mk-hero__art--logo" />

const Badge = ({ status }: { status: Availability }) => <p className="mk-tag">{status}</p>

function Items({ items }: { items: readonly Item[] }) {
  return (
    <ul className="mk-grid">
      {items.map((i) => (
        <li key={i.title} className="mk-tile">
          <Badge status={i.status} />
          <h3>{i.title}</h3>
          <p>{i.text}</p>
        </li>
      ))}
    </ul>
  )
}

export function Overview({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="wave" kicker={living.name} art={<Badge2 src={HERO_LOGOS.livingOverview} />}>
        <p className="mk-hero__body">Campus Living is the resident side of this demonstration: one place to see what is due, what is waiting and what to do next, following where you are in your lease. {living.slogan}</p>
        <div className="row">
          <LinkButton icon={Compass} to="/living/about/try" className="mk-hero__btn">Meet the residents</LinkButton>
          <LinkButton icon={CalendarDays} to="/living/about/journey" variant="secondary" className="mk-hero__btn">See the journey</LinkButton>
        </div>
      </Hero>
      <Band id="scope" title="For the building team: DataScope" lead="Residents do not have it. The community manager uses it to plan from what happened.">
        <DataScopePromo to="/living/about/datascope" title={SCOPE_PLANS.living.headline} text={SCOPE_PLANS.living.lead} questions={SCOPE_PLANS.living.questions} />
      </Band>
      <Band id="tsr" title={living.slogan} lead="Three ideas behind every page.">
        <ul className="mk-grid">
          {OVERVIEW_POINTS.map((p) => <li key={p.title} className="mk-tile"><h3>{p.title}</h3><p>{p.text}</p></li>)}
        </ul>
      </Band>
      <Band id="today" tone="warm" title="What works today" lead="Described honestly: what you can do now, and what is still a plan.">
        <Items items={WORKING.slice(0, 4)} />
        <p>New: <Link to="/living/about/ask">ask the office</Link> to confirm your arrival, change room, add parking or a pet, request an accommodation or report a lockout.</p>
        <p><Link to="/living/about/status">See everything that works, and everything that does not yet</Link></p>
      </Band>
      <Band id="faq" title="Questions">
        <FaqList items={OVERVIEW_FAQ} />
      </Band>
    </>
  )
}

const PHASE_ICONS: Readonly<Record<string, LucideIcon>> = { PRE_ARRIVAL: CalendarDays, MOVE_IN: KeyRound, DAILY: Wrench, COMMUNITY: Users, RENEWAL: ClipboardCheck, MOVE_OUT: BookOpen }
const PHASE_NAMES: Readonly<Record<string, string>> = { PRE_ARRIVAL: 'Pre-Arrival', MOVE_IN: 'Move-In', DAILY: 'Daily Routine', COMMUNITY: 'Community', RENEWAL: 'Renewal', MOVE_OUT: 'Move-Out' }

const statusOf = (route: string): Availability => (route === '/living/updates' || route === '/living/me' || LIVE_ROUTES.includes(route) ? 'Working' : PREVIEW_ROUTES.includes(route) ? 'Preview' : 'Planned')

export function Journey({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="wave" kicker="Your journey" art={<Badge2 src={HERO_LOGOS.livingJourney} />} />
      <Band id="phases" title="Six phases" lead={`The server decides which phase you are in and so which tabs you see. ${PHASE_ITEMS}`}>
        <Tabs
          label="Lease phases"
          tabs={LIVING_INTROS.map((i) => ({
            label: PHASE_NAMES[i.stageCode] ?? i.stageCode,
            icon: PHASE_ICONS[i.stageCode] ?? CalendarDays,
            content: (
              <div>
                <h3>{i.subtext}</h3>
                {i.intro.map((p) => <p key={p}>{p}</p>)}
                <h4>What is happening</h4>
                <Checklist items={i.happening} />
                <h4>What the app will do for you</h4>
                <ul className="mk-grid">
                  {i.features.map((f) => <li key={f.title} className="mk-tile"><Badge status={statusOf(f.route)} /><h3>{f.title}</h3><p>{f.text}</p></li>)}
                </ul>
              </div>
            ),
          }))}
        />
      </Band>
    </>
  )
}

export function Fix({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="idea" kicker="Fix it fast" art={<Badge2 src={HERO_LOGOS.livingFix} />} />
      <Band id="fix" title="Three steps" lead="These work in the demonstration, on synthetic data. A demonstration button stands in for the property team."><Items items={FIX_STEPS} /></Band>
    </>
  )
}

export function Loop({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="idea" kicker="Always in the loop" art={<Badge2 src={HERO_LOGOS.livingLoop} />} />
      <Band id="kinds" title="Five kinds of update" lead="All of this works today in the Updates inbox. The ones that need you come first.">
        <SiteTable caption="The five kinds of update" head={['Kind', 'What it is']} rows={TOUCHPOINT_KINDS.map((k) => [k.kind, k.text])} />
      </Band>
      <Band id="confirm" tone="warm" title="Confirming is a choice" lead="Where you are asked to agree to something, these rules hold.">
        <Checklist items={ACK_RULES} />
      </Band>
      <Band id="limits" title="How often, and when" lead="You choose which kinds of message reach you and how. Only the in-app inbox is real here; the other channels are simulated, and a log shows what would have been sent.">
        <SiteTable caption="Kinds of message" head={['Kind', 'What it covers']} rows={NOTIFICATION_CATEGORIES.map((c) => [c.label, c.text])} />
        <p>Channels: {CHANNELS.map((c) => `${c.label}${c.real ? '' : ' (simulated)'}`).join(', ')}. Quiet hours start at {QUIET_HOURS.start} and end at {QUIET_HOURS.end} unless you change them; urgent messages ignore them.</p>
      </Band>
    </>
  )
}

export function Ask({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="idea" kicker="Ask the office" />
      <Band id="steps" title="Four steps" lead="It works today on the Me page, on fictional data.">
        <ol className="mk-grid">{ASK_STEPS.map((s, n) => <li key={s.title} className="mk-tile"><p className="mk-tag">Step {n + 1}</p><h3>{s.title}</h3><p>{s.text}</p></li>)}</ol>
      </Band>
      <Band id="kinds" tone="warm" title="The eight things you can ask" lead="Each goes to the Campus Insights review that handles it.">
        <SiteTable caption="What a resident can ask the office" head={['You ask', 'You pick', 'The office sees it in', 'Good to know']}
          rows={ASK_OPTIONS.map((a) => [a.label, a.choices.length ? a.choices.join(', ') : 'Nothing to pick', a.goesTo, a.note])} />
      </Band>
      <Band id="moments" title="Three moments" lead="How it fits a year.">
        <Tabs label="Moments" tabs={ASK_SCENARIOS.map((s, n) => ({ label: s.who, icon: [CalendarDays, Wrench, ClipboardCheck][n] ?? CalendarDays, content: <Checklist items={s.steps} /> }))} />
      </Band>
      <Band id="rules" tone="warm" title="The rules"><Checklist items={ASK_RULES} /></Band>
      <Band id="more" title="Keep reading">
        <p>For accommodations, lockouts and fobs see <Link to="/living/about/access">Access and lockouts</Link>. For messages back to you see <Link to="/living/about/loop">Always in the loop</Link>.</p>
      </Band>
    </>
  )
}

export function Access({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="thumbs-up" kicker="Access and lockouts" />
      <Band id="asks" title="What you can ask or report" lead="From Ask the office on Me. Each says whether it works or is still planned."><Items items={ACCESS_ASKS} /></Band>
      <Band id="privacy" tone="warm" title="Handled with care" lead="These are the records where care matters most."><Checklist items={ACCESS_PRIVACY} /></Band>
      <Band id="faq" title="Questions"><FaqList items={ACCESS_FAQ} /></Band>
    </>
  )
}

export function Community({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="idea" kicker="Community" art={<Badge2 src={HERO_LOGOS.livingCommunity} />} />
      <Band id="community" title="What you can do" lead="Each part says whether it works or is still planned."><Items items={COMMUNITY_ITEMS} /></Band>
    </>
  )
}

export function Renew({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="thinking" kicker="Renew and move out" art={<Badge2 src={HERO_LOGOS.livingRenew} />} />
      <Band id="renew" title="Two decisions, made calmly" lead="Renewal and move-out are each a phase of their own. Both work in the demonstration, on fictional data."><Items items={RENEW_ITEMS} /></Band>
    </>
  )
}

export function Guarantors({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="idea" kicker="Parents and guarantors" art={<Badge2 src={HERO_LOGOS.livingGuarantors} />} />
      <Band id="guarantors" title="A plan, not a feature" lead="There is no guarantor account today. This is what is planned, and the rule behind it: a guarantor sees what the guarantee needs and nothing more."><Items items={GUARANTOR_ITEMS} /></Band>
    </>
  )
}

export function Next({ page }: { page: SitePage }) {
  return <NextPlanPage id="living" page={page} statusPath="/living/about/status" />
}

export function Try({ page }: { page: SitePage }) {
  const session = useSession()
  return (
    <>
      <Hero page={page} pose="wave" kicker="Try it" art={<Badge2 src={HERO_LOGOS.livingTry} />} />
      <Band id="residents" title="Six fictional residents" lead="Each is at a different point of the lease, so each sees different tabs. Choosing one takes you to the sign-in page with that resident marked; you still press the button.">
        {session && <p className="muted">You are signed in. Sign out first to try another resident.</p>}
        <ul className="mk-grid">
          {LIVING_ACCOUNTS.map((a) => (
            <li key={a.username} className="mk-tile">
              <p className="mk-tag">{a.phaseLabel}</p>
              <h3>{a.name}</h3>
              <p>{a.story}</p>
              {!session && <LinkButton icon={LogIn} to={living.signInPath} state={chosenLivingState(a.username)} variant="secondary" className="mk-try">Try as {a.name}</LinkButton>}
            </li>
          ))}
        </ul>
        <p className="row"><LinkButton icon={CircleUser} to={living.signInPath}>Go to sign in</LinkButton></p>
      </Band>
      <Band id="team" tone="warm" title="A roommate and the team" lead="A roommate and three people who work for the community. Each sees only their own role. On the sign-in page they are under Demonstration Roommate and Team.">
        <ul className="mk-grid">
          {LIVING_ROLE_ACCOUNTS.map((a) => (
            <li key={a.username} className="mk-tile">
              <p className="mk-tag">{a.role}</p>
              <h3>{a.name}</h3>
              <p>{a.story}</p>
            </li>
          ))}
        </ul>
      </Band>
    </>
  )
}

export function Architecture({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="checklist" kicker="Architecture" />
      <Band id="platform" title="One platform, eleven apps" lead={`${living.name} shares its API, database and design system with the other Campus apps, and keeps its own address, install and audience.`}>
        <ul className="mk-grid">
          <li className="mk-tile"><h3>One API</h3><p>A C# REST API under /api/v1. Every read and write goes through it, and each route checks the permission and the scope of the person asking.</p></li>
          <li className="mk-tile"><h3>One database</h3><p>SQL Server, reached only through hand-written, parameterized queries. Public identifiers are used in routes; internal keys never leave the server.</p></li>
          <li className="mk-tile"><h3>A thin client</h3><p>A React app that draws what the server returns. It keeps no data store of its own, only display settings and the signed-in session.</p></li>
        </ul>
      </Band>
      <Band id="own" tone="warm" title="Its own space" lead={`${living.name} lives at /living, installs as its own app and signs in on its own page.`}>
        <p>Resident accounts are their own access domain: a resident reaches only their own record, and no staff account reaches Living. What a resident sees follows the phase of their lease.</p>
      </Band>
      <Band id="demo" title="A demonstration"><p>Every resident, building, unit and figure is fictional, every connection to another system is simulated, and nothing here connects to a real company system.</p></Band>
    </>
  )
}

export function Trust({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="thumbs-up" kicker="Trust" />
      <Band id="rely" title="What you can rely on">
        <Checklist items={[
          'A page that is not built is marked Preview or Planned and says so when opened.',
          'Acknowledging a notice needs an explicit tick and shows the wording version. Silence is never taken as agreement, and a dispute keeps the item open.',
          'A notice, update or request says what it is, who it is from and when.',
          'Nothing is sent from the demonstration: delivery logs are worked out, not real messages.',
        ]} />
      </Band>
      <Band id="gaps" tone="warm" title="Honest gaps" lead="A gap is stated, not hidden."><p>The assistant on the staff side and an open conversation with Hudson are not built, and nothing here describes a real company.</p></Band>
    </>
  )
}

export function Privacy({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="thumbs-up" kicker="Privacy" art={<Badge2 src={HERO_LOGOS.livingPrivacy} />} />
      <Band id="privacy" title="What is kept, and who sees it" lead="Each of these is how the demonstration works today, except where it says planned.">
        <ul className="mk-grid">{PRIVACY_POINTS.map((p) => <li key={p.title} className="mk-tile"><h3>{p.title}</h3><p>{p.text}</p></li>)}</ul>
      </Band>
    </>
  )
}

export function Status({ page }: { page: SitePage }) {
  const c = CATALOGUE_COUNTS
  return (
    <>
      <Hero page={page} pose="checklist" kicker="Status" art={<Badge2 src={HERO_LOGOS.livingStatus} />} />
      <Band id="counts" title="The map" lead={`The navigation has ${c.phases} phases, ${c.tabs} tabs and ${c.pages} pages. ${c.live} of those pages work, ${c.previews} are previews and ${c.pages - c.live - c.previews} are planned.`}>
        <p className="muted">Pages that are planned are in the app's navigation so the whole shape is visible, and each says so when opened.</p>
      </Band>
      <Band id="working" tone="warm" title="What works today"><Items items={WORKING} /></Band>
      <Band id="next" title="What is not built" lead="Paying, signing and moving money are planned. An open conversation with Hudson, and the assistant on the staff side, are out of scope for now.">
        <p className="muted">What you ask from Me already reaches the matching staff review. A front desk entry for lockouts, and a notice to a resident about a conduct case, are not built.</p>
      </Band>
    </>
  )
}
