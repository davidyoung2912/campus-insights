import { useEffect } from 'react'
import { API_BASE } from '../api/http'
import { listMyChanges } from '../api/endpoints'
import { authProvider } from '../auth/instance'
import { cursorPollDelay, needsFreshToken, reconnectDelay } from '../mycroft/liveModel'
import { LIVE_HINT, SETTLE_MS, liveHubUrl } from './liveFeed'

const API = (import.meta.env.VITE_API_URL as string | undefined)?.trim() || API_BASE

/**
 * The connection to `/hubs/live`. A hint carries nothing: the cursor is read on connect, on a hint, when the tab returns to view and on a timer while the hub is down,
 * and `onChange` runs when it moved. `onChange` must be stable.
 */
export function useLiveChanges(connect: boolean, userId: string, onChange: () => void) {
  useEffect(() => {
    if (!connect) return
    let stopped = false
    let live = false
    let downSince = Date.now()
    let attempt = 0
    let cursor: string | undefined
    let restart: ReturnType<typeof setTimeout> | undefined
    let poll: ReturnType<typeof setTimeout> | undefined
    let settle: ReturnType<typeof setTimeout> | undefined
    let connection: import('@microsoft/signalr').HubConnection | undefined

    const catchUp = async () => {
      if (stopped) return
      try {
        let moved = false
        for (let guard = 0; guard < 20; guard++) {
          const page = (await listMyChanges(cursor)).data
          moved ||= cursor !== undefined && page.items.length > 0
          cursor = page.cursor
          if (!page.more) break
        }
        if (moved && !stopped) onChange()
      } catch { /* the cursor is read again on the next trigger */ }
    }

    const down = () => { if (live) downSince = Date.now(); live = false }

    const start = async () => {
      if (stopped || !connection) return
      try {
        await connection.start()
        if (stopped) { await connection.stop(); return }
        attempt = 0
        live = true
        void catchUp()
      } catch {
        down()
        restart = setTimeout(() => void start(), reconnectDelay(++attempt))
      }
    }

    const tickPoll = () => {
      poll = setTimeout(() => {
        if (!live) void catchUp()
        tickPoll()
      }, cursorPollDelay(live ? 0 : Date.now() - downSince))
    }

    const onVisible = () => { if (document.visibilityState === 'visible') void catchUp() }

    void (async () => {
      const signalr = await import('@microsoft/signalr')
      if (stopped) return
      connection = new signalr.HubConnectionBuilder()
        .withUrl(liveHubUrl(API), {
          accessTokenFactory: async () => {
            if (needsFreshToken(authProvider.accessToken(), Date.now())) await authProvider.restore()
            return authProvider.accessToken() ?? ''
          },
        })
        .configureLogging(signalr.LogLevel.None)
        .build()
      connection.on(LIVE_HINT, () => { clearTimeout(settle); settle = setTimeout(() => void catchUp(), SETTLE_MS) })
      connection.onclose(() => {
        if (stopped) return
        down()
        restart = setTimeout(() => void start(), reconnectDelay(++attempt))
      })
      void catchUp()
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
    }
  }, [connect, userId, onChange])
}
