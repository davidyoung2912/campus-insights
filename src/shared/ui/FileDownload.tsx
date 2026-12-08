import { useMutation } from '@tanstack/react-query'
import { saveProblem } from '../property/saveProblem'
import { Banner } from './Banner'
import { Button } from './Button'
import { saveBlob } from './download'
import type { LucideIcon } from './icons'

/** A button for a file the server builds under the person's own access. */
export function FileDownload({ icon, label, fileName, fetchFile }: { icon: LucideIcon; label: string; fileName: string; fetchFile: () => Promise<Blob> }) {
  const download = useMutation({ mutationFn: fetchFile, onSuccess: (blob) => saveBlob(blob, fileName) })
  return (
    <>
      <Button icon={icon} variant="secondary" disabled={download.isPending} onClick={() => download.mutate()}>{label}</Button>
      {download.isError && <Banner kind="danger" title="The file was not downloaded"><p>{saveProblem(download.error)}</p></Banner>}
    </>
  )
}
