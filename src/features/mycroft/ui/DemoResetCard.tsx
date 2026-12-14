import { useState } from 'react'
import { isApiError } from '../../../shared/api/errors'
import { authProvider } from '../../../shared/auth/instance'
import { FULL_RESET_PHRASE, MYCROFT_RESET_PHRASE, mycroftResetSentence, phraseMatches, resetView } from '../../../shared/demo/resetStatus'
import { useDemoStatus } from '../../../shared/demo/useDemoStatus'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field } from '../../../shared/ui/Field'
import { LogIn, RotateCcw, Trash2 } from '../../../shared/ui/icons'
import { useResetMycroft, useStartDemoReset } from '../hooks/useMycroft'

/**
 * The danger zone (Mycroft M7): two ways back to a clean demonstration, each behind a typed phrase. Reset Mycroft state is quick and keeps every sign-in; Reset all demonstration data rebuilds the
 * database from the same scripts as db/reset-db.ps1 and ends every session. The consequences are listed before the button, not after it.
 */
export function DemoResetCard({ canFull, canMycroft }: { canFull: boolean; canMycroft: boolean }) {
  return (
    <section aria-labelledby="danger-heading" className="page__section">
      <h3 id="danger-heading">Danger zone</h3>
      <p className="muted">Both resets are for the demonstration database only. Each is audited, and each needs its phrase typed so it cannot be pressed by accident.</p>
      {canMycroft && <MycroftResetForm />}
      {canFull && <FullResetForm />}
      {!canMycroft && !canFull && <p className="muted">Your role cannot reset demonstration data.</p>}
    </section>
  )
}

function MycroftResetForm() {
  const [typed, setTyped] = useState('')
  const reset = useResetMycroft()
  return (
    <Card>
      <h4>Reset Mycroft state</h4>
      <ul className="muted">
        <li>Undoes any Simulator run that is still applied, so the facts go back as they were.</li>
        <li>Clears the captured events, every finding with its evidence, notes and deliveries, and the bell items Mycroft made.</li>
        <li>Asks every rule for a fresh baseline, so what already exists tells nobody.</li>
        <li>Keeps the demonstration data, the rules and settings, and every sign-in.</li>
      </ul>
      <form onSubmit={(e) => { e.preventDefault(); if (phraseMatches(typed, MYCROFT_RESET_PHRASE)) reset.mutate(typed.trim(), { onSuccess: () => setTyped('') }) }}>
        <Field label={'Type ' + MYCROFT_RESET_PHRASE + ' to confirm'} value={typed} onChange={(e) => setTyped(e.target.value)} autoComplete="off" autoCapitalize="characters" spellCheck={false} />
        <Button type="submit" icon={RotateCcw} variant="danger" disabled={!phraseMatches(typed, MYCROFT_RESET_PHRASE) || reset.isPending}>{reset.isPending ? 'Resetting…' : 'Reset Mycroft state'}</Button>
      </form>
      {reset.isError && <p role="alert">{isApiError(reset.error) ? reset.error.message : 'Mycroft could not be reset.'}</p>}
      {reset.data && <Banner kind="success" title="Mycroft state was reset">{mycroftResetSentence(reset.data.data)}</Banner>}
    </Card>
  )
}

function FullResetForm() {
  const [typed, setTyped] = useState('')
  const status = useDemoStatus(true)
  const start = useStartDemoReset()
  const data = status.data?.data
  const view = resetView(data)
  const running = data?.state === 'RUNNING'
  return (
    <Card>
      <h4>Reset all demonstration data</h4>
      <ul className="muted">
        <li>Drops and rebuilds every Campus Insights table from the same scripts as <code>db/reset-db.ps1</code>, then loads the whole synthetic seed again.</li>
        <li>Everything anyone entered is lost: actions, notes, reports, saved views, scenarios, findings, simulator history and the audit trail.</li>
        <li>Every sign-in ends, including yours. Sign in again with a demonstration account.</li>
        <li>While it runs, every page and every sign-in answers that the data is being rebuilt. It takes a few minutes.</li>
        <li>If a step fails the page names it, and <code>db/reset-db.ps1</code> is the way back.</li>
      </ul>
      {data && !data.enabled && <Banner kind="info" title="Switched off on this server">Set <code>Demo:ResetEnabled</code> to true where the demonstration runs (user secrets or an environment variable) to allow this.</Banner>}
      {view && (
        <Banner kind={view.tone} title={view.title}>
          {view.text}
          {view.percent !== null && <progress className="living-progress" max={100} value={view.percent} aria-label="Reset progress" />}
          {view.tone === 'success' && <p><Button icon={LogIn} onClick={() => void authProvider.signOut()}>Go to sign-in</Button></p>}
        </Banner>
      )}
      <form onSubmit={(e) => { e.preventDefault(); if (phraseMatches(typed, FULL_RESET_PHRASE)) start.mutate(typed.trim(), { onSuccess: () => setTyped('') }) }}>
        <Field label={'Type ' + FULL_RESET_PHRASE + ' to confirm'} value={typed} onChange={(e) => setTyped(e.target.value)} autoComplete="off" autoCapitalize="characters" spellCheck={false} disabled={running} />
        <Button type="submit" icon={Trash2} variant="danger" disabled={!data?.enabled || running || !phraseMatches(typed, FULL_RESET_PHRASE) || start.isPending}>{running || start.isPending ? 'Rebuilding…' : 'Reset all demonstration data'}</Button>
      </form>
      {start.isError && <p role="alert">{isApiError(start.error) ? start.error.message : 'The reset could not be started.'}</p>}
    </Card>
  )
}
