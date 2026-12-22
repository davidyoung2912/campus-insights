import { useNavigate } from 'react-router'
import { previewPersonas } from '../../domain/constituentApps/preview/personas'
import { CircleUser } from '../ui/icons'
import { choosePersona, previewKey } from './personaChoice'

/** The "more personas" list on a sign-in page: personas with no account yet, opened with one tap as a preview. */
export function PreviewPersonas({ app }: { app: string }) {
  const navigate = useNavigate()
  const personas = previewPersonas(app)
  if (personas.length === 0) return null
  const enter = (code: string) => { choosePersona(previewKey(app), code); void navigate(`/${app}/preview`) }
  return (
    <section className="signin__divided" aria-labelledby="preview-personas-h">
      <h2 id="preview-personas-h">More Personas (Preview)</h2>
      <p>No account or password. Each opens its own menu of planned pages on this device.</p>
      <ul className="demo-accounts">
        {personas.map((p) => (
          <li key={p.code}>
            <button type="button" onClick={() => enter(p.code)}>
              <CircleUser aria-hidden="true" focusable="false" className="btn__icon" />
              <span className="demo-accounts__name">{p.name}</span>
              <span className="demo-accounts__role">{p.story}</span>
            </button>
          </li>
        ))}
      </ul>
    </section>
  )
}
