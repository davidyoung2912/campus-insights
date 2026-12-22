import { LinkButton } from '../../../shared/ui/Button'
import { LogIn } from '../../../shared/ui/icons'
import { PRODUCTS } from '../../../shared/product/product'
import type { SitePage } from '../domain/content'
import { ECOSYSTEM, ECOSYSTEM_ACCESS, ECOSYSTEM_RULES } from '../domain/ecosystem'
import { bySection } from '../domain/appGroups'
import { Band, Checklist, Hero, SiteTable } from './Blocks'
import { HERO_LOGOS } from './heroLogos'

/** The Campus apps: who each is for and what is built today, with every app's build label stated against what the demonstration does. */
export function Ecosystem({ page }: { page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="presenting" kicker="The Campus apps" logo={HERO_LOGOS.product}>
        <div className="row"><LinkButton icon={LogIn} to="/" className="mk-hero__btn">Choose an app</LinkButton></div>
      </Hero>
      <Band id="eco-apps" title="One platform, many apps" lead="Each audience gets its own address, its own install and its own navigation, over shared design and shared safeguards.">
        {bySection(ECOSYSTEM, (a) => a.id).map((g) => (
          <div key={g.id}>
            <h3 className="mk-h3">{g.title}</h3>
            <ul className="mk-grid">
              {g.items.map((a) => {
                const p = PRODUCTS[a.id]
                return (
                  <li key={a.id} className="mk-tile">
                    <h3>{p.name}</h3>
                    <p><strong>{p.tagline.toLowerCase().replace(/^./, (c) => c.toUpperCase())}.</strong> {p.slogan}</p>
                    <p>For {a.who.toLowerCase()}.</p>
                    <p><strong>{a.status}.</strong> {a.today}</p>
                    <p>{a.first}</p>
                    <p><LinkButton icon={LogIn} to={a.id === 'insights' ? '/sign-in' : p.signInPath} variant="secondary">Open the demo</LinkButton></p>
                  </li>
                )
              })}
            </ul>
          </div>
        ))}
      </Band>
      <Band id="eco-access" tone="warm" title="Who may see what" lead="A starting point to confirm with the owners of each set of records. Each app shows the least it needs.">
        <SiteTable caption={ECOSYSTEM_ACCESS.caption} head={ECOSYSTEM_ACCESS.head} rows={ECOSYSTEM_ACCESS.rows} />
      </Band>
      <Band id="eco-rules" title="Rules every app keeps">
        <Checklist items={ECOSYSTEM_RULES} />
      </Band>
    </>
  )
}
