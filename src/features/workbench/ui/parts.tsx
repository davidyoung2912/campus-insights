import type { ReactNode } from 'react'

export function Section({ title, count, children }: { title: string; count?: number; children: ReactNode }) {
  return (
    <section className="wb-section">
      <h3 className="wb-section__title">{title}{count !== undefined && <span className="wb-count">{count}</span>}</h3>
      {children}
    </section>
  )
}
