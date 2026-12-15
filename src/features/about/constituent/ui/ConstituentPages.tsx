import { PRODUCTS, type ConstituentId } from '../../../../shared/product/product'
import { LinkButton } from '../../../../shared/ui/Button'
import { ArrowLeft, LogIn } from '../../../../shared/ui/icons'
import { Band, Checklist, FaqList, Hero } from '../../ui/Blocks'
import type { SitePage } from '../../domain/content'
import { PRODUCT_LOGOS } from '../../../../shared/product/productLogos'
import { OVERVIEWS, TECHNICAL, type Item } from '../domain/content'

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

const standalone = 'Every person, company, property, university and figure is fictional, every connection to another system is simulated, and nothing here connects to a real company system.'

export function Architecture({ id, page }: { id: ConstituentId; page: SitePage }) {
  const product = PRODUCTS[id]
  return (
    <>
      <Hero page={page} pose="checklist" kicker="Architecture" />
      <Band id="platform" title="One platform, six products" lead={`${product.name} shares its API, database and design system with the other Campus apps, and keeps its own address, install and audience.`}>
        <ul className="mk-grid">
          <li className="mk-tile"><h3>One API</h3><p>A C# REST API under /api/v1. Every read and write goes through it, and each route checks the permission and the scope of the person asking.</p></li>
          <li className="mk-tile"><h3>One database</h3><p>SQL Server, reached only through hand-written, parameterized queries. Public identifiers are used in routes; internal keys never leave the server.</p></li>
          <li className="mk-tile"><h3>A thin client</h3><p>A React app that draws what the server returns. It keeps no data store of its own, only display settings and the signed-in session.</p></li>
        </ul>
      </Band>
      <Band id="own" tone="warm" title="Its own space" lead={`${product.name} lives at /${id}, installs as its own app and signs in on its own page.`}>
        <p>{TECHNICAL[id].audienceNote}</p>
      </Band>
      <Band id="demo" title="A demonstration"><p>{standalone}</p></Band>
    </>
  )
}

export function Trust({ id, page }: { id: ConstituentId; page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="thumbs-up" kicker="Trust" />
      <Band id="rely" title="What you can rely on"><Checklist items={TECHNICAL[id].trust} /></Band>
      <Band id="gaps" tone="warm" title="Honest gaps" lead="A gap is stated, not hidden."><p>{standalone}</p></Band>
    </>
  )
}

export function Security({ id, page }: { id: ConstituentId; page: SitePage }) {
  return (
    <>
      <Hero page={page} pose="checklist" kicker="Security" />
      <Band id="server" title="The server decides"><p>{TECHNICAL[id].audienceNote} Hiding a button is never the control: every request is checked again on the server.</p></Band>
      <Band id="limits" tone="warm" title="What it will not do"><Checklist items={OVERVIEWS[id].limits} /></Band>
      <Band id="session" title="Sessions and secrets"><p>Sign-in uses a short-lived access token held only in memory and a refresh cookie the browser cannot read. Keys and connection strings are never in the source.</p></Band>
    </>
  )
}

export function Status({ id, page }: { id: ConstituentId; page: SitePage }) {
  const items = OVERVIEWS[id].items
  const of = (s: Item['status']) => items.filter((i) => i.status === s)
  return (
    <>
      <Hero page={page} pose="checklist" kicker="Status" />
      <Band id="working" title="What works today"><Items items={of('Working')} /></Band>
      {of('Preview').length > 0 && <Band id="preview" tone="warm" title="Preview"><Items items={of('Preview')} /></Band>}
      {of('Planned').length > 0 && <Band id="planned" title="Planned, not built"><Items items={of('Planned')} /></Band>}
    </>
  )
}
