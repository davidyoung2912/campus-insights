import { HERO_LOGOS } from '../../ui/heroLogos'
import { Link } from 'react-router'
import { useSession } from '../../../../shared/auth/useSession'
import { PRODUCTS } from '../../../../shared/product/product'
import { Companion } from '../../../../shared/ui/Companion'
import type { CompanionPose } from '../../../../shared/ui/companionPoses'
import { LinkButton } from '../../../../shared/ui/Button'
import { BookOpen, CalendarDays, CircleUser, ClipboardCheck, Compass, KeyRound, LogIn, Users, Wrench, type LucideIcon } from '../../../../shared/ui/icons'
import { Band, Checklist, FaqList, Hero } from '../../ui/Blocks'
import { SiteTable } from '../../ui/Blocks'
import { Tabs } from '../../ui/Tabs'
import type { SitePage } from '../../domain/content'
import { LIVING_ACCOUNTS } from '../../../../shared/living/livingAccounts'
import { chosenLivingState } from '../../../../shared/living/livingChosen'
import { LIVING_INTROS } from '../../../../shared/living/livingIntros'
import {
  ACK_RULES, CATALOGUE_COUNTS, CHANNELS, COMMUNITY_ITEMS, FIX_STEPS, GUARANTOR_ITEMS, NOTIFICATION_CATEGORIES, OVERVIEW_FAQ, OVERVIEW_POINTS, PHASE_ITEMS, LIVE_ROUTES, PREVIEW_ROUTES, PRIVACY_POINTS,
  QUIET_HOURS, RENEW_ITEMS, TOUCHPOINT_KINDS, WORKING, type Availability, type Item,
} from '../domain/content'

const living = PRODUCTS.living

/** A badge from assets/logos instead of Hudson in a pose, where one matches the page. */
const Badge2 = ({ src }: { src: string }) => <img src={src} alt="" width={240} height={240} className="mk-hero__art mk-hero__art--logo" />

function Art({ pose }: { pose: CompanionPose }) {
  return <Companion pose={pose} size={240} className="mk-hero__art" product="living" />
}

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

const PLANNED_LEAD = 'Nothing on this page works yet. It says what is planned, so you can judge the idea; the status of each part is marked.'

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
      <Band id="tsr" title={living.slogan} lead="Three ideas behind every page.">
        <ul className="mk-grid">
          {OVERVIEW_POINTS.map((p) => <li key={p.title} className="mk-tile"><h3>{p.title}</h3><p>{p.text}</p></li>)}
        </ul>
      </Band>
      <Band id="today" tone="warm" title="What works today" lead="Described honestly: what you can do now, and what is still a plan.">
        <Items items={WORKING.slice(0, 4)} />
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

const statusOf = (route: string): Availability => (route === '/living/updates' || LIVE_ROUTES.includes(route) ? 'Working' : PREVIEW_ROUTES.includes(route) ? 'Preview' : 'Planned')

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
      <Band id="fix" title="Three steps" lead={PLANNED_LEAD}><Items items={FIX_STEPS} /></Band>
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

export function Community({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="idea" kicker="Community" art={<Art pose="celebrate" />} />
      <Band id="community" title="Planned" lead={`${PLANNED_LEAD} The first page of this phase is a preview of the events list.`}><Items items={COMMUNITY_ITEMS} /></Band>
    </>
  )
}

export function Renew({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="thinking" kicker="Renew and move out" art={<Art pose="thinking" />} />
      <Band id="renew" title="Two decisions, made calmly" lead="Renewal and move-out are each a phase of their own. Their first pages are previews; the rest is planned."><Items items={RENEW_ITEMS} /></Band>
    </>
  )
}

export function Guarantors({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="idea" kicker="Parents and guarantors" art={<Art pose="hello" />} />
      <Band id="guarantors" title="A plan, not a feature" lead="There is no guarantor account today. This is what is planned, and the rule behind it: a guarantor sees what the guarantee needs and nothing more."><Items items={GUARANTOR_ITEMS} /></Band>
    </>
  )
}

export function Try({ page }: { page: SitePage }) {
  const session = useSession()
  return (
    <>
      <Hero page={page} pose="wave" kicker="Try it" art={<Art pose="keys" />} />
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
    </>
  )
}

export function Privacy({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="thumbs-up" kicker="Privacy" art={<Art pose="thumbs-up" />} />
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
      <Hero page={page} pose="checklist" kicker="Status" art={<Art pose="checklist" />} />
      <Band id="counts" title="The map" lead={`The navigation has ${c.phases} phases, ${c.tabs} tabs and ${c.pages} pages. ${c.live} of those pages work (the first two phases), ${c.previews} are previews and the other ${c.pages - c.live - c.previews} are planned.`}>
        <p className="muted">Pages that are planned are in the app's navigation so the whole shape is visible, and each says so when opened.</p>
      </Band>
      <Band id="working" tone="warm" title="What works today"><Items items={WORKING} /></Band>
      <Band id="next" title="What is not built" lead="Reporting and tracking repairs, paying, signing, booking, roommate tools, renewal answers, deposits and guarantor access are planned. Hudson as a conversation, and the assistant on the staff side, are out of scope for now.">
        <p className="muted">Where staff will see and act on what residents tell the building is the next piece of work.</p>
      </Band>
    </>
  )
}
