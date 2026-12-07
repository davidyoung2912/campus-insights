import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { Link } from 'react-router'
import { zodResolver } from '@hookform/resolvers/zod'
import { authProvider } from '../auth/instance'
import { SESSION_ENDED_KEY } from '../auth/httpProvider'
import { AuthError } from '../auth/provider'
import { DEMO_ACCOUNTS, DEMO_PASSWORD } from '../auth/demoAccounts'
import { signInErrorMessage, signInSchema, type SignInValues } from '../auth/signIn'
import { sessionStore } from '../data/deviceStorage'
import { Banner } from './Banner'
import { Button } from './Button'
import { Card } from './Card'
import { ErrorSummary, Field } from './Field'
import { Logo } from './Logo'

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
  const [busy, setBusy] = useState(false)
  const [serverError, setServerError] = useState('')
  const { register, handleSubmit, formState: { errors } } = useForm<SignInValues>({ resolver: zodResolver(signInSchema), defaultValues: { identifier: '', password: '', remember: true } })

  const run = async (identifier: string, password: string, remember: boolean) => {
    setBusy(true)
    setServerError('')
    try {
      await authProvider.signIn({ identifier, password, remember })
    } catch (e) {
      setServerError(e instanceof AuthError ? signInErrorMessage(e.code) : signInErrorMessage('unavailable'))
    } finally {
      setBusy(false)
    }
  }

  const problems = [errors.identifier?.message, errors.password?.message, serverError].filter((x): x is string => !!x)
  return (
    <>
      <main className="page signin" id="main">
        <Link to="/about" className="signin__about" aria-label="About Campus Insights"><Logo className="signin__logo" decorative /></Link>
        <h1>Campus Insights</h1>
        <p className="signin__intro">Student-housing operating intelligence. This is a demonstration sign-in over fictional data.</p>
        {ended && <Banner kind="info" title="Your session ended"><p>You were signed out. Sign in again to continue.</p></Banner>}
        <ErrorSummary title="Please fix the following" errors={problems} />
        <Card>
          <form onSubmit={(e) => void handleSubmit((v) => run(v.identifier, v.password, v.remember))(e)} noValidate>
            <Field label="Email address or user name" autoComplete="username" inputMode="email" autoCapitalize="none" spellCheck={false} error={errors.identifier?.message} {...register('identifier')} />
            <Field label="Password" reveal autoComplete="current-password" error={errors.password?.message} {...register('password')} />
            <label className="choice">
              <input type="checkbox" {...register('remember')} />
              <span>Keep me signed in on this device</span>
            </label>
            <Button type="submit" block disabled={busy}>{busy ? 'Signing in…' : 'Sign in'}</Button>
          </form>
        </Card>
        <section aria-labelledby="demo-accounts-h">
          <h2 id="demo-accounts-h">Demo accounts</h2>
          <p>Pick a persona to sign in with one tap.</p>
          <ul className="demo-accounts">
            {DEMO_ACCOUNTS.map((a) => (
              <li key={a.username}>
                <button type="button" disabled={busy} onClick={() => void run(a.username, DEMO_PASSWORD, true)}>
                  <span className="demo-accounts__name">{a.name}</span>
                  <span className="demo-accounts__role">{a.role} · {a.username}</span>
                </button>
              </li>
            ))}
          </ul>
        </section>
      </main>
    </>
  )
}
