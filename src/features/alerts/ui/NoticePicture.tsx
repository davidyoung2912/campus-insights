import { useNotifications } from '../../../shared/notifications/useNotifications'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { noticePicture } from '../logic/pictures'

/** The same notices as the list below (one query between them). */
export function NoticePicture() {
  const query = useNotifications()
  const onAsk = useAskAboutMark('Notices by date')
  if (!query.data) return null
  return <Picture id="alerts-notices" data={noticePicture(query.data.data.items)} facts={[]} onAsk={onAsk} />
}
