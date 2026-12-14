import { useEffect, useRef, useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, useLocation, useNavigationType } from 'react-router'
import { zodResolver } from '@hookform/resolvers/zod'
import { authProvider } from '../auth/instance'
import { chosenAccount } from '../auth/chosenAccount'
import { SESSION_ENDED_KEY } from '../auth/httpProvider'
import { AuthError } from '../auth/provider'
import { DEMO_ACCOUNTS, DEMO_PASSWORD } from '../auth/demoAccounts'
import { signInErrorMessage, signInSchema, type SignInValues } from '../auth/signIn'
import { clearDeviceData, sessionStore } from '../data/deviceStorage'
import { DemoResetBanner } from '../demo/DemoResetBanner'
import { resetSettings } from '../settings/store'
import { Banner } from './Banner'
import { Button, LinkButton } from './Button'
import { Card } from './Card'
import { ErrorSummary, Field } from './Field'
import { ArrowLeft, ChevronDown, ChevronUp, LogIn, KeyRound, BookOpen, CircleUser, RotateCcw } from './icons'
import { Logo } from './Logo'
import { WaitDialog } from './WaitDialog'

/** The wait dialog stays up at least this long, so it never flashes. */
const MIN_WAIT_MS = 1000

/** Read once: a session the server ended says so on this page, then the note is gone. */
function takeEndedNote(): boolean {
  const store = sessionStore()
  try {
    const ended = store?.getItem(SESSION_ENDED_KEY) === '1'
    store?.removeItem(SESSION_ENDED_KEY)
    return ended
  } catch {
    return false
  }
}

/** The sign-in page: the logo, one h1, a short intro, the form in a card, and the demo accounts. */
export function SignInScreen() {
  const [ended] = useState(takeEndedNote)
  // Arriving here from another page (the About site's sign-in buttons) starts at the top, with focus at the start of the page for keyboard and screen-reader users.
  const main = useRef<HTMLElement>(null)
  const navType = useNavigationType()
  useEffect(() => {
    window.scrollTo(0, 0)
    if (navType === 'PUSH') main.current?.focus({ preventScroll: true })
  }, [navType])
  const [busy, setBusy] = useState(false)
  const [serverError, setServerError] = useState('')
  const [wrongProduct, setWrongProduct] = useState(false)
  const [wasReset, setWasReset] = useState(false)
  const [accountsOpen, setAccountsOpen] = useState(true)
  const chosen = chosenAccount(useLocation().state)
  const { register, handleSubmit, formState: { errors } } = useForm<SignInValues>({ resolver: zodResolver(signInSchema), defaultValues: { identifier: '', password: '', remember: true } })

  const run = async (identifier: string, password: string, remember: boolean) => {
    setBusy(true)
    setServerError('')
    setWrongProduct(false)
    const started = Date.now()
    try {
      await authProvider.signIn({ identifier, password, remember, minMs: MIN_WAIT_MS, product: 'insights' })
    } catch (e) {
      // A failure also waits out the minimum, so the dialog never just flashes.
      const left = MIN_WAIT_MS - (Date.now() - started)
      if (left > 0) await new Promise<void>((done) => { window.setTimeout(done, left) })
      setServerError(e instanceof AuthError ? signInErrorMessage(e.code, 'insights') : signInErrorMessage('unavailable'))
      setWrongProduct(e instanceof AuthError && e.code === 'wrongProduct')
    } finally {
      setBusy(false)
    }
  }

  /** Forgets everything this device kept for the demo: settings, the welcome tour flag and any stored session. */
  const resetDemo = () => {
    clearDeviceData()
    resetSettings()
    setServerError('')
    setWasReset(true)
  }

  const problems = [errors.identifier?.message, errors.password?.message, serverError].filter((x): x is string => !!x)
  return (
    <>
      <main className="page signin" id="main" ref={main} tabIndex={-1}>
        <Link to="/about" className="signin__about" aria-label="About Campus Insights"><Logo className="signin__logo" decorative /></Link>
        <p className="signin__tagline">The Insights Engine<span className="signin__slogan">See More. Understand More. Do More.</span></p>
        <h1 className="visually-hidden">Campus Insights</h1>
        {ended && <Banner kind="info" title="Your session ended"><p>You were signed out. Sign in again to continue.</p></Banner>}
        <DemoResetBanner />
        <ErrorSummary title="Please fix the following" errors={problems} />
        {wrongProduct && <p><LinkButton icon={LogIn} to="/living/sign-in" variant="secondary">Open the Campus Living sign-in</LinkButton></p>}
        {chosen && (
          <Card>
            <h2>Try as {chosen.name}</h2>
            <p>A fictional demonstration account: {chosen.role}.</p>
            <Button icon={LogIn} block disabled={busy} onClick={() => void run(chosen.username, DEMO_PASSWORD, true)}>Sign in as {chosen.name}</Button>
          </Card>
        )}
        <Card>
          <form onSubmit={(e) => void handleSubmit((v) => run(v.identifier, v.password, v.remember))(e)} noValidate>
            <Field label="Email address or user name" autoComplete="username" inputMode="email" autoCapitalize="none" spellCheck={false} error={errors.identifier?.message} {...register('identifier')} />
            <Field label="Password" reveal autoComplete="current-password" error={errors.password?.message} {...register('password')} />
            <label className="choice">
              <input type="checkbox" {...register('remember')} />
              <span>Keep me signed in on this device</span>
            </label>
            <Button icon={LogIn} type="submit" block disabled={busy} variant={chosen ? 'secondary' : 'primary'}>{busy ? 'Signing in…' : 'Sign in'}</Button>
          </form>
        </Card>
        <p className="signin__learn row">
          <LinkButton icon={BookOpen} to="/about" variant="secondary">Learn More</LinkButton>
          <LinkButton icon={ArrowLeft} to="/" variant="secondary">Choose another app</LinkButton>
        </p>
        <section className="signin__divided" aria-labelledby="demo-accounts-h">
          <div className="demo-accounts__head">
            <h2 id="demo-accounts-h">Demonstration Accounts</h2>
            <Button variant="secondary" className="demo-accounts__toggle" icon={accountsOpen ? ChevronUp : ChevronDown} aria-expanded={accountsOpen} aria-controls="demo-accounts-list" onClick={() => setAccountsOpen(!accountsOpen)}>
              <span className="visually-hidden">{accountsOpen ? 'Collapse' : 'Expand'} Demonstration Accounts</span>
            </Button>
          </div>
          <p>Pick a persona to sign in with one tap.</p>
          <ul className="demo-accounts" id="demo-accounts-list" hidden={!accountsOpen}>
            {DEMO_ACCOUNTS.map((a) => (
              <li key={a.username}>
                <button type="button" disabled={busy} onClick={() => void run(a.username, DEMO_PASSWORD, true)}><CircleUser aria-hidden="true" focusable="false" className="btn__icon" />
                  <span className="demo-accounts__name">{a.name}</span>
                  <span className="demo-accounts__role">{a.role} · {a.username}</span>
                </button>
              </li>
            ))}
          </ul>
        </section>
        <section className="signin__divided" aria-labelledby="reset-demo-h">
          <h2 id="reset-demo-h">Reset Demonstration</h2>
          <p>Clears the settings and saved choices Campus Insights keeps on this device and returns it to the defaults. It does not change any data on the server.</p>
          <Button icon={RotateCcw} variant="secondary" disabled={busy} onClick={resetDemo}>Reset Demonstration</Button>
          <div role="status" aria-live="polite">{wasReset && <p>The demonstration is reset to its defaults.</p>}</div>
        </section>
      </main>
      {busy && <WaitDialog icon={KeyRound} title="Signing in" subtext="Checking your details with the server.">Please wait while Campus Insights signs you in and gets your workspace ready. This only takes a moment.</WaitDialog>}
    </>
  )
}
