import { useEffect, useRef, useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link, Navigate, useNavigate } from 'react-router'
import { zodResolver } from '@hookform/resolvers/zod'
import { authProvider } from '../../../shared/auth/instance'
import { AuthError } from '../../../shared/auth/provider'
import { DEMO_PASSWORD } from '../../../shared/auth/demoAccounts'
import { signInErrorMessage, signInSchema, type SignInValues } from '../../../shared/auth/signIn'
import { useSession } from '../../../shared/auth/useSession'
import { clearDeviceData } from '../../../shared/data/deviceStorage'
import { resetSettings } from '../../../shared/settings/store'
import { forgetPersonas } from '../../../shared/constituent/personaChoice'
import { PreviewPersonas } from '../../../shared/constituent/PreviewPersonas'
import { CONSTITUENT_ACCOUNTS } from '../../../shared/constituent/accounts'
import { PRODUCTS, productForDomain } from '../../../shared/product/product'
import { AccountGroup } from '../../../shared/ui/AccountGroup'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ErrorSummary, Field } from '../../../shared/ui/Field'
import { ArrowLeft, BookOpen, Eye, KeyRound, LogIn, RotateCcw } from '../../../shared/ui/icons'
import { PersonaCard } from '../../../shared/ui/PersonaCard'
import { useExpandedGroups } from '../../../shared/hooks/useExpandedGroups'
import { Logo } from '../../../shared/ui/Logo'
import { StandaloneTools } from '../../../shared/tools/ToolsButtons'
import { WaitDialog } from '../../../shared/ui/WaitDialog'
import type { AppDef } from '../domain/apps'

/** The wait dialog stays up at least this long, so it never flashes. */
const MIN_WAIT_MS = 1000

/**
 * The sign-in page of Campus Family, Crew, Leasing or Connect: the form and the demonstration accounts (one tap each). It signs in through the same endpoint as every other product;
 * an account that belongs to another product is signed out again at once and told so. Campus Leasing also opens without signing in, as a visitor.
 */
export function ConstituentSignIn({ app }: { app: AppDef }) {
  const product = PRODUCTS[app.id]
  const navigate = useNavigate()
  const session = useSession()
  const main = useRef<HTMLElement>(null)
  const groups = useExpandedGroups(app.id)
  const [busy, setBusy] = useState(false)
  const [serverError, setServerError] = useState('')
  const [wasReset, setWasReset] = useState(false)
  const { register, handleSubmit, formState: { errors } } = useForm<SignInValues>({ resolver: zodResolver(signInSchema), defaultValues: { identifier: '', password: '', remember: true } })
  useEffect(() => { document.title = `Sign in · ${product.name}`; window.scrollTo(0, 0) }, [product.name])
  // Someone already signed in has no use for this page: an account of this app goes to its home, anyone else to theirs.
  if (session) return <Navigate to={PRODUCTS[productForDomain(session.user.accessDomain)].homePath} replace />

  const run = async (identifier: string, password: string, remember: boolean) => {
    setBusy(true)
    setServerError('')
    const started = Date.now()
    try {
      await authProvider.signIn({ identifier, password, remember, minMs: MIN_WAIT_MS, product: app.id })
      groups.remember()
      void navigate(product.homePath)
    } catch (e) {
      // A failure also waits out the minimum, so the dialog never just flashes.
      const left = MIN_WAIT_MS - (Date.now() - started)
      if (left > 0) await new Promise<void>((done) => { window.setTimeout(done, left) })
      setServerError(signInErrorMessage(e instanceof AuthError ? e.code : 'unavailable', app.id))
    } finally {
      setBusy(false)
    }
  }
  const resetDemo = () => { clearDeviceData(); forgetPersonas(); resetSettings(); groups.closeAll(); setServerError(''); setWasReset(true) }
  const accounts = CONSTITUENT_ACCOUNTS.filter((a) => a.app === app.id)
  const problems = [errors.identifier?.message, errors.password?.message, serverError].filter((x): x is string => !!x)
  return (
    <>
      <main className="page signin constituent-signin" id="main" ref={main} tabIndex={-1}>
        <Link to={product.aboutPath} className="signin__about" aria-label={`About ${product.name}`}><Logo className="signin__logo" decorative product={app.id} /></Link>
        <p className="signin__tagline">{product.tagline}<span className="signin__slogan">{product.slogan}</span></p>
        <h1 className="visually-hidden">{product.name}</h1>
        <ErrorSummary title="Please fix the following" errors={problems} />
        <Card>
          <form onSubmit={(e) => void handleSubmit((v) => run(v.identifier, v.password, v.remember))(e)} noValidate>
            <Field label="Email address or user name" autoComplete="username" inputMode="email" autoCapitalize="none" spellCheck={false} error={errors.identifier?.message} {...register('identifier')} />
            <Field label="Password" reveal autoComplete="current-password" error={errors.password?.message} {...register('password')} />
            <label className="choice"><input type="checkbox" {...register('remember')} /><span>Keep me signed in on this device</span></label>
            <Button icon={LogIn} type="submit" block disabled={busy}>{busy ? 'Signing in…' : 'Sign in'}</Button>
          </form>
        </Card>
        <p className="signin__learn row">
          <LinkButton icon={BookOpen} to={product.aboutPath} variant="secondary">Learn More</LinkButton>
          {app.publicEntry && <LinkButton icon={Eye} to={product.homePath} variant="secondary">Look around as a visitor</LinkButton>}
          <LinkButton icon={ArrowLeft} to="/" variant="secondary">Choose another app</LinkButton>
        </p>
        {app.id === 'leasing' && <StandaloneTools />}
        {(app.groups ?? []).map((g) => {
          const inGroup = g.codes.flatMap((code) => accounts.filter((a) => a.profile === code))
          if (inGroup.length === 0) return null
          return (
            <AccountGroup key={g.title} title={g.title} blurb={g.blurb} open={groups.isOpen(g.title)} onToggle={() => groups.toggle(g.title)}>
              {inGroup.map((a) => {
                const p = app.profiles.find((x) => x.code === a.profile)
                return (
                  <PersonaCard key={a.username} detailKey={a.username} name={p?.name ?? a.profile} line={a.note ?? p?.story ?? ''} disabled={busy} onSignIn={() => void run(a.username, DEMO_PASSWORD, true)}
                    firstSteps={p?.welcome.firstSteps} sees={p?.includes} notSeen={p?.excludes} />
                )
              })}
            </AccountGroup>
          )
        })}
        <PreviewPersonas app={app.id} groups={groups} />
        <section className="signin__divided" aria-labelledby="cs-reset-h">
          <h2 id="cs-reset-h">Reset Demonstration</h2>
          <p>Clears the settings, saved choices and introductions {product.name} keeps on this device and returns it to the defaults. It does not change any data on the server.</p>
          <Button icon={RotateCcw} variant="secondary" disabled={busy} onClick={resetDemo}>Reset Demonstration</Button>
          <div role="status" aria-live="polite">{wasReset && <p>The demonstration is reset to its defaults.</p>}</div>
        </section>
      </main>
      {busy && <WaitDialog icon={KeyRound} title="Signing in" subtext="Checking your details with the server.">{`Please wait while ${product.name} signs you in and gets your account ready. This only takes a moment.`}</WaitDialog>}
    </>
  )
}
