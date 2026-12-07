import { useState } from 'react'
import type { ToolMemory } from '../../../shared/tools/toolMemory'

/** Component state that is also written to the drawer's memory, so closing the drawer or changing page keeps what was typed. */
export function useToolState<T extends object>(memory: ToolMemory, key: string, initial: T): [T, (patch: Partial<T>) => void] {
  const [state, setState] = useState<T>(() => memory.get(key, initial))
  const update = (patch: Partial<T>) => setState((last) => {
    const next = { ...last, ...patch }
    memory.set(key, next)
    return next
  })
  return [state, update]
}
