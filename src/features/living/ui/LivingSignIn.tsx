import { useEffect, useRef, useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, useLocation, useNavigationType } from 'react-router'
import { zodResolver } from '@hookform/resolvers/zod'
import { authProvider } from '../../../shared/auth/instance'
import { SESSION_ENDED_KEY } from '../../../shared/auth/httpProvider'
import { AuthError } from '../../../shared/auth/provider'
import { DEMO_PASSWORD } from '../../../shared/auth/demoAccounts'
import { signInErrorMessage, signInSchema, type SignInValues } from '../../../shared/auth/signIn'
import { forgetPersonas } from '../../../shared/constituent/personaChoice'
import { clearDeviceData, sessionStore } from '../../../shared/data/deviceStorage'
import { PRODUCTS } from '../../../shared/product/product'
import { resetSettings } from '../../../shared/settings/store'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ErrorSummary, Field } from '../../../shared/ui/Field'
import { ArrowLeft, BookOpen, KeyRound, LogIn, RotateCcw } from '../../../shared/ui/icons'
import { PersonaCard } from '../../../shared/ui/PersonaCard'
import { AccountGroup } from '../../../shared/ui/AccountGroup'
import { useExpandedGroups } from '../../../shared/hooks/useExpandedGroups'
import { Logo } from '../../../shared/ui/Logo'
import { WaitDialog } from '../../../shared/ui/WaitDialog'
import { LIVING_ACCOUNTS, LIVING_ROLE_ACCOUNTS } from '../../../shared/living/livingAccounts'
import { chosenLiving } from '../../../shared/living/livingChosen'
import '../../../styles/living.css'

const living = PRODUCTS.living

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

/**
 * The Campus Living sign-in page: the mark, the form, the six demonstration residents, the roommate and the team (one tap each), Learn More and Reset Demonstration. It signs in through the same
 * endpoint as Campus Insights; an account that belongs to Campus Insights is turned away here, signed out again, with a link to the right page.
 */
export default function LivingSignIn() {
  const [ended] = useState(takeEndedNote)
  const main = useRef<HTMLElement>(null)
  const navType = useNavigationType()
  const chosen = chosenLiving(useLocation().state)
  const groups = useExpandedGroups('living', chosen ? 'residents' : undefined)
  const [busy, setBusy] = useState(false)
  const [serverError, setServerError] = useState('')
  const [wrongProduct, setWrongProduct] = useState(false)
  const [wasReset, setWasReset] = useState(false)
  const { register, handleSubmit, formState: { errors } } = useForm<SignInValues>({ resolver: zodResolver(signInSchema), defaultValues: { identifier: '', password: '', remember: true } })
  useEffect(() => {
    document.title = `Sign in · ${living.name}`
    window.scrollTo(0, 0)
    if (navType === 'PUSH') main.current?.focus({ preventScroll: true })
  }, [navType])

  const run = async (identifier: string, password: string, remember: boolean) => {
    setBusy(true)
    setServerError('')
    setWrongProduct(false)
    const started = Date.now()
    try {
      await authProvider.signIn({ identifier, password, remember, minMs: MIN_WAIT_MS, product: 'living' })
      groups.remember()
    } catch (e) {
      // A failure also waits out the minimum, so the dialog never just flashes.
      const left = MIN_WAIT_MS - (Date.now() - started)
      if (left > 0) await new Promise<void>((done) => { window.setTimeout(done, left) })
      setServerError(signInErrorMessage(e instanceof AuthError ? e.code : 'unavailable', 'living'))
      setWrongProduct(e instanceof AuthError && e.code === 'wrongProduct')
    } finally {
      setBusy(false)
    }
  }
  const resetDemo = () => {
    clearDeviceData()
    forgetPersonas()
    resetSettings()
    groups.closeAll()
    setServerError('')
    setWasReset(true)
  }

  const problems = [errors.identifier?.message, errors.password?.message, serverError].filter((x): x is string => !!x)
  return (
    <>
      <main className="page signin living-signin" id="main" ref={main} tabIndex={-1}>
        <Link to={living.aboutPath} className="signin__about" aria-label={`About ${living.name}`}><Logo className="signin__logo" decorative product="living" /></Link>
        <p className="signin__tagline">{living.tagline}<span className="signin__slogan">{living.slogan}</span></p>
        <h1 className="visually-hidden">{living.name}</h1>
        {ended && <Banner kind="info" title="Your session ended"><p>You were signed out. Sign in again to continue.</p></Banner>}
        <ErrorSummary title="Please fix the following" errors={problems} />
        {wrongProduct && <p><LinkButton icon={LogIn} to="/sign-in" variant="secondary">Open the Campus Insights sign-in</LinkButton></p>}
        {chosen && <p role="status">You chose {chosen.name} on the About pages. Press their button to sign in.</p>}
        <Card>
          <form onSubmit={(e) => void handleSubmit((v) => run(v.identifier, v.password, v.remember))(e)} noValidate>
            <Field label="Email address or user name" autoComplete="username" inputMode="email" autoCapitalize="none" spellCheck={false} error={errors.identifier?.message} {...register('identifier')} />
            <Field label="Password" reveal autoComplete="current-password" error={errors.password?.message} {...register('password')} />
            <label className="choice">
              <input type="checkbox" {...register('remember')} />
              <span>Keep me signed in on this device</span>
            </label>
            <Button icon={LogIn} type="submit" block disabled={busy}>{busy ? 'Signing in…' : 'Sign in'}</Button>
          </form>
        </Card>
        <p className="signin__learn row">
          <LinkButton icon={BookOpen} to={living.aboutPath} variant="secondary">Learn More</LinkButton>
          <LinkButton icon={ArrowLeft} to="/" variant="secondary">Choose another app</LinkButton>
        </p>
        <AccountGroup title="Demonstration Residents" blurb="Six fictional residents, one for each stage of a lease. Pick one to sign in with one tap." open={groups.isOpen('residents')} onToggle={() => groups.toggle('residents')}>
            {LIVING_ACCOUNTS.map((a) => (
              <PersonaCard key={a.username} detailKey={a.username} name={a.name} line={`${a.phaseLabel} · ${a.story}`} disabled={busy} current={chosen?.username === a.username} onSignIn={() => void run(a.username, DEMO_PASSWORD, true)} />
            ))}
        </AccountGroup>
        <AccountGroup title="Demonstration Roommate and Team" blurb="A roommate and three people who work for the community. Each sees only their own role." open={groups.isOpen('team')} onToggle={() => groups.toggle('team')}>
            {LIVING_ROLE_ACCOUNTS.map((a) => (
              <PersonaCard key={a.username} detailKey={a.username} name={a.name} line={`${a.role} · ${a.story}`} disabled={busy} onSignIn={() => void run(a.username, DEMO_PASSWORD, true)} />
            ))}
        </AccountGroup>
        <section className="signin__divided" aria-labelledby="living-reset-h">
          <h2 id="living-reset-h">Reset Demonstration</h2>
          <p>Clears the settings and saved choices {living.name} keeps on this device and returns it to the defaults. It does not change any data on the server.</p>
          <Button icon={RotateCcw} variant="secondary" disabled={busy} onClick={resetDemo}>Reset Demonstration</Button>
          <div role="status" aria-live="polite">{wasReset && <p>The demonstration is reset to its defaults.</p>}</div>
        </section>
      </main>
      {busy && <WaitDialog icon={KeyRound} title="Signing in" subtext="Checking your details with the server.">{`Please wait while ${living.name} signs you in and gets your home ready. This only takes a moment.`}</WaitDialog>}
    </>
  )
}
