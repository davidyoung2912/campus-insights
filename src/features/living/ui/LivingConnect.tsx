import { ConnectRelayView } from '../../../shared/connect/ConnectRelayView'
import { useLivingConnect } from '../hooks/useLivingConnect'

/** From your university (Campus Connect): relayed emergency notices and approved links. Draws nothing while loading, on a failure or when nothing is shared, so Home never shows a false empty. */
export function LivingConnect() {
  const q = useLivingConnect()
  return q.data ? <ConnectRelayView data={q.data} idPrefix="lv-connect" /> : null
}
