import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { CREW_FLOWS } from '../domain/crewMorePictures'

/** The process path above a Crew page that is still a plan. */
export function CrewFlowPicture({ page }: { page: string }) {
  const ask = useHelpAboutPictures()
  const flow = CREW_FLOWS[page]
  if (!flow) return null
  return <Picture id={`crew-flow-${page}`} data={flow.data} points={[{ markId: '0', text: flow.line }]} onAsk={ask} />
}
