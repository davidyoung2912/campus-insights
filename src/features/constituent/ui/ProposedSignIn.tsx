import { useEffect, useState } from 'react'
import { useNavigate } from 'react-router'
import { choosePersona, forgetPersonas } from '../../../shared/constituent/personaChoice'
import { clearDeviceData } from '../../../shared/data/deviceStorage'
import { resetSettings } from '../../../shared/settings/store'
import { PRODUCTS } from '../../../shared/product/product'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { ArrowLeft, BookOpen, CircleUser, RotateCcw } from '../../../shared/ui/icons'
import { Logo } from '../../../shared/ui/Logo'
import type { AppDef } from '../domain/apps'

/**
 * The sign-in page of a proposed app (Capital, Projects, Talent, Marketplace, Safety): one tap per persona. There are no accounts yet, so there is no form to fill in and nothing
 * is sent anywhere; accounts and server-side access arrive with the functionality.
 */
export function ProposedSignIn({ app }: { app: AppDef }) {
  const product = PRODUCTS[app.id]
  const navigate = useNavigate()
  const [wasReset, setWasReset] = useState(false)
  useEffect(() => { document.title = `Sign in · ${product.name}`; window.scrollTo(0, 0) }, [product.name])
  const enter = (code: string) => { choosePersona(app.id, code); void navigate(product.homePath) }
  const reset = () => { clearDeviceData(); forgetPersonas(); resetSettings(); setWasReset(true) }
  return (
    <main className="page signin constituent-signin" id="main" tabIndex={-1}>
      <Logo className="signin__logo" decorative product={app.id} />
      <p className="signin__tagline">{product.tagline}<span className="signin__slogan">{product.slogan}</span></p>
      <h1 className="visually-hidden">{product.name}</h1>
      <Banner kind="info" title="A preview of a proposed app"><p>There are no accounts or passwords yet. Choosing a persona opens the app on this device; every page is a placeholder.</p></Banner>
      <p className="signin__learn row">
        <LinkButton icon={BookOpen} to={product.aboutPath} variant="secondary">Learn More</LinkButton>
        <LinkButton icon={ArrowLeft} to="/" variant="secondary">Choose another app</LinkButton>
      </p>
      <section className="signin__divided" aria-labelledby="ps-personas-h">
        <h2 id="ps-personas-h">Demonstration Accounts</h2>
        <p>Pick a persona to sign in with one tap.</p>
        <ul className="demo-accounts">
          {app.profiles.map((p) => (
            <li key={p.code}>
              <button type="button" onClick={() => enter(p.code)}>
                <CircleUser aria-hidden="true" focusable="false" className="btn__icon" />
                <span className="demo-accounts__name">{p.name}</span>
                <span className="demo-accounts__role">{p.story}</span>
              </button>
            </li>
          ))}
        </ul>
      </section>
      <section className="signin__divided" aria-labelledby="ps-reset-h">
        <h2 id="ps-reset-h">Reset Demonstration</h2>
        <p>Clears the settings, chosen persona and introductions {product.name} keeps on this device and returns it to the defaults.</p>
        <Button icon={RotateCcw} variant="secondary" onClick={reset}>Reset Demonstration</Button>
        <div role="status" aria-live="polite">{wasReset && <p>The demonstration is reset to its defaults.</p>}</div>
      </section>
    </main>
  )
}
