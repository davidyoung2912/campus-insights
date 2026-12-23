import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { CONNECT_FLOWS } from '../domain/connectPictures'

/** The process path above a Campus Connect page that is still a plan. */
export function ConnectFlowPicture({ page }: { page: string }) {
  const ask = useHelpAboutPictures()
  const flow = CONNECT_FLOWS[page]
  if (!flow) return null
  return <Picture id={`connect-flow-${page}`} data={flow.data} points={[{ markId: '0', text: flow.line }]} onAsk={ask} />
}
