import { useState } from 'react'
import { Link } from 'react-router'
import { downloadMyData } from '../../../shared/api/livingEndpoints'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { saveBlob } from '../../../shared/ui/download'
import { Download, ShieldCheck } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'

/** Privacy and my data: what is kept, who sees it, and a copy of it as a file the server builds. */
export default function LivingPrivacy() {
  const [busy, setBusy] = useState(false)
  const [state, setState] = useState<'idle' | 'done' | 'failed'>('idle')
  const download = async () => {
    setBusy(true)
    setState('idle')
    try {
      saveBlob(await downloadMyData(), 'campus-living-my-data.csv')
      setState('done')
    } catch {
      setState('failed')
    } finally {
      setBusy(false)
    }
  }
  return (
    <>
      <PageHeader title="Privacy and my data" subtext="What is kept, who sees it and your copy" icon={ShieldCheck} back />
      <div className="page">
        <Card labelledBy="lv-pv-kept">
          <h2 id="lv-pv-kept">What is kept</h2>
          <p>Your first name, your home and lease dates, and what you do here: updates and answers, charges, repairs, parcels, guest passes, bookings, move-in and move-out records, your renewal answer and what you share with roommates. Everyone and everything in this demonstration is fictional.</p>
        </Card>
        <Card labelledBy="lv-pv-who">
          <h2 id="lv-pv-who">Who sees what</h2>
          <ul>
            <li>Only you can sign in to your record.</li>
            <li>The property team sees the requests and updates it works on. Renewal answers are shown to them as counts, and move-out bookings by home and time.</li>
            <li>Roommates see only what you choose to share, your turn on chores and bills, and whether you have answered about renewing.</li>
            <li>A forwarding address is read only by you.</li>
          </ul>
          <p>This device keeps only your display settings, which introductions you have seen, your Home arrangement and pins, and whether tips are dismissed. Reset Demonstration clears them.</p>
        </Card>
        <Card labelledBy="lv-pv-copy">
          <h2 id="lv-pv-copy">Your copy</h2>
          <p>A CSV file of your own record. Pickup, fast-pass and guest pass codes are left out, and nothing about another resident is included.</p>
          {state === 'failed' && <Banner kind="warning" title="Not downloaded"><p>The file could not be made. Nothing was changed.</p></Banner>}
          <div className="row"><Button icon={Download} disabled={busy} onClick={() => void download()}>{busy ? 'Preparing…' : 'Download my data'}</Button></div>
          <div role="status" aria-live="polite">{state === 'done' && <p>Your file is in your downloads.</p>}</div>
        </Card>
        <p className="muted">See also <Link to="/living/me/records">My records</Link>.</p>
      </div>
    </>
  )
}
