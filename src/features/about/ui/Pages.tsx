import { LinkButton } from '../../../shared/ui/Button'
import { DEMO_ACCOUNTS } from '../../../shared/auth/demoAccounts'
import { ASSISTANT_POINTS, CAPABILITIES, FRESHNESS_LABELS, PILLARS, ROLE_BLURBS, ROLE_GROUPS, SECURITY_POINTS, STATS, STORIES, SYNTHETIC_NOTE, TOUR, TRUST_POINTS, type SitePage } from '../domain/content'
import {
  A11Y_POINTS, ANATOMY, ASK_EXAMPLES, ASK_STEPS, ASK_WONT, ASSISTANT_FAQ, BUILD_PHASES, CONTRASTS, COVERAGE, DECISIONS, DEMO_FAQ, DOMAINS, DUTIES, EVERYDAY, FAMILIES, GOVERNANCE, GUARDS, HOOD,
  HOW_IT_WORKS, MORE_TOUR, NOT_CLAIMED, ONE_QUESTION, OVERVIEW_FAQ, PIPELINE, PROBLEMS, RULES, SESSION_STEPS, TRY_THESE, VIGNETTES, WORKSPACE_POINTS,
} from '../domain/sections'
import { LOOP, NEW_DOORS, PREPARED_STEPS, PROOF, WINSTON_MOMENTS } from '../domain/latest'
import { Band, CapabilityCard, Checklist, FaqList, Hero, PointGrid, SiteTable, StepList } from './Blocks'
import { Compass, Layers, BookOpen, LogIn } from '../../../shared/ui/icons'

export function Overview({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="presenting" kicker="Campus Insights">
        <p className="mk-hero__body">
          See how a student-housing portfolio is leasing, filling and performing. Then price it, chase it, fix it and approve it in the same place, with tools and Winston beside you and every figure traceable.
        </p>
        <div className="row">
          <LinkButton icon={Compass} to="/about/demo" className="mk-hero__btn">Take the tour</LinkButton>
          <LinkButton icon={Layers} to="/about/product" variant="secondary" className="mk-hero__btn">Explore the product</LinkButton>
        </div>
      </Hero>
      <section className="mk-stats" aria-label="The demonstration portfolio">
        <ul className="mk-wrap mk-stats__list">
          {STATS.map((s) => <li key={s.label}><strong>{s.value}</strong><span>{s.label}</span></li>)}
        </ul>
      </section>
      <Band id="more" title="More than a dashboard" lead="Most reporting stops at the chart. This is where the newer parts of the product take over.">
        <ul className="mk-grid">
          {NEW_DOORS.map((d) => (
            <li key={d.to} className="mk-tile mk-tile--link">
              <h3>{d.title}</h3>
              <p>{d.text}</p>
              <LinkButton icon={BookOpen} to={d.to} variant="secondary">Show me</LinkButton>
            </li>
          ))}
        </ul>
      </Band>
      <section className="mk-stats" aria-label="What is in the product">
        <ul className="mk-wrap mk-stats__list">
          {PROOF.map((s) => <li key={s.label}><strong>{s.value}</strong><span>{s.label}</span></li>)}
        </ul>
      </section>
      <Band id="loop" title="From a number to something done">
        <StepList steps={LOOP} />
      </Band>
      <Band id="problem" title="Why student housing needs its own operating intelligence" lead="The business runs on one calendar, many systems and a lot of sensitive information. Generic reporting struggles with all three.">
        <PointGrid points={PROBLEMS} />
      </Band>
      <Band id="why" tone="warm" title="Most dashboards show numbers. This one shows why you can trust them." lead="Student housing runs on a single, unforgiving calendar. A pace problem found in March is a vacancy problem in September. Campus Insights is built to find it early and to be believed when it does.">
        <PointGrid points={PILLARS} />
      </Band>
      <Band id="how" title="How it works" lead="Four ideas, applied everywhere, are what make the rest of the product believable.">
        <StepList steps={HOW_IT_WORKS} />
      </Band>
      <Band id="day" tone="warm" title="A day in the life" lead="Illustrative moments, using what the demonstration actually does.">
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
      </Band>
      <Band id="compare" title="What changes" lead="The difference between reporting that has to be defended and reporting that defends itself.">
        <SiteTable caption="Typical reporting compared with Campus Insights" head={['Topic', 'Typical reporting', 'Campus Insights']} rows={CONTRASTS.map((c) => [c.topic, c.before, c.after])} />
      </Band>
      <Band id="stories" title="The stories the data tells" lead="The synthetic portfolio is seeded with real-world patterns, so the product proves itself on the situations operators actually face." tone="warm">
        <ul className="mk-grid mk-grid--3">
          {STORIES.map((s) => (
            <li key={s.title} className="mk-tile">
              <p className="mk-tag">{s.code}</p>
              <h3>{s.title}</h3>
              <p>{s.text}</p>
            </li>
          ))}
        </ul>
      </Band>
      <Band id="faq" title="Questions people ask first">
        <FaqList items={OVERVIEW_FAQ} />
      </Band>
      <Band id="next" title="Go deeper" tone="warm">
        <ul className="mk-grid mk-grid--3">
          {[
            { to: '/about/product', t: 'The product', d: 'Every area of the business on one platform.' },
            { to: '/about/trust', t: 'Why the numbers hold up', d: 'Definitions, labels and lineage.' },
            { to: '/about/roles', t: 'Sixteen role workspaces', d: 'Leadership to legal, each with a purpose-built home.' },
            { to: '/about/assistant', t: 'Ask Winston', d: 'On every page: explains, guides and prepares, and you confirm.' },
            { to: '/about/security', t: 'Security and access', d: 'Scope, separation of duties and nothing sensitive on the device.' },
            { to: '/about/status', t: 'Where it stands', d: 'What is built, what is a decision, and what production still needs.' },
          ].map((l) => (
            <li key={l.to} className="mk-tile mk-tile--link">
              <h3>{l.t}</h3>
              <p>{l.d}</p>
              <LinkButton icon={BookOpen} to={l.to} variant="secondary">Read more</LinkButton>
            </li>
          ))}
        </ul>
      </Band>
    </>
  )
}

export function Product({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="graphs" kicker="Product" />
      <Band id="cap" title="What it covers" lead="Every area shares one scope model, one set of definitions and one way of labelling a figure, so moving between them feels like one product.">
        <ul className="mk-grid mk-grid--3">{CAPABILITIES.map((c) => <CapabilityCard key={c.title} c={c} />)}</ul>
      </Band>
      <Band id="families" tone="warm" title="A measure for every question" lead="Measures are grouped into families, each with a documented definition, a hand-calculated test and a place in the dictionary.">
        <ul className="mk-family">
          {FAMILIES.map((f) => <li key={f.code}><strong>{f.title}</strong><code>{f.code}</code><span>{f.text}</span></li>)}
        </ul>
      </Band>
      <Band id="path" title="How a figure reaches your screen" lead="Every number takes the same path, which is why every number can be explained.">
        <StepList steps={PIPELINE} />
      </Band>
      <Band id="everyday" tone="warm" title="The everyday tools around the numbers" lead="Small things, done properly, that make it a product people use rather than a report people open once.">
        <PointGrid points={EVERYDAY} />
      </Band>
      <Band id="hood" title="Under the hood" lead="For the technical reader: a deliberately plain, auditable stack.">
        <PointGrid points={HOOD} />
      </Band>
      <Band id="frame" title="Designed for the phone in your pocket" lead="The app is phone first, installable like any app, and scales to a tablet and a desktop rail from 1024 pixels." tone="warm">
        <PointGrid points={PILLARS.filter((p) => p.icon === 'phone' || p.icon === 'flow')} />
      </Band>
    </>
  )
}

export function Roles({ page }: { page: SitePage }) {
  const byName = new Map(DEMO_ACCOUNTS.map((a) => [a.username, a]))
  return (
    <>
      <Hero page={page} pose="wave" kicker="Roles" />
      <Band id="who" title="Different roles, same truth" lead="A workspace is a configuration: a home, a set of widgets, tabs, default filters and permitted actions. A new role is a catalogue entry, not a new product. What anyone sees follows their grants, and the server enforces it.">
        {ROLE_GROUPS.map((g, i) => {
          const hid = `grp-${i}`
          return (
            <section key={g.title} className="mk-group" aria-labelledby={hid}>
              <h3 id={hid}>{g.title}</h3>
              <p className="muted">{g.blurb}</p>
              <ul className="mk-grid mk-grid--3">
                {g.usernames.map((u) => (
                  <li key={u} className="mk-tile">
                    <h4>{byName.get(u)?.name ?? u}</h4>
                    <p className="mk-tag">{byName.get(u)?.role}</p>
                    <p>{ROLE_BLURBS[u]}</p>
                  </li>
                ))}
              </ul>
            </section>
          )
        })}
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
      <Hero page={page} pose="reading" kicker="Trust" />
      <Band id="how" title="How the numbers earn belief" lead="The fastest way to lose a leadership team is two dashboards that disagree. These rules make that structurally hard.">
        <PointGrid points={TRUST_POINTS} />
      </Band>
      <Band id="labels" title="A label on every figure" lead="No figure appears without saying how much to lean on it." tone="warm">
        <dl className="mk-labels">
          {FRESHNESS_LABELS.map((l) => <div key={l.label}><dt>{l.label}</dt><dd>{l.text}</dd></div>)}
        </dl>
      </Band>
      <Band id="anatomy" title="The anatomy of a trusted figure" lead="Six things travel with every number, so you never have to ask how far to lean on it.">
        <StepList steps={ANATOMY} />
      </Band>
      <Band id="rules" tone="warm" title="Rules we never break" lead="Each one is enforced in code and covered by a test, not left to convention.">
        <Checklist items={RULES} />
      </Band>
      <Band id="gov" title="Governance you can open" lead="Controls that are usually a binder on a shelf are screens a data administrator uses.">
        <PointGrid points={GOVERNANCE} />
      </Band>
      <Band id="honest" tone="warm" title="What we do not claim" lead="Trust includes saying where the edges are.">
        <PointGrid points={NOT_CLAIMED} />
      </Band>
    </>
  )
}

export function Assistant({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="idea" kicker="Winston" />
      <Band id="moments" title="Things you can say to him" lead="Not a chat box bolted on the side. He knows which page you are on and what your role is for.">
        <ul className="mk-grid mk-grid--3">
          {WINSTON_MOMENTS.map((m) => <li key={m.title} className="mk-tile"><h3>{m.title}</h3><p>{m.text}</p></li>)}
        </ul>
      </Band>
      <Band id="prepare" tone="warm" title="What he can set up for you" lead="Choose or type the step, read what will happen, then confirm. Close it and nothing has changed.">
        <Checklist items={PREPARED_STEPS} />
      </Band>
      <Band id="gov" tone="warm" title="Answers you can put in front of an auditor" lead="Ask a question in plain language and get an answer built from certified measures, with its evidence and its limits stated. The design assumes an answer can be wrong and makes that safe.">
        <PointGrid points={ASSISTANT_POINTS} />
      </Band>
      <Band id="steps" title="What happens when you ask" lead="Six steps, the same every time.">
        <StepList steps={ASK_STEPS} />
      </Band>
      <Band id="examples" tone="warm" title="The kind of question he answers" lead="Plain-language questions about occupancy, NOI, movement, rankings, definitions and your own queue, within your scope.">
        <ul className="mk-examples">{ASK_EXAMPLES.map((e) => <li key={e}>{e}</li>)}</ul>
        <p className="mk-quote">Every answer shows where it comes from, the as-of date and the data status, so you can open the same view and check it.</p>
      </Band>
      <Band id="wont" title="What he will not do" lead="Boundaries that are tested, not promised.">
        <Checklist items={ASK_WONT} />
      </Band>
      <Band id="faq" title="Questions about Winston">
        <FaqList items={ASSISTANT_FAQ} />
      </Band>
    </>
  )
}

export function Security({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="security" kicker="Security and access" />
      <Band id="sec" title="Built so the safe path is the only path" lead="Security here is mostly structure: decisions the server makes, and guard tests that fail the build if the structure is broken.">
        <PointGrid points={SECURITY_POINTS} />
      </Band>
      <Band id="session" tone="warm" title="A session, step by step" lead="Short-lived, rotating and never on disk.">
        <StepList steps={SESSION_STEPS} />
      </Band>
      <Band id="duties" title="Two people for anything that matters" lead="Separation of duties is a rule in the code, not a policy document.">
        <SiteTable caption="Where a second person is required" head={['What', 'The rule']} rows={DUTIES.map((d) => [d.what, d.rule])} />
      </Band>
      <Band id="domains" tone="warm" title="Four access domains" lead="Who a person is decides which permissions can ever be granted to them, and a database trigger enforces it.">
        <PointGrid points={DOMAINS} />
      </Band>
      <Band id="guards" title="Guard tests that fail the build" lead="The structure is checked on every change, across the whole source tree.">
        <Checklist items={GUARDS} />
      </Band>
      <Band id="a11y" title="For everyone who needs it" lead="The interface targets WCAG 2.2 AA, and the work is visible in the product rather than claimed in a footnote." tone="warm">
        <PointGrid points={A11Y_POINTS} />
        <p className="muted">An accessibility audit and a production-readiness review are kept in the repository, with open items listed rather than hidden.</p>
      </Band>
    </>
  )
}

export function Demo({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="thumbs-up" kicker="Try it">
        <div className="row"><LinkButton icon={LogIn} to="/" className="mk-hero__btn">Sign in to the demo</LinkButton></div>
      </Hero>
      <Band id="tour" title={`${TOUR.length + MORE_TOUR.length} stops`} lead="Each account is a fictional persona. Pick one on the sign-in page and follow the step. The first six take about five minutes; the rest go deeper.">
        <ol className="mk-steps">
          {[...TOUR, ...MORE_TOUR].map((s) => (
            <li key={s.do} className="mk-tile">
              <p className="mk-tag">{s.who} · <code>{s.username}</code></p>
              <p><strong>Do:</strong> {s.do}</p>
              <p><strong>Notice:</strong> {s.say}</p>
            </li>
          ))}
        </ol>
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
      <Hero page={page} pose="checklist" kicker="Status" />
      <Band id="coverage" title="Requirement by requirement" lead="Every requirement in the master specification is accounted for: built, partly built, or a recorded decision with its reason. None is silently missing.">
        <ul className="mk-coverage">
          {COVERAGE.map((c) => <li key={c.label}><strong>{c.value}</strong><span>{c.label}</span><p>{c.text}</p></li>)}
        </ul>
      </Band>
      <Band id="phases" tone="warm" title="How it was built" lead="In phases, each with a plan, a commit and hand-calculated fixtures.">
        <StepList steps={BUILD_PHASES} />
      </Band>
      <Band id="decisions" title="Deliberate decisions" lead="Things left out on purpose for a synthetic demonstration, each recorded with its reason.">
        <PointGrid points={DECISIONS} />
      </Band>
      <Band id="prod" tone="warm" title="What production would still need" lead="A gate-by-gate production readiness review lives in the repository, and it says where each gate stands. Treat anything not listed as built there as not yet done.">
        <p className="muted">{SYNTHETIC_NOTE}</p>
      </Band>
    </>
  )
}
