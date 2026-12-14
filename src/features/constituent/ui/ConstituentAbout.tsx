import { useEffect } from 'react'
import { Banner } from '../../../shared/ui/Banner'
import { LinkButton } from '../../../shared/ui/Button'
import { ArrowLeft, LogIn } from '../../../shared/ui/icons'
import { Logo } from '../../../shared/ui/Logo'
import { PRODUCTS } from '../../../shared/product/product'
import type { AppDef } from '../domain/apps'

/** Learn More for one of the four new apps: who it is for, what it will do, what is true today. A fuller About site follows when the app is built. */
export function ConstituentAbout({ app }: { app: AppDef }) {
  const product = PRODUCTS[app.id]
  useEffect(() => { document.title = `About · ${product.name}`; window.scrollTo(0, 0) }, [product.name])
  return (
    <main className="page constituent-start constituent-about" id="main" tabIndex={-1}>
      <Logo className="constituent-start__logo" size={176} decorative product={app.id} />
      <h1 className="constituent-start__name">{product.name}</h1>
      <p className="constituent-start__tagline">{product.tagline}</p>
      <p className="constituent-start__slogan">{product.slogan}</p>
      <p className="constituent-start__closing">{product.closing}</p>
      <section aria-labelledby="ab-for-h">
        <h2 id="ab-for-h">{product.audience}</h2>
        <ul>{app.profiles.map((p) => <li key={p.code}><strong>{p.name}.</strong> {p.story}.</li>)}</ul>
      </section>
      <section aria-labelledby="ab-will-h">
        <h2 id="ab-will-h">What it will do</h2>
        <ul>{app.summary.map((s) => <li key={s}>{s}</li>)}</ul>
      </section>
      <Banner kind="info" title="Today"><p>{app.today}</p></Banner>
      <p className="row">
        <LinkButton icon={LogIn} to={product.signInPath}>{app.publicEntry ? 'Open the preview' : 'Try the preview'}</LinkButton>
        <LinkButton icon={ArrowLeft} to="/" variant="secondary">Choose another app</LinkButton>
      </p>
    </main>
  )
}
