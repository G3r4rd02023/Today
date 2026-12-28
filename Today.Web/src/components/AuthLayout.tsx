import type { ReactNode } from 'react'

type Props = {
  titulo: string
  descripcion?: string
  children: ReactNode
  pie?: ReactNode
}

export function AuthLayout({ titulo, descripcion, children, pie }: Props) {
  return (
    <div className="flex min-h-svh items-center justify-center bg-slate-50 px-4 py-10">
      <div className="w-full max-w-sm space-y-6">
        <div className="space-y-1 text-center">
          <p className="text-sm font-semibold uppercase tracking-wide text-emerald-600">Today</p>
          <h1 className="text-2xl font-semibold text-slate-900">{titulo}</h1>
          {descripcion && <p className="text-sm text-slate-500">{descripcion}</p>}
        </div>

        <div className="space-y-5 rounded-2xl bg-white p-6 shadow-sm ring-1 ring-slate-200">{children}</div>

        {pie && <div className="text-center text-sm text-slate-500">{pie}</div>}
      </div>
    </div>
  )
}
