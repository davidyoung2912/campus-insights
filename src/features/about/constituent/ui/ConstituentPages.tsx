import { PRODUCTS, type ConstituentId } from '../../../../shared/product/product'
import { LinkButton } from '../../../../shared/ui/Button'
import { ArrowLeft, LogIn } from '../../../../shared/ui/icons'
import { Band, Checklist, FaqList, Hero } from '../../ui/Blocks'
import type { SitePage } from '../../domain/content'
import { PRODUCT_LOGOS } from '../../../../shared/product/productLogos'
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

/** The Overview of one of the four apps: who it is for, the ideas behind it, what works today and what it never does. */
export function Overview({ id, page }: { id: ConstituentId; page: SitePage }) {
  const product = PRODUCTS[id]
  const o = OVERVIEWS[id]
  return (
    <>
      <Hero page={page} pose="wave" kicker={product.name} logo={PRODUCT_LOGOS[id].logo}>
        <p className="mk-hero__body">{o.intro} {product.slogan}</p>
        <div className="row">
          <LinkButton icon={LogIn} to={product.signInPath} className="mk-hero__btn">{id === 'leasing' ? 'Open the preview' : 'Try the preview'}</LinkButton>
          <LinkButton icon={ArrowLeft} to="/" variant="secondary" className="mk-hero__btn">Choose another app</LinkButton>
        </div>
      </Hero>
      <Band id="slogan" title={product.slogan} lead="Three ideas behind every page.">
        <ul className="mk-grid">{o.points.map((p) => <li key={p.title} className="mk-tile"><h3>{p.title}</h3><p>{p.text}</p></li>)}</ul>
      </Band>
      <Band id="who" title={product.audience} lead="The demonstration has a fictional person for each of these, so you can see what each one does and does not see.">
        <ul className="mk-grid">{o.people.map((p) => <li key={p.name} className="mk-tile"><h3>{p.name}</h3><p>{p.story}.</p></li>)}</ul>
      </Band>
      <Band id="today" tone="warm" title="What works today" lead="Described honestly: what you can do now and what is still a plan.">
        <Items items={o.items} />
      </Band>
      <Band id="limits" title="What it will not do">
        <Checklist items={o.limits} />
      </Band>
      <Band id="faq" title="Questions">
        <FaqList items={o.faq} />
      </Band>
    </>
  )
}
