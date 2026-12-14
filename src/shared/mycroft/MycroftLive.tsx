import { useEffect, useRef, useState } from 'react'
import { useQueryClient, type QueryClient } from '@tanstack/react-query'
import { Link } from 'react-router'
import { API_BASE } from '../api/http'
import { listMycroftChanges } from '../api/endpoints'
import { queryKeys, type KeyOwner } from '../api/queryKeys'
import { authProvider } from '../auth/instance'
import { useWorkspace } from '../workspace/useWorkspace'
import { Bell, X } from '../ui/icons'
import {
  HINT_NAMES, TOAST_MS, canReadFindings, cursorPollDelay, gapLine, hubUrl, mayConnect, needsFreshToken, parseFindingHint, reconnectDelay, refreshFor, toastFor,
  type ChangeKind, type HintName, type Refresh,
} from './liveModel'
import { liveFor, liveStatus, setLiveStatus } from './liveState'

const API = (import.meta.env.VITE_API_URL as string | undefined)?.trim() || API_BASE

/** Reads again what a hint (or a change found on the cursor) says is out of date. Everything refetched goes through the REST API, so scope and permission are checked there. */
function refresh(client: QueryClient, owner: KeyOwner, what: readonly Refresh[], findingId?: string): void {
  for (const r of what) {
    if (r === 'finding') void client.invalidateQueries({ queryKey: queryKeys.mycroft(owner, 'finding', ...(findingId ? [findingId] : [])) })
    else if (r === 'findings') void client.invalidateQueries({ queryKey: queryKeys.mycroft(owner, 'findings') })
    else if (r === 'notifications') { void client.invalidateQueries({ queryKey: queryKeys.work(owner, 'notifications') }); void client.invalidateQueries({ queryKey: queryKeys.work(owner, 'notifications-unread') }) }
    else if (r === 'briefing') void client.invalidateQueries({ queryKey: queryKeys.work(owner, 'winston-briefing') })
    else void client.invalidateQueries({ predicate: (q) => q.queryKey.includes('analytics') && q.queryKey.some((k) => typeof k === 'string' && k.startsWith('mycroft-')) })
  }
}

interface Toast { text: string; findingId?: string; n: number }

/**
 * Mycroft's live connection (plan 5.3 and 5.4), mounted once for a signed-in member of staff. The hub only pushes hints; each one makes the page read the authorised view again. The change
 * cursor runs on connect, on reconnect, when the tab returns to view, and on a timer while the hub is down, so a hint that never arrived loses nothing.
 */
export function MycroftLive() {
  const client = useQueryClient()
  const { owner, user } = useWorkspace()
  const [toast, setToast] = useState<Toast | null>(null)
  const counter = useRef(0)
  const cursor = useRef<string | undefined>(undefined)
  const connect = mayConnect(user ? { permissions: user.permissions } : undefined)
  const reads = canReadFindings(user?.permissions)
  const userId = owner.userId

  useEffect(() => {
    if (!connect) { setLiveStatus('off'); return }
    let stopped = false
    let attempt = 0
    let restart: ReturnType<typeof setTimeout> | undefined
    let poll: ReturnType<typeof setTimeout> | undefined
    let settle: ReturnType<typeof setTimeout> | undefined
    let connection: import('@microsoft/signalr').HubConnection | undefined

    const say = (text: string, findingId?: string) => setToast({ text, findingId, n: ++counter.current })

    /** Reads the cursor until nothing is left. `silent` moves the cursor on without saying anything (a hint just said it). */
    const catchUp = async (silent: boolean) => {
      if (!reads || stopped) return
      try {
        let moved = 0
        let last: { kind: ChangeKind; findingId: string } | undefined
        for (let guard = 0; guard < 20; guard++) {
          const page = (await listMycroftChanges(cursor.current)).data
          if (cursor.current !== undefined) {
            for (const c of page.items) { refresh(client, owner, refreshFor('findingChanged'), c.findingId); last = { kind: c.kind as ChangeKind, findingId: c.findingId } }
            moved += page.items.length
          }
          cursor.current = page.cursor
          if (!page.more) break
        }
        if (moved > 0) { refresh(client, owner, [...refreshFor('notificationCreated'), ...refreshFor('briefingChanged')]) }
        if (!silent && moved > 0) say(gapLine(moved) ?? '', moved === 1 ? last?.findingId : undefined)
      } catch { /* the cursor is read again on the next trigger */ }
    }

    const soon = () => { clearTimeout(settle); settle = setTimeout(() => void catchUp(true), 400) }

    const onHint = (name: HintName, payload: unknown) => {
      const hint = name === 'findingChanged' ? parseFindingHint(payload) : null
      refresh(client, owner, refreshFor(name), hint?.findingId)
      if (hint) {
        const line = toastFor(hint.kind)
        if (line) say(line, hint.findingId)
        soon()
      }
    }

    const start = async () => {
      if (stopped || !connection) return
      setLiveStatus('connecting')
      try {
        await connection.start()
        if (stopped) { await connection.stop(); return }
        attempt = 0
        setLiveStatus('live')
        void catchUp(false)
      } catch {
        attempt++
        setLiveStatus('down')
        restart = setTimeout(() => void start(), reconnectDelay(attempt))
      }
    }

    const tickPoll = () => {
      poll = setTimeout(() => {
        if (liveStatus() !== 'live') void catchUp(false)
        tickPoll()
      }, cursorPollDelay(liveStatus() === 'live' ? 0 : liveFor()))
    }

    const onVisible = () => { if (document.visibilityState === 'visible') void catchUp(false) }

    void (async () => {
      const signalr = await import('@microsoft/signalr')
      if (stopped) return
      connection = new signalr.HubConnectionBuilder()
        .withUrl(hubUrl(API), {
          // A token with a minute left is renewed first (the cookie refresh), so a reconnect after the server closes an expired one carries a fresh token.
          accessTokenFactory: async () => {
            if (needsFreshToken(authProvider.accessToken(), Date.now())) await authProvider.restore()
            return authProvider.accessToken() ?? ''
          },
        })
        .configureLogging(signalr.LogLevel.None)
        .build()
      for (const name of HINT_NAMES) connection.on(name, (payload: unknown) => onHint(name, payload))
      connection.onclose(() => {
        if (stopped) return
        setLiveStatus('down')
        restart = setTimeout(() => void start(), reconnectDelay(++attempt))
      })
      tickPoll()
      document.addEventListener('visibilitychange', onVisible)
      window.addEventListener('focus', onVisible)
      await start()
    })()

    return () => {
      stopped = true
      clearTimeout(restart); clearTimeout(poll); clearTimeout(settle)
      document.removeEventListener('visibilitychange', onVisible)
      window.removeEventListener('focus', onVisible)
      void connection?.stop()
      setLiveStatus('off')
      cursor.current = undefined
    }
  }, [connect, reads, client, owner, userId])

  useEffect(() => {
    if (!toast) return
    const t = setTimeout(() => setToast(null), TOAST_MS)
    return () => clearTimeout(t)
  }, [toast])

  if (!toast || !toast.text) return null
  return (
    <div className="live-toast no-print" role="status" aria-live="polite">
      <Bell aria-hidden="true" className="live-toast__icon" />
      <span className="live-toast__text">{toast.text}</span>
      {toast.findingId && <Link className="live-toast__link" to={`/findings/${toast.findingId}`} onClick={() => setToast(null)}>Open</Link>}
      <button type="button" className="live-toast__close" aria-label="Dismiss" onClick={() => setToast(null)}><X aria-hidden="true" /></button>
    </div>
  )
}
