import { useState } from 'react'
import { Banner } from '../../../shared/ui/Banner'
import { Images } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { Picture } from '../../../shared/visual/ui/Picture'
import { VisualLinkProvider } from '../../../shared/visual/ui/VisualLinkProvider'
import { askQuestion } from '../../../shared/visual/logic/ask'
import { PICTURE_SAMPLES } from '../pictureFixtures'

const SCRUBBED = ['timeline', 'river']
const HEADLINES = ['skyline', 'terrain', 'river', 'daytheatre', 'building', 'journey']

/** Development only: every picture with made-up values, so the look and the interactions can be judged without a database. /living/dev/pictures shows Hudson. */
export default function PictureGallery() {
  const [asked, setAsked] = useState('')
  return (
    <>
      <PageHeader title="Picture gallery" subtext="Development only: every picture, its interactions and Show me" icon={Images} back />
      <div className="page">
        <Banner kind="info" title="Made-up samples">Nothing here comes from the API.</Banner>
        <p aria-live="polite">{asked}</p>
        <VisualLinkProvider>
          <ul className="stack">
            {PICTURE_SAMPLES.map((data) => (
              <li key={data.kind}>
                <p className="muted">{data.kind}</p>
                <Picture id={`gallery-${data.kind}`} data={data} headline={HEADLINES.includes(data.kind)} scrub={SCRUBBED.includes(data.kind)} onAsk={(mark) => setAsked(askQuestion(data.title, mark))} />
              </li>
            ))}
          </ul>
        </VisualLinkProvider>
        <p id="gallery-row-nov">The matching row for November rent: Show in list comes here.</p>
      </div>
    </>
  )
}
