import type { PictureData } from '../../../shared/visual/logic/model'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'

/** A picture in a constituent app: its mark card opens the help sheet. */
export function Visual({ id, data }: { id: string; data: PictureData }) {
  const ask = useHelpAboutPictures()
  return <Picture id={id} data={data} onAsk={ask} />
}
