import { useState } from 'react'
import { API_BASE } from '../../../shared/api/http'
import { formatMs, probeHubUrl, probeVerdict, verdictText, type ProbeResult } from '../../../shared/mycroft/probeModel'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Wifi } from '../../../shared/ui/icons'

/** The address the API is served from: the build's absolute address when there is one, else the page's own (the dev proxy). */
const apiBase = (import.meta.env.VITE_API_URL as string | undefined)?.trim() || API_BASE

/** TEMPORARY (Mycroft M0 spike b, removed in M5): which real-time transports work through this host. Sends and shows nothing but timings. */
export function RealtimeProbe() {
  const [results, setResults] = useState<ProbeResult[]>([])
  const [running, setRunning] = useState(false)
  const run = async () => {
    setRunning(true)
    setResults([])
    try {
      const { runProbe } = await import('../../../shared/mycroft/probeRunner')
      await runProbe(probeHubUrl(apiBase), (r) => setResults((all) => [...all, r]))
    } finally {
      setRunning(false)
    }
  }
  const verdict = probeVerdict(running ? [] : results)
  return (
    <Card>
      <h3>Real-time probe (temporary)</h3>
      <p className="muted">Tries each way a browser can keep a live connection to this host: WebSockets, server-sent events and long polling. It carries the server time only, no data.</p>
      <Button icon={Wifi} variant="secondary" onClick={run} disabled={running}>{running ? 'Testing...' : 'Test real-time connection'}</Button>
      {results.length > 0 && (
        <ul aria-label="Real-time probe results">
          {results.map((r) => (
            <li key={r.transport}>
              <strong>{r.transport}</strong>: {r.ok ? 'works' : (r.problem ?? 'failed')}
              {r.ok && ` (connect ${formatMs(r.connectMs)}, round trip ${formatMs(r.roundTripMs)}, push ${formatMs(r.pushMs)})`}
            </li>
          ))}
        </ul>
      )}
      {!running && results.length > 0 && <p role="status"><strong>{verdictText(verdict)}</strong></p>}
    </Card>
  )
}
