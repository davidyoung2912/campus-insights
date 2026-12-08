import { NotesPanel } from '../../../shared/notes/ui/NotesPanel'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import type { ToolViewProps } from './toolViews'

export default function NotesTool({ context }: ToolViewProps) {
  const { filters } = useWorkspace()
  const propertyId = context.propertyId
  if (!propertyId) return null
  const name = filters?.properties.find((p) => p.propertyId === propertyId)?.propertyName
  // Keyed by property: a half-written note must never follow the person to another property.
  return <NotesPanel key={propertyId} anchor={{ propertyId }} heading={name ? `Notes on ${name}` : 'Notes on this property'} level={4} />
}
