import { Link } from 'react-router'
import { LAUNCHER_ACCENTS, PRODUCTS } from '../../../../shared/product/product'
import { LinkButton } from '../../../../shared/ui/Button'
import { ClipboardCheck, Compass, Handshake, Telescope, House, Layers, LogIn, Rocket, Users, type LucideIcon } from '../../../../shared/ui/icons'
import type { SitePage } from '../../domain/content'
import { Band, Checklist, Hero, SiteTable, StepList } from '../../ui/Blocks'
import { BuildBadge } from '../../ui/NextPages'
import { Tabs } from '../../ui/Tabs'
import { bySection } from '../../domain/appGroups'
import { NextView } from '../../ui/EnginePages'
import { VisionLadder } from './VisionLadder'
import oneLogo from '../../../../assets/logos/campus-one-logo.webp'
import { PRODUCT_LOGOS } from '../../../../shared/product/productLogos'
import { HERO_LOGOS } from '../../ui/heroLogos'
import whatsNext from '../../../../assets/logos/whats-next-logo.webp'
import {
  PLATFORM_RULES, SIX_FACES, SUITE_APPS, SUITE_FIGURES, SUITE_FUTURE, SUITE_LEDE, SUITE_NAME, SUITE_NEW, SUITE_NEXT, SUITE_NEXT_ROUND, SUITE_ONE_RECORD, SUITE_PILLARS, SUITE_PROMISES, SUITE_STORY, type SuiteApp,
} from '../domain/content'
import { stillAhead } from '../domain/stillAhead'
import { DataScopePromo } from '../../../../shared/datascope/DataScopePromo'
import { SUITE_COLLAB_PRINCIPLES } from '../domain/collaboration'

const SECTION_ICONS: Readonly<Record<string, LucideIcon>> = { team: Users, residents: House, partners: Handshake }

const Badge = ({ src }: { src: string }) => <img src={src} alt="" width={240} height={240} className="mk-hero__art mk-hero__art--logo" />

function Figures() {
  return (
    <ul className="mk-figs">
      {SUITE_FIGURES.map((f) => (
        <li key={f.label} className="mk-fig"><span className="mk-fig__v">{f.value}</span><span className="mk-fig__l">{f.label}</span><span className="mk-fig__n">{f.note}</span></li>
      ))}
    </ul>
  )
}

/** One app as a card: who it is for, its line, and the way into its own About site and sign-in. */
function AppCard({ app }: { app: SuiteApp }) {
  const p = PRODUCTS[app.id]
  return (
    <li className="mk-tile" style={{ borderTop: '0.4rem solid ' + LAUNCHER_ACCENTS[app.id] }}>
      <h3>{p.name}</h3>
      <p className="mk-tag">{p.audience}</p>
      <p>{app.headline}</p>
      <p><Link to={p.aboutPath}>About {p.shortName}</Link> · <Link to={p.signInPath}>Sign in</Link></p>
    </li>
  )
}

export function SuiteOverview({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="wave" art={<Badge src={oneLogo} />}>
        <p className="mk-hero__body">{SUITE_NAME} brings the whole of student housing onto one platform. The team runs the portfolio, prospects find a place, residents live in it, families stand behind it, crews keep it ready and partners see it clearly. {SUITE_LEDE}</p>
        <div className="row">
          <LinkButton icon={Layers} to="/one/apps" className="mk-hero__btn">Meet the apps</LinkButton>
          <LinkButton icon={Compass} to="/" variant="secondary" className="mk-hero__btn">Choose your app</LinkButton>
        </div>
      </Hero>
      <Band id="suite-pillars" title="One community. Every experience." lead="Four ideas behind every app.">
        <ul className="mk-grid mk-grid--3">{SUITE_PILLARS.map((t) => <li key={t.title} className="mk-tile"><h3>{t.title}</h3><p>{t.text}</p></li>)}</ul>
      </Band>
      <Band id="suite-scope" title="New: DataScope" lead="Take any figure apart: ask a question, turn the answer, explain it and act on it.">
        <DataScopePromo to="/one/datascope" title="See the figure. Then take it apart." text="Twenty-one governed datasets and eleven analytical methods, with staff, teams, vendors and partners each seeing only their own." questions={['Why did expense differ from budget?', 'Which vendor is slow, and on which trade?', 'Whose renewals have slipped?']} />
      </Band>
      <Band id="suite-collab" tone="info" title="Collaboration is a core feature" lead="One record, one owner and one conversation, from the resident to the regional manager.">
        <ul className="mk-grid mk-grid--3">{SUITE_COLLAB_PRINCIPLES.slice(0, 3).map((t) => <li key={t.title} className="mk-tile"><h3>{t.title}</h3><p>{t.text}</p></li>)}</ul>
        <div className="row"><LinkButton icon={Handshake} to="/one/collaboration">See how collaboration works</LinkButton></div>
      </Band>
      <Band id="suite-apps" tone="warm" title="An app for each person in the story" lead="Each has its own address, its own colours and its own sign-in, and each shows its audience only what it needs. Eleven apps: six working, and Projects, Talent, Safety, Marketplace and Capital proposed, with placeholder pages.">
        {bySection(SUITE_APPS, (a) => a.id).map((g) => (
          <div key={g.id}>
            <h3 className="mk-h3">{g.title}</h3>
            <ul className="mk-grid mk-grid--3">{g.items.map((a) => <AppCard key={a.id} app={a} />)}</ul>
          </div>
        ))}
        <div className="row"><LinkButton icon={Users} to="/one/apps" variant="secondary">See what each one does</LinkButton></div>
      </Band>
      <Band id="suite-new" tone="warm" title="More than a dashboard" lead="The suite now runs much of the work, not only reports on it.">
        <ul className="mk-grid mk-grid--3">{SUITE_NEW.map((t) => <li key={t.title} className="mk-tile"><h3>{t.title}</h3><p>{t.text}</p></li>)}</ul>
        <div className="row">
          <LinkButton icon={ClipboardCheck} to="/one/work">Reviews</LinkButton>
          <LinkButton icon={Compass} to="/one/together" variant="secondary">Follow one event across the apps</LinkButton>
        </div>
      </Band>
      <Band id="suite-story" title="One lease year, seen from every side" lead="The same building, met by seven different people in turn. Each step names the app and says only what it does today.">
        <StepList steps={SUITE_STORY} />
      </Band>
      <Band id="suite-numbers" tone="warm" title="By the numbers" lead="Counted from the code, not estimated. They come from the same data as the Architecture page, which a test checks.">
        <Figures />
      </Band>
      <Band id="suite-promises" title="What every app promises" lead="The promises are built in and tested, not left to goodwill.">
        <Checklist items={SUITE_PROMISES} />
        <p className="mk-quote">A person decides. The suite prepares, shows its working and keeps each audience in its own lane.</p>
      </Band>
      <Band id="suite-try" tone="warm" title="See it for yourself" lead="Every property, resident, vendor and figure is fictional. Choose an app and look around.">
        <div className="row">
          <LinkButton icon={LogIn} to="/">Choose your app</LinkButton>
          <LinkButton icon={Rocket} to="/one/next" variant="secondary">What is next</LinkButton>
        </div>
      </Band>
    </>
  )
}

export function SuiteApps({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="presenting" art={<Badge src={HERO_LOGOS.product} />} />
      <Tabs page label="Apps by who uses them" tabs={bySection(SUITE_APPS, (a) => a.id).map((g) => ({ label: g.title, icon: SECTION_ICONS[g.id] ?? Users, content: (
        <>
            {g.items.map((a, i) => {
              const p = PRODUCTS[a.id]
              return (
                <Band key={a.id} id={'app-' + a.id} tone={i % 2 === 0 ? undefined : 'warm'} title={p.name} logo={PRODUCT_LOGOS[a.id].small} logoTo={p.signInPath} logoLabel={`Sign in to ${p.shortName}`} lead={p.tagline.toUpperCase() + '\n' + p.slogan}>
                  <p className="mk-tag">{p.audience}</p>
                  <p className="mk-lead">{a.role}</p>
                  <h3 className="mk-h3">What it does today</h3>
                  <Checklist items={a.today} />
                  <h3 className="mk-h3">Still ahead</h3>
                  <ul className="mk-grid mk-grid--3">{stillAhead(a.id).map((s) => <li key={s.title} className="mk-tile"><h4>{s.title}</h4><ul className="mk-checks mk-checks--wide">{s.items.map((i) => <li key={i.title}>{i.title} <BuildBadge status={i.status} /></li>)}</ul></li>)}</ul>
                  <p className="mk-quote">{p.closing}</p>
                  <div className="row">
                    <LinkButton icon={Compass} to={p.aboutPath} variant="secondary">About {p.shortName}</LinkButton>
                    <LinkButton icon={Rocket} to={p.aboutPath + '/next'} variant="secondary">{p.shortName} What’s Next</LinkButton>
                    <LinkButton icon={LogIn} to={p.signInPath}>Sign in to {p.shortName}</LinkButton>
                  </div>
                </Band>
              )
            })}
        </>
      ) }))} />
    </>
  )
}

export function SuitePlatform({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="idea" art={<Badge src={HERO_LOGOS.architecture} />}>
        <div className="row"><LinkButton icon={Layers} to="/one/architecture" className="mk-hero__btn">The full architecture</LinkButton></div>
      </Hero>
      <Band id="plat-rules" title="How many audiences share one platform" lead="The apps share data and rules, not access. What keeps them apart is enforced by the database and the API, and tested both ways.">
        <ul className="mk-grid mk-grid--3">{PLATFORM_RULES.map((t) => <li key={t.title} className="mk-tile"><h3>{t.title}</h3><p>{t.text}</p></li>)}</ul>
      </Band>
      <Band id="plat-faces" tone="warm" title="Many faces, one design system" lead="The apps look related because they are built from the same parts, and different because each audience should know at a glance where it is.">
        <ul className="mk-grid mk-grid--3">{SIX_FACES.map((t) => <li key={t.title} className="mk-tile"><h3>{t.title}</h3><p>{t.text}</p></li>)}</ul>
      </Band>
      <Band id="plat-one" title="One record, seen from each side" lead="A request, a treatment or a fee is written once. Each app reads its own slice, and a person decides what happens next.">
        <ul className="mk-grid mk-grid--3">{SUITE_ONE_RECORD.map((t) => <li key={t.title} className="mk-tile"><h3>{t.title}</h3><p>{t.text}</p></li>)}</ul>
        <div className="row"><LinkButton icon={Compass} to="/one/together" variant="secondary">Follow the stories</LinkButton></div>
      </Band>
      <Band id="plat-see" title="Who sees what, in plain words" lead="A starting point, enforced by the server. Hiding a button is never the control.">
        <SiteTable caption="What each audience may see" head={['', 'Prospect', 'Resident', 'Guarantor or payer', 'Vendor', 'Partner']} rows={[
          ['Their own lease and account', 'Never', 'Yes', 'Only what their relationship covers', 'Never', 'Never'],
          ['Work orders and repairs', 'Never', 'Their own requests', 'Never', 'Only jobs assigned to them', 'Approved summaries only'],
          ['Availability and rent', 'With the date it was checked', 'Never', 'Never', 'Never', 'Counts as agreed, never under five beds'],
          ['Internal findings and analysis', 'Never', 'Never', 'Never', 'Never', 'Only approved reports'],
        ]} />
      </Band>
      <Band id="plat-more" tone="warm" title="Go as deep as you like" lead="The technical pages are the same as on the Campus Insights About site, word for word.">
        <div className="row">
          <LinkButton icon={Layers} to="/one/architecture" variant="secondary">Architecture</LinkButton>
          <LinkButton icon={Compass} to="/one/intelligence" variant="secondary">Intelligence</LinkButton>
          <LinkButton icon={Telescope} to="/one/datascope" variant="secondary">DataScope</LinkButton>
          <LinkButton icon={Handshake} to="/one/collaboration" variant="secondary">Collaboration</LinkButton>
          <LinkButton icon={LogIn} to="/one/security" variant="secondary">Security</LinkButton>
        </div>
      </Band>
    </>
  )
}

export function SuiteNext({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="presenting" art={<Badge src={whatsNext} />} />
      <VisionLadder here="next" links={{ today: '/one', vision: '/one/north-star' }} />
      <NextView name="Suite" planned={[...SUITE_NEXT, ...SUITE_NEXT_ROUND]} plannedLead="What the suite still has to deliver, each labelled for how much exists today." future={SUITE_FUTURE} futureLead="Directions the suite could take, each keeping the promises above." />
    </>
  )
}
