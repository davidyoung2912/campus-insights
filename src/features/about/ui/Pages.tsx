import type { StatusWord } from '../domain/statusCell'
import { StatusBubble } from './StatusBubble'
import { LinkButton } from '../../../shared/ui/Button'
import { DEMO_ACCOUNTS } from '../../../shared/auth/demoAccounts'
import { ASSISTANT_POINTS, FRESHNESS_LABELS, PILLARS, ROLE_BLURBS, ROLE_GROUPS, SECURITY_POINTS, STATS, STORIES, SYNTHETIC_NOTE, TOUR, TRUST_POINTS, type SitePage } from '../domain/content'
import {
  A11Y_POINTS, ANATOMY, ASK_EXAMPLES, ASK_STEPS, ASK_WONT, ASSISTANT_FAQ, BUILD_PHASES, CONTRASTS, COVERAGE, DECISIONS, DEMO_FAQ, DOMAINS, DUTIES, FAMILIES, GOVERNANCE, GUARDS, HOOD,
  HOW_IT_WORKS, MORE_TOUR, NOT_CLAIMED, ONE_QUESTION, OVERVIEW_FAQ, PIPELINE, PROBLEMS, RULES, SESSION_STEPS, TRY_THESE, VIGNETTES, WORKSPACE_POINTS, REQUIREMENT_SOURCES
} from '../domain/sections'
import { WinstonPreview } from './Previews'
import { TopicCards } from './ExpansionPages'
import { EXPANSION_GAPS, TOPICS } from '../domain/expansion'
import { LOOP, NEW_DOORS, PREPARED_STEPS, PROOF, WINSTON_MOMENTS } from '../domain/latest'
import { DataScopePromo } from '../../../shared/datascope/DataScopePromo'
import { SCOPE_PLANS } from '../domain/datascope'
import { Band, Checklist, FaqList, Hero, PointGrid, SiteTable, StepList } from './Blocks'
import { Link } from 'react-router'
import { Ban, BadgeCheck, BookOpen, CalendarDays, ClipboardCheck, Columns2, Compass, Database, Grid3x3, Info, KeyRound, Landmark, Layers, Lock, LogIn, MessageCircleQuestion, MessageSquare, Play, ShieldCheck, SquarePen, TrendingUp, TriangleAlert, Users, Workflow, Wrench, type LucideIcon } from '../../../shared/ui/icons'
import { SITE_PAGES } from '../domain/content'
import { TRACK_OF, TRACKS, type Track } from '../domain/path'
import { Tabs } from './Tabs'
import { A11Y_AUTOMATED, A11Y_OPEN, DECISION_GROUPS, READINESS_ROWS, SECURITY_DATABASE, SECURITY_EDGES, SECURITY_FRICTION, SECURITY_GAPS, TRUST_INTELLIGENCE, UNTUNED } from '../domain/assurance'
import { DetailsView, NextView, SubPages } from './EnginePages'
import { WINSTON_DETAILS, WINSTON_FUTURE, WINSTON_NEXT } from '../domain/engines'
import { NextTeaser } from './NextPages'
import { HERO_LOGOS } from './heroLogos'
import { RoleIntro } from './RoleIntro'
import { TryAs } from './TryAs'
import { InterestPicker } from './Interactive'
import { deviceStore } from '../../../shared/data/deviceStorage'
import { readInterest } from '../domain/interactive'

export function Overview({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="presenting" logo={HERO_LOGOS.overview}>
        <p className="mk-hero__body">
          See how a student-housing portfolio is leasing, filling and performing. Then price it, chase it, fix it and approve it in the same place, with tools and Winston beside you and every figure traceable.
        </p>
        <div className="row">
          <LinkButton icon={Compass} to="/about/demo" className="mk-hero__btn">Take the tour</LinkButton>
          <LinkButton icon={Layers} to="/about/story" variant="secondary" className="mk-hero__btn">Follow one problem</LinkButton>
        </div>
      </Hero>
      <section className="mk-stats" aria-label="The demonstration portfolio">
        <ul className="mk-wrap mk-stats__list">
          {STATS.map((s) => <li key={s.label}><strong>{s.value}</strong><span>{s.label}</span></li>)}
        </ul>
      </section>
      <Band id="scope" title="New: DataScope" lead="The dashboard answers the first question. This is for the next one.">
        <DataScopePromo to="/about/datascope" title="See the figure. Then take it apart." text={SCOPE_PLANS.insights.lead} questions={SCOPE_PLANS.insights.questions.slice(0, 3)} />
      </Band>
      <Band id="you" title="What brings you here?" lead="Pick one and we will put it first. Everything else stays where it is.">
        <InterestPicker />
      </Band>
      <Band id="more" title="Where to start" lead="Six ways in, depending on what you care about.">
        <ul className="mk-grid">
          {NEW_DOORS.map((d) => (
            <li key={d.to} className="mk-tile mk-tile--link">
              <h3>{d.title}</h3>
              <p>{d.text}</p>
              <LinkButton icon={BookOpen} to={d.to} variant="secondary">Show me</LinkButton>
            </li>
          ))}
        </ul>
        <ul className="mk-also">
          {SITE_PAGES.filter((p) => ['charts', 'roles', 'trust', 'security', 'status', 'demo'].includes(p.path)).map((p) => <li key={p.path}><Link to={`/about/${p.path}`}>{p.label}</Link> <span className="muted">{p.summary}</span></li>)}
        </ul>
      </Band>
      <Band id="work-new" tone="warm" title="New: the work itself" lead="The product now does the work behind the figures. Eight pages, one for each part of it, and six stories that cross them.">
        <TopicCards />
      </Band>
      <NextTeaser />
      <section className="mk-stats" aria-label="What is in the product">
        <ul className="mk-wrap mk-stats__list">
          {PROOF.map((s) => <li key={s.label}><strong>{s.value}</strong><span>{s.label}</span></li>)}
        </ul>
      </section>
      <Band id="why" tone="warm" title="Why it matters">
        <Tabs label="Why it matters" tabs={[
          { label: 'The problem', icon: TriangleAlert, content: (
            <>
              <p className="mk-lead">The business runs on one calendar, many systems and a lot of sensitive information. Generic reporting struggles with all three.</p>
              <PointGrid points={PROBLEMS} />
            </>
          ) },
          { label: 'What is different', icon: BadgeCheck, content: (
            <>
              <p className="mk-lead">Student housing runs on a single, unforgiving calendar. A pace problem found in March is a vacancy problem in September. Campus Insights is built to find it early and to be believed when it does.</p>
              <PointGrid points={PILLARS} />
            </>
          ) },
          { label: 'How it works', icon: Workflow, content: (
            <>
              <p className="mk-lead">Four ideas, applied everywhere, are what make the rest of the product believable.</p>
              <StepList steps={HOW_IT_WORKS} />
              <StepList steps={LOOP} />
            </>
          ) },
          { label: 'Compared', icon: Columns2, content: (
            <>
              <p className="mk-lead">The difference between reporting that has to be defended and reporting that defends itself.</p>
              <SiteTable caption="Typical reporting compared with Campus Insights" head={['Topic', 'Typical reporting', 'Campus Insights']} rows={CONTRASTS.map((c) => [c.topic, c.before, c.after])} />
            </>
          ) },
        ]} />
      </Band>
      <Band id="practice" title="In practice" lead="Illustrative moments and patterns, using what the demonstration actually does.">
        <Tabs label="In practice" tabs={[
          { label: 'A day in the life', icon: CalendarDays, content: (
            <>
              <p className="mk-lead">Illustrative moments, using what the demonstration actually does.</p>
              <ul className="mk-vignettes">
                {VIGNETTES.map((v) => (
                  <li key={v.title} className="mk-vignette">
                    <p className="mk-tag">{v.time} · {v.who}</p>
                    <h3>{v.title}</h3>
                    <ul>{v.beats.map((b) => <li key={b}>{b}</li>)}</ul>
                    <p className="mk-vignette__close">{v.closing}</p>
                  </li>
                ))}
              </ul>
            </>
          ) },
          { label: 'Stories in the data', icon: BookOpen, content: (
            <>
              <p className="mk-lead">The synthetic portfolio is seeded with real-world patterns, so the product proves itself on the situations operators actually face.</p>
              <ul className="mk-grid mk-grid--3">
                {STORIES.map((s) => (
                  <li key={s.title} className="mk-tile">
                    <p className="mk-tag">{s.code}</p>
                    <h3>{s.title}</h3>
                    <p>{s.text}</p>
                  </li>
                ))}
              </ul>
            </>
          ) },
        ]} />
      </Band>
      <Band id="faq" title="Questions people ask first">
        <FaqList items={OVERVIEW_FAQ} />
      </Band>
    </>
  )
}

export function Roles({ page }: { page: SitePage }) {
  const byName = new Map(DEMO_ACCOUNTS.map((a) => [a.username, a]))
  return (
    <>
      <Hero page={page} pose="wave" logo={HERO_LOGOS.roles} />
      <Band id="who" title="Different roles, same truth" lead="A workspace is a configuration: a home, a set of widgets, tabs, default filters and permitted actions. A new role is a catalogue entry, not a new product. What anyone sees follows their grants, and the server enforces it.">
        <Tabs label="Role groups" tabs={ROLE_GROUPS.map((g) => ({ label: g.title, icon: Users, content: (
          <div className="mk-group">
            <p className="muted">{g.blurb}</p>
            <ul className="mk-grid mk-grid--3">
              {g.usernames.map((u) => (
                <li key={u} className="mk-tile">
                  <h3>{byName.get(u)?.name ?? u}</h3>
                  <p className="mk-tag">{byName.get(u)?.role}</p>
                  <p>{ROLE_BLURBS[u]}</p>
                  <div className="mk-actions"><RoleIntro username={u} /><TryAs username={u} /></div>
                </li>
              ))}
            </ul>
          </div>
        ) }))} />
      </Band>
      <Band id="question" tone="warm" title="One question, four seats" lead="Ask how the East region is doing, and each role gets the answer that fits their job, from the same certified numbers.">
        <ul className="mk-grid mk-grid--3">
          {ONE_QUESTION.map((q) => (
            <li key={q.who} className="mk-tile">
              <h3>{q.who}</h3>
              <p>{q.sees}</p>
            </li>
          ))}
        </ul>
      </Band>
      <Band id="built" title="How a workspace is built" lead="Roles are configuration over shared parts, which keeps them consistent and makes a new one cheap.">
        <PointGrid points={WORKSPACE_POINTS} />
      </Band>
    </>
  )
}

export function Trust({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="reading" logo={HERO_LOGOS.trust} />
      <Band id="numbers" title="Why the numbers hold up" lead="The fastest way to lose a leadership team is two dashboards that disagree. These rules make that structurally hard.">
        <Tabs label="Why the numbers hold up" tabs={[
          { label: 'Principles', icon: BadgeCheck, content: (
            <>
              <PointGrid points={TRUST_POINTS} />
            </>
          ) },
          { label: 'Labels', icon: Info, content: (
            <>
              <p className="mk-lead">No figure appears without saying how much to lean on it.</p>
              <dl className="mk-labels">
                {FRESHNESS_LABELS.map((l) => <div key={l.label}><dt>{l.label}</dt><dd>{l.text}</dd></div>)}
              </dl>
            </>
          ) },
          { label: 'Anatomy of a figure', icon: Layers, content: (
            <>
              <p className="mk-lead">Six things travel with every number, so you never have to ask how far to lean on it.</p>
              <StepList steps={ANATOMY} />
            </>
          ) },
          { label: 'Rules we never break', icon: ShieldCheck, content: (
            <>
              <p className="mk-lead">Each one is enforced in code and covered by a test, not left to convention.</p>
              <Checklist items={RULES} />
            </>
          ) },
        ]} />
      </Band>
      <Band id="machinery" tone="warm" title="Behind the figures" lead="Governance, the path a number takes and the stack underneath.">
        <Tabs label="Behind the figures" tabs={[
          { label: 'Governance', icon: ClipboardCheck, content: (
            <>
              <p className="mk-lead">Controls that are usually a binder on a shelf are screens a data administrator uses.</p>
              <PointGrid points={GOVERNANCE} />
            </>
          ) },
          { label: 'Path to your screen', icon: Workflow, content: (
            <>
              <p className="mk-lead">Every number takes the same path, which is why every number can be explained.</p>
              <StepList steps={PIPELINE} />
            </>
          ) },
          { label: 'Measure families', icon: Grid3x3, content: (
            <>
              <p className="mk-lead">Measures are grouped into families, each with a documented definition, a hand-calculated test and a place in the dictionary.</p>
              <ul className="mk-family">
                {FAMILIES.map((f) => <li key={f.code}><strong>{f.title}</strong><code>{f.code}</code><span>{f.text}</span></li>)}
              </ul>
            </>
          ) },
          { label: 'Under the hood', icon: Database, content: (
            <>
              <p className="mk-lead">A deliberately plain, auditable stack.</p>
              <PointGrid points={HOOD} />
            </>
          ) },
        ]} />
      </Band>
      <Band id="intelligence" title="Trust in what watches and suggests" lead="Mycroft, the charts and Winston add judgement to the numbers. These are the limits that keep that judgement honest.">
        <Tabs label="Trust in what watches and suggests" tabs={TRUST_INTELLIGENCE.map((t, i) => ({ label: t.label, icon: [BadgeCheck, Database, Workflow, Lock][i]!, content: <><p className="mk-lead">{t.lead}</p><PointGrid points={t.points} /></> }))} />
      </Band>
      <Band id="honest" tone="warm" title="What we do not claim" lead="Trust includes saying where the edges are.">
        <PointGrid points={NOT_CLAIMED} />
      </Band>
    </>
  )
}

function WinstonOverview() {
  return (
    <>
      <Band id="live" title="Try an exchange" lead="Ask, read the labelled answer, then see what happens before anything is done.">
        <WinstonPreview />
      </Band>
      <Band id="does" tone="warm" title="What he does" lead="Not a chat box bolted on the side. He knows which page you are on and what your role is for.">
        <Tabs label="What Winston does" tabs={[
          { label: 'Things to say', icon: MessageSquare, content: (
            <>
              <ul className="mk-grid mk-grid--3">
                {WINSTON_MOMENTS.map((m) => <li key={m.title} className="mk-tile"><h3>{m.title}</h3><p>{m.text}</p></li>)}
              </ul>
            </>
          ) },
          { label: 'Steps he prepares', icon: SquarePen, content: (
            <>
              <p className="mk-lead">Choose or type the step, read what will happen, then confirm. Close it and nothing has changed.</p>
              <Checklist items={PREPARED_STEPS} />
            </>
          ) },
          { label: 'Questions he answers', icon: MessageCircleQuestion, content: (
            <>
              <p className="mk-lead">Plain-language questions about occupancy, NOI, movement, rankings, definitions and your own queue, within your scope.</p>
              <ul className="mk-examples">{ASK_EXAMPLES.map((e) => <li key={e}>{e}</li>)}</ul>
              <p className="mk-quote">Every answer shows where it comes from, the as-of date and the data status, so you can open the same view and check it.</p>
            </>
          ) },
        ]} />
      </Band>
      <Band id="safe" title="Why it is safe" lead="The design assumes an answer can be wrong and makes that harmless.">
        <Tabs label="Why Winston is safe" tabs={[
          { label: 'Controls', icon: ShieldCheck, content: (
            <>
              <p className="mk-lead">Ask a question in plain language and get an answer built from certified measures, with its evidence and its limits stated. The design assumes an answer can be wrong and makes that safe.</p>
              <PointGrid points={ASSISTANT_POINTS} />
            </>
          ) },
          { label: 'What happens when you ask', icon: Workflow, content: (
            <>
              <p className="mk-lead">Six steps, the same every time.</p>
              <StepList steps={ASK_STEPS} />
            </>
          ) },
          { label: 'What he will not do', icon: Ban, content: (
            <>
              <p className="mk-lead">Boundaries that are tested, not promised.</p>
              <Checklist items={ASK_WONT} />
            </>
          ) },
        ]} />
      </Band>
      <Band id="faq" title="Questions about Winston">
        <FaqList items={ASSISTANT_FAQ} />
      </Band>
    </>
  )
}

export function Assistant({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="idea" logo={HERO_LOGOS.assistant} />
      <SubPages label="Winston sections" overview={<WinstonOverview />}
        details={<DetailsView name="Winston" blocks={WINSTON_DETAILS} intro="A full account of what Winston does, how he is kept safe and how far the plan takes him. Where a part is not finished it is labelled in What’s Next." />}
        next={<NextView name="Winston" planned={WINSTON_NEXT} plannedLead="What the Winston plan still has to deliver." future={WINSTON_FUTURE} futureLead="Where Winston could go once the plan is done." />} />
    </>
  )
}

export function Security({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="security" logo={HERO_LOGOS.security} />
      <Band id="sec" title="Built so the safe path is the only path" lead="Security here is mostly structure: decisions the server makes, and guard tests that fail the build if the structure is broken.">
        <PointGrid points={SECURITY_POINTS} />
      </Band>
      <Band id="detail" tone="warm" title="In detail">
        <Tabs label="Security in detail" tabs={[
          { label: 'A session', icon: KeyRound, content: (
            <>
              <p className="mk-lead">Short-lived, rotating and never on disk.</p>
              <StepList steps={SESSION_STEPS} />
            </>
          ) },
          { label: 'Two people', icon: Users, content: (
            <>
              <p className="mk-lead">Separation of duties is a rule in the code, not a policy document.</p>
              <SiteTable caption="Where a second person is required" head={['What', 'The rule']} rows={DUTIES.map((d) => [d.what, d.rule])} />
            </>
          ) },
          { label: 'Access domains', icon: Lock, content: (
            <>
              <p className="mk-lead">Who a person is decides which permissions can ever be granted to them, and a database trigger enforces it.</p>
              <PointGrid points={DOMAINS} />
            </>
          ) },
          { label: 'Hardened edges', icon: Layers, content: (
            <>
              <p className="mk-lead">What the API does before it looks at your request, and what it refuses to say afterwards.</p>
              <PointGrid points={SECURITY_EDGES} />
            </>
          ) },
          { label: 'Database locks', icon: Database, content: (
            <>
              <p className="mk-lead">Least privilege and history that cannot be rewritten, enforced where the data lives.</p>
              <PointGrid points={SECURITY_DATABASE} />
            </>
          ) },
          { label: 'Deliberate friction', icon: Ban, content: (
            <>
              <p className="mk-lead">Some actions are made slower on purpose.</p>
              <Checklist items={SECURITY_FRICTION} />
            </>
          ) },
          { label: 'Guard tests', icon: ShieldCheck, content: (
            <>
              <p className="mk-lead">The structure is checked on every change, across the whole source tree.</p>
              <Checklist items={GUARDS} />
            </>
          ) },
        ]} />
      </Band>
      <Band id="gaps" title="What has not been done" lead="A security page that lists only strengths is a brochure." tone="warm">
        <PointGrid points={SECURITY_GAPS} />
      </Band>
      <Band id="a11y" title="For everyone who needs it" lead="The interface targets WCAG 2.2 AA, and the work is visible in the product rather than claimed in a footnote." tone="warm">
        <PointGrid points={A11Y_POINTS} />
        <p className="muted">An accessibility audit and a production-readiness review are kept in the repository, with open items listed rather than hidden.</p>
      </Band>
    </>
  )
}

const TRACK_ICONS: Record<Track, LucideIcon> = { Leasing: TrendingUp, Finance: Landmark, Operations: Wrench, 'Partners and risk': ShieldCheck }

function TourStops({ stops }: { stops: typeof TOUR }) {
  return (
    <ol className="mk-steps">
      {stops.map((s) => (
        <li key={s.do} className="mk-tile">
          <p className="mk-tag">{s.who} · <code>{s.username}</code></p>
          <p><strong>Do:</strong> {s.do}</p>
          <p><strong>Notice:</strong> {s.say}</p>
          <TryAs username={s.username} />
        </li>
      ))}
    </ol>
  )
}

export function Demo({ page }: { page: SitePage }) {
  // The tour opens on the track the visitor said they care about.
  const track = readInterest(deviceStore())?.track
  return (
    <>
      <Hero page={page} pose="thumbs-up" logo={HERO_LOGOS.demo}>
        <div className="row"><LinkButton icon={LogIn} to="/sign-in" className="mk-hero__btn">Sign in to the demo</LinkButton></div>
      </Hero>
      <Band id="tour" title={`${TOUR.length + MORE_TOUR.length} stops`} lead="Each account is a fictional persona. Pick one on the sign-in page and follow the step. Start with the first set, about five minutes, then follow what interests you.">
        <Tabs label="Tour tracks" initial={track ? TRACKS.indexOf(track) + 1 : 0} tabs={[
          { label: `Start here (${TOUR.length})`, icon: Play, content: <TourStops stops={TOUR} /> },
          ...TRACKS.map((track) => {
            const stops = MORE_TOUR.filter((s) => TRACK_OF[s.username] === track)
            return { label: `${track} (${stops.length})`, icon: TRACK_ICONS[track], content: <TourStops stops={stops} /> }
          }),
        ]} />
      </Band>
      <Band id="walk" title="Six stories through the new work" lead="Follow money that slipped, a bed from inquiry to key, a deposit, a fall in NOI, a rent rehearsal and a warning that drafts its own next step.">
        <div className="row"><LinkButton icon={Workflow} to="/about/walkthroughs">Follow a story</LinkButton></div>
      </Band>
      <Band id="try" tone="warm" title="Things to try" lead="Small experiments that show the care in the details.">
        <PointGrid points={TRY_THESE} />
      </Band>
      <Band id="faq" title="Demonstration questions">
        <FaqList items={DEMO_FAQ} />
      </Band>
      <Band id="straight" title="Being straight with you" tone="warm">
        <p className="mk-lead">{SYNTHETIC_NOTE}</p>
        <p className="muted">The demonstration sign-in and its shared password are for demonstration only. Some measures are left unbuilt where the data to support them does not exist, and the repository records which, and why.</p>
      </Band>
    </>
  )
}

export function Status({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="checklist" logo={HERO_LOGOS.status} />
      <Band id="coverage" title="Requirement by requirement" lead="The requirements are spread across several documents. Some have been checked item by item, and the rest only by build phase or not at all.">
        <ul className="mk-coverage">
          {COVERAGE.map((c) => <li key={c.label}><strong>{c.value}</strong><span>{c.label}</span><p>{c.text}</p></li>)}
        </ul>
        <h3 className="mk-h3">Where the requirements are</h3>
        <SiteTable caption="Each set of numbered requirements and how far it has been checked" head={['Set', 'Items', 'Checked', 'Where it stands']}
          rows={REQUIREMENT_SOURCES.map((r) => [r.title, String(r.items), <StatusBubble key="c" status={r.check} />, r.standing])} />
        <p className="muted">Built means the code is there. It does not mean each requirement's acceptance test was re-run.</p>
      </Band>
      <Band id="expansion" title="The work in the middle: what is built" lead="The industry expansion, and the parts of it that are not there yet.">
        <SiteTable caption="The expansion by part, with what each page covers" head={['Part', 'What it covers']} rows={TOPICS.map((t) => [t.title, t.areas.map((a) => a.title).join(', ')])} />
        <h3 className="mk-h3">Not built</h3>
        <Checklist items={EXPANSION_GAPS} />
      </Band>
      <Band id="phases" tone="warm" title="How it was built" lead="In phases, each with a plan, a commit and hand-calculated fixtures.">
        <StepList steps={BUILD_PHASES} />
      </Band>
      <Band id="decisions" title="Deliberate decisions" lead="Things left out on purpose for a synthetic demonstration, each recorded with its reason.">
        <PointGrid points={DECISIONS} />
        <h3 className="mk-h3">The {DECISION_GROUPS.reduce((n, g) => n + g.ids.length, 0)} requirements recorded as decisions</h3>
        <SiteTable caption="Requirements recorded as decisions, by reason" head={['Reason', 'What it means', 'Requirements']} rows={DECISION_GROUPS.map((g) => [g.title, g.text, g.ids.join(', ')])} />
      </Band>
      <Band id="prod" tone="warm" title="What production would still need" lead="A gate-by-gate production readiness review lives in the repository, and it says where each gate stands. Treat anything not listed as built there as not yet done.">
        <SiteTable caption="Production readiness gates that are not fully met" head={['Gate', 'Status', 'Where it stands']} rows={READINESS_ROWS.map((r) => [r.gate, <StatusBubble key="s" status={r.status as StatusWord} />, r.note])} />
        <p className="muted">PARTLY means some evidence exists. OPEN means it needs a decision, a real system or real data. N/A means it does not apply to synthetic data. The review also has its own sections for Mycroft, the Campus apps, Campus Living and Winston, and records that the owner runs the back-end build and tests.</p>
        <p className="muted">{SYNTHETIC_NOTE}</p>
      </Band>
      <Band id="untuned" title="Starting values, not tuned values" lead="Every threshold below is a named constant and is flagged untuned. Tuning them needs real data.">
        <PointGrid points={UNTUNED} />
      </Band>
      <Band id="a11y-status" tone="warm" title="Accessibility: what has and has not been checked" lead="The target is WCAG 2.2 AA. Conformance is not claimed, because that needs a person with assistive technology.">
        <Tabs label="Accessibility status" tabs={[
          { label: 'Checked by machine', icon: BadgeCheck, content: <Checklist items={A11Y_AUTOMATED} /> },
          { label: `Still to do by a person (${A11Y_OPEN.length})`, icon: TriangleAlert, content: <Checklist items={A11Y_OPEN} /> },
        ]} />
      </Band>
    </>
  )
}
