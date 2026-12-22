import { Link } from 'react-router'
import { PRODUCTS, type AppId } from '../../../../shared/product/product'
import { LinkButton } from '../../../../shared/ui/Button'
import { CircleUser, LogIn } from '../../../../shared/ui/icons'
import { useSession } from '../../../../shared/auth/useSession'
import { Band, Checklist, Hero, SiteTable } from '../../ui/Blocks'
import type { SitePage } from '../../domain/content'
import { HERO_LOGOS, PRODUCT_LOGOS } from '../../ui/heroLogos'
import { PRODUCT_PAGES, TRY_PEOPLE, type Band as BandData, type ProductPageData } from '../domain/pages'
import { OVERVIEWS, type Item } from '../domain/content'

const Items = ({ items }: { items: readonly Item[] }) => (
  <ul className="mk-grid">
    {items.map((i) => (
      <li key={i.title} className="mk-tile">
        <p className="mk-tag">{i.status}</p>
        <h3>{i.title}</h3>
        <p>{i.text}</p>
      </li>
    ))}
  </ul>
)

function BandView({ b }: { b: BandData }) {
  return (
    <Band id={b.id} title={b.title} lead={b.lead} tone={b.tone}>
      {b.items && <Items items={b.items} />}
      {b.steps && <ol className="mk-grid">{b.steps.map((s, n) => <li key={s.title} className="mk-tile"><p className="mk-tag">Step {n + 1}</p><h3>{s.title}</h3><p>{s.text}</p></li>)}</ol>}
      {b.table && <SiteTable caption={b.table.caption} head={b.table.head} rows={b.table.rows} />}
      {b.list && <Checklist items={b.list} />}
    </Band>
  )
}

/** One product page of a Campus Family, Crew, Leasing or Connect About site, drawn from `PRODUCT_PAGES`. */
export function ProductPage({ id, page }: { id: AppId; page: SitePage }) {
  const data: ProductPageData | undefined = PRODUCT_PAGES[id].find((p) => p.path === page.path)
  if (!data) return null
  return (
    <>
      <Hero page={page} pose={data.pose} kicker={data.kicker} logo={PRODUCT_LOGOS[id][data.path]} />
      {data.bands.map((b) => <BandView key={b.id} b={b} />)}
      <Band id="more" title="Keep reading">
        <p>See <Link to={`${PRODUCTS[id].aboutPath}/status`}>Status</Link> for everything that works and everything that does not, and <Link to={`${PRODUCTS[id].aboutPath}/next`}>What's Next</Link> for what comes after.</p>
      </Band>
    </>
  )
}

/** Try it: each fictional person, what they see and what they never see. Sign-in takes one tap per person. */
export function Try({ id, page }: { id: AppId; page: SitePage }) {
  const product = PRODUCTS[id]
  const session = useSession()
  const people = TRY_PEOPLE[id]
  return (
    <>
      <Hero page={page} pose="wave" kicker="Try it" logo={HERO_LOGOS.demo} />
      <Band id="people" title={`Meet ${people.length === 1 ? 'the demonstration person' : 'the demonstration people'}`} lead="Each is fictional and sees something different. The sign-in page signs in with one tap, so nothing is entered by hand.">
        {session && <p className="muted">You are signed in. Sign out first to try another person.</p>}
        <ul className="mk-grid">
          {people.map((p) => (
            <li key={p.name} className="mk-tile">
              <p className="mk-tag">{p.story}</p>
              <h3>{p.name}</h3>
              <p>{p.intro}</p>
              <h4>Sees</h4>
              <Checklist items={p.sees} />
              <h4>Never sees</h4>
              <Checklist items={p.never} />
            </li>
          ))}
        </ul>
        <p className="row">
          {!session && <LinkButton icon={LogIn} to={product.signInPath}>{id === 'leasing' ? 'Open the preview' : 'Go to sign in'}</LinkButton>}
          {id === 'leasing' && <LinkButton icon={CircleUser} to={product.homePath} variant="secondary">Look around as a visitor</LinkButton>}
        </p>
      </Band>
      <Band id="first" tone="warm" title="What it is for" lead={OVERVIEWS[id].summary}>
        <p>{OVERVIEWS[id].intro}</p>
      </Band>
    </>
  )
}
