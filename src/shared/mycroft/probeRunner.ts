import { HttpTransportType, HubConnectionBuilder, LogLevel } from '@microsoft/signalr'
import { PROBE_TRANSPORTS, probeProblem, type ProbeResult, type ProbeTransport } from './probeModel'

/** Mycroft M0 spike (b), temporary. Opens the anonymous probe hub once per transport, times it and closes it. Loaded lazily by the probe card. */

const TYPES: Record<ProbeTransport, HttpTransportType> = {
  WebSockets: HttpTransportType.WebSockets,
  ServerSentEvents: HttpTransportType.ServerSentEvents,
  LongPolling: HttpTransportType.LongPolling,
}

const withTimeout = <T,>(work: Promise<T>, ms: number): Promise<T> =>
  new Promise<T>((resolve, reject) => {
    const timer = setTimeout(() => reject(new Error('timeout')), ms)
    work.then((v) => { clearTimeout(timer); resolve(v) }, (e: unknown) => { clearTimeout(timer); reject(e) })
  })

async function probeOne(url: string, transport: ProbeTransport): Promise<ProbeResult> {
  const connection = new HubConnectionBuilder().withUrl(url, { transport: TYPES[transport] }).configureLogging(LogLevel.None).build()
  let pushedAt = 0
  connection.on('pushed', () => { pushedAt = performance.now() })
  try {
    const t0 = performance.now()
    await withTimeout(connection.start(), 8000)
    const connectMs = performance.now() - t0
    const t1 = performance.now()
    await withTimeout(connection.invoke('Ping'), 5000)
    const roundTripMs = performance.now() - t1
    const t2 = performance.now()
    await withTimeout(connection.invoke('PushLater'), 5000)
    // The invoke returns after the push was sent; give the transport a moment to deliver it.
    for (let i = 0; i < 30 && pushedAt === 0; i++) await new Promise((r) => setTimeout(r, 100))
    return { transport, ok: pushedAt > 0, connectMs, roundTripMs, pushMs: pushedAt > 0 ? pushedAt - t2 : undefined, problem: pushedAt > 0 ? undefined : 'Push not received' }
  } catch (e) {
    return { transport, ok: false, problem: probeProblem(e) }
  } finally {
    await connection.stop().catch(() => undefined)
  }
}

/** Runs the three transports one after another (never together, so they cannot disturb each other's timing). */
export async function runProbe(url: string, onResult: (r: ProbeResult) => void): Promise<ProbeResult[]> {
  const out: ProbeResult[] = []
  for (const t of PROBE_TRANSPORTS) {
    const r = await probeOne(url, t)
    out.push(r)
    onResult(r)
  }
  return out
}
