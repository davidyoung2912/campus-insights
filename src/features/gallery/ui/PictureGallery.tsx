import { useState } from 'react'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Images, Presentation } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { Picture } from '../../../shared/visual/ui/Picture'
import { VisualLinkProvider } from '../../../shared/visual/ui/VisualLinkProvider'
import { askQuestion } from '../../../shared/visual/logic/ask'
import { BEST_OF, PICTURE_SAMPLES } from '../../../shared/visual/logic/pictureSamples'

const SCRUBBED = ['timeline', 'river']
const HEADLINES = ['skyline', 'terrain', 'river', 'daytheatre', 'building', 'journey']

/** Development only: every picture with made-up values, so the look and the interactions can be judged without a database. /living/dev/pictures shows Hudson. */
export default function PictureGallery() {
  const [asked, setAsked] = useState('')
  const [best, setBest] = useState(true)
  const shown = best ? BEST_OF.map((b) => ({ ...b, data: PICTURE_SAMPLES.find((d) => d.kind === b.kind)! })) : PICTURE_SAMPLES.map((data) => ({ data, where: data.kind, caption: '' }))
  return (
    <>
      <PageHeader title="Picture gallery" subtext="Development only: every picture, its interactions and Show me" icon={Images} back />
      <div className="page">
        <Banner kind="info" title="Made-up samples">Nothing here comes from the API.</Banner>
        <div className="row">
          <Button icon={Presentation} variant={best ? 'primary' : 'secondary'} aria-pressed={best} onClick={() => setBest(true)}>Show me the best of it</Button>
          <Button icon={Images} variant={best ? 'secondary' : 'primary'} aria-pressed={!best} onClick={() => setBest(false)}>Every picture</Button>
        </div>
        <p aria-live="polite">{asked}</p>
        <VisualLinkProvider>
          <ul className="stack">
            {shown.map(({ data, where, caption }) => (
              <li key={data.kind}>
                <p className="muted">{where}{caption && `: ${caption}`}</p>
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
