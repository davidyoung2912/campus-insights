import { useEffect, useRef, useState } from 'react'
import { Link, useNavigationType } from 'react-router'
import { clearDeviceData } from '../../../shared/data/deviceStorage'
import { resetSettings } from '../../../shared/settings/store'
import { Banner } from '../../../shared/ui/Banner'
import { LinkButton, Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Companion } from '../../../shared/ui/Companion'
import { ArrowLeft, BookOpen, CircleUser, RotateCcw } from '../../../shared/ui/icons'
import { Logo } from '../../../shared/ui/Logo'
import { PRODUCTS } from '../../../shared/product/product'
import { LIVING_ACCOUNTS } from '../domain/livingAccounts'
import '../../../styles/living.css'

const living = PRODUCTS.living

/**
 * The Campus Living sign-in page (placeholder until Phase CL2 and CL3): the mark, the six demonstration residents and Learn More. Resident accounts need the
 * server side, so the buttons are present and disabled, and the page says why.
 */
export default function LivingSignIn() {
  const main = useRef<HTMLElement>(null)
  const navType = useNavigationType()
  const [wasReset, setWasReset] = useState(false)
  useEffect(() => {
    document.title = `Sign in · ${living.name}`
    window.scrollTo(0, 0)
    if (navType === 'PUSH') main.current?.focus({ preventScroll: true })
  }, [navType])
  const resetDemo = () => {
    clearDeviceData()
    resetSettings()
    setWasReset(true)
  }
  return (
    <main className="page signin living-signin" id="main" ref={main} tabIndex={-1}>
      <Link to={living.aboutPath} className="signin__about" aria-label={`About ${living.name}`}><Logo className="signin__logo" decorative product="living" /></Link>
      <p className="signin__tagline">{living.tagline}<span className="signin__slogan">{living.slogan}</span></p>
      <h1 className="visually-hidden">{living.name}</h1>
      <Banner kind="info" title="Resident sign-in is not open yet">
        <p>Resident accounts come with the next part of the build. The six demonstration residents below are listed so you can see what is coming; they cannot be used yet.</p>
      </Banner>
      <Card>
        <div className="living-signin__hello">
          <Companion pose="wave" size={96} product="living" />
          <p>Hi, I am Hudson. Once accounts are open you will pick a resident and see the app for that point in the lease.</p>
        </div>
      </Card>
      <p className="signin__learn row">
        <LinkButton icon={BookOpen} to={living.aboutPath} variant="secondary">Learn More</LinkButton>
        <LinkButton icon={ArrowLeft} to="/" variant="secondary">Choose another app</LinkButton>
      </p>
      <section className="signin__divided" aria-labelledby="living-accounts-h">
        <h2 id="living-accounts-h">Demonstration Residents</h2>
        <p>Six fictional residents, one for each stage of a lease.</p>
        <ul className="demo-accounts" id="living-accounts-list">
          {LIVING_ACCOUNTS.map((a) => (
            <li key={a.username}>
              <button type="button" disabled>
                <CircleUser aria-hidden="true" focusable="false" className="btn__icon" />
                <span className="demo-accounts__name">{a.name}</span>
                <span className="demo-accounts__role">{a.phaseLabel} · {a.story}</span>
              </button>
            </li>
          ))}
        </ul>
      </section>
      <section className="signin__divided" aria-labelledby="living-reset-h">
        <h2 id="living-reset-h">Reset Demonstration</h2>
        <p>Clears the settings and saved choices {living.name} keeps on this device and returns it to the defaults. It does not change any data on the server.</p>
        <Button icon={RotateCcw} variant="secondary" onClick={resetDemo}>Reset Demonstration</Button>
        <div role="status" aria-live="polite">{wasReset && <p>The demonstration is reset to its defaults.</p>}</div>
      </section>
    </main>
  )
}
