import { describe, expect, it } from 'vitest'
import { probeHubUrl, probeProblem, probeVerdict, type ProbeResult } from './probeModel'

const r = (transport: ProbeResult['transport'], ok: boolean): ProbeResult => ({ transport, ok })

describe('probeHubUrl', () => {
  it('puts the hub beside the REST routes', () => {
    expect(probeHubUrl('/api/v1')).toBe('/hubs/probe')
    expect(probeHubUrl('https://host.example/api/v1/')).toBe('https://host.example/hubs/probe')
    expect(probeHubUrl('https://host.example')).toBe('https://host.example/hubs/probe')
  })
})

describe('probeVerdict', () => {
  it('names the best transport that worked', () => {
    expect(probeVerdict([])).toBe('UNTESTED')
    expect(probeVerdict([r('WebSockets', true), r('LongPolling', true)])).toBe('WEBSOCKETS')
    expect(probeVerdict([r('WebSockets', false), r('ServerSentEvents', true), r('LongPolling', true)])).toBe('SERVER_SENT_EVENTS')
    expect(probeVerdict([r('WebSockets', false), r('ServerSentEvents', false), r('LongPolling', true)])).toBe('LONG_POLLING')
    expect(probeVerdict([r('WebSockets', false), r('LongPolling', false)])).toBe('NONE')
  })
})

describe('probeProblem', () => {
  it('shows fixed words, never the raw message', () => {
    expect(probeProblem(new Error('timeout'))).toBe('Timed out')
    expect(probeProblem(new Error('Failed to fetch https://secret.host/x'))).toBe('Blocked or unreachable')
    expect(probeProblem(new Error('something at 10.0.0.5'))).toBe('Failed')
    expect(probeProblem('x')).toBe('Failed')
  })
})
