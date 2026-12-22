import { Link } from 'react-router'
import { LinkButton } from '../../../../shared/ui/Button'
import { Layers, LogIn } from '../../../../shared/ui/icons'
import { APP_SECTIONS, CHOOSE_ORDER, PRODUCTS, type ProductId } from '../../../../shared/product/product'
import { sectionSlug } from '../../domain/appGroups'
import type { SitePage } from '../../domain/content'
import { Band, Checklist, Hero, StepList } from '../../ui/Blocks'
import oneLogo from '../../../../assets/logos/campus-one-logo.webp'
import { SUITE_ROLES } from '../domain/role'
import { SUITE_NAME } from '../domain/content'

/** The "Campus One" page of an app's About site: the part that app plays in the suite, what it gives, what it draws on and who it works with. */
export function SuiteRolePage({ id, page }: { id: ProductId; page: SitePage }) {
  const role = SUITE_ROLES[id]
  const app = PRODUCTS[id]
  return (
    <>
      <Hero page={page} pose="presenting" kicker={SUITE_NAME + ' · ' + app.name} art={<img src={oneLogo} alt="" width={240} height={240} className="mk-hero__art mk-hero__art--logo" />}>
        <p className="mk-hero__body">{role.detail}</p>
        <div className="row"><LinkButton icon={Layers} to="/one" className="mk-hero__btn">The whole suite</LinkButton></div>
      </Hero>
      <Band id="suite-part" title={'The part ' + app.shortName + ' plays'} lead={role.part}><p className="mk-quote">{app.slogan}</p></Band>
      <Band id="suite-gives" tone="warm" title={'What ' + app.shortName + ' gives Campus One'} lead="What the rest of the suite gets because this app exists.">
        <StepList steps={role.gives} />
      </Band>
      <Band id="suite-draws" title="What it draws on" lead="What it builds on, so it never has to invent its own version of the truth.">
        <ul className="mk-grid mk-grid--3">{role.draws.map((t) => <li key={t.title} className="mk-tile"><h3>{t.title}</h3><p>{t.text}</p></li>)}</ul>
      </Band>
      <Band id="suite-with" tone="warm" title="How it works with the others" lead="The apps are separate places for separate people. These are the ways they meet, and none of them copies one audience’s data to another.">
        <ul className="mk-grid mk-grid--3">
          {[...role.with].sort((a, b) => CHOOSE_ORDER.indexOf(a.app) - CHOOSE_ORDER.indexOf(b.app)).map((w) => <li key={w.app} className="mk-tile"><h3><Link to={'/one/apps?view=' + sectionSlug(APP_SECTIONS.find((s) => s.apps.includes(w.app))!.title) + '#app-' + w.app}>{PRODUCTS[w.app as ProductId].name}</Link></h3><p>{w.text}</p></li>)}
        </ul>
      </Band>
      <Band id="suite-without" title="And without it" lead={role.without}><p className="mk-quote">{app.closing}</p></Band>
      <Band id="suite-proof" tone="warm" title="Proof, not promises">
        <Checklist items={role.proof} />
        <div className="row">
          <LinkButton icon={Layers} to="/one/apps" variant="secondary">See all the apps</LinkButton>
          <LinkButton icon={LogIn} to="/" variant="secondary">Choose your app</LinkButton>
        </div>
      </Band>
    </>
  )
}
