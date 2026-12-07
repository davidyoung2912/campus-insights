import { useOnline } from '../hooks/useOnline'
import { Banner } from './Banner'

/** Says so when the browser is offline: the app frame still works, but live data cannot load. */
export function OfflineNote() {
  const online = useOnline()
  if (online) return null
  return <Banner kind="offline" title="You are offline">Live data is unavailable. The app itself still opens, and figures load again when you reconnect.</Banner>
}
