import type { ButtonHTMLAttributes, InputHTMLAttributes, ReactNode, SelectHTMLAttributes } from 'react'

function idDesdeEtiqueta(etiqueta: string): string {
  return etiqueta
    .normalize('NFD')
    .replace(/[\u0300-\u036f]/g, '')
    .toLowerCase()
    .replace(/[^a-z0-9]+/g, '-')
    .replace(/^-|-$/g, '')
}

type CampoProps = InputHTMLAttributes<HTMLInputElement> & {
  etiqueta: string
  error?: string
}

export function Campo({ etiqueta, error, id, ...entrada }: CampoProps) {
  const idCampo = id ?? idDesdeEtiqueta(etiqueta)

  return (
    <div className="space-y-1">
      <label htmlFor={idCampo} className="block text-sm font-medium text-slate-700">
        {etiqueta}
      </label>
      <input
        id={idCampo}
        aria-invalid={error ? true : undefined}
        aria-describedby={error ? `${idCampo}-error` : undefined}
        className={`w-full rounded-lg border px-3 py-2.5 text-base text-slate-900 outline-none focus:ring-2 ${
          error
            ? 'border-red-400 focus:ring-red-200'
            : 'border-slate-300 focus:border-emerald-500 focus:ring-emerald-200'
        }`}
        {...entrada}
      />
      {error && (
        <p id={`${idCampo}-error`} className="text-sm text-red-600">
          {error}
        </p>
      )}
    </div>
  )
}

type CampoSelectProps = SelectHTMLAttributes<HTMLSelectElement> & {
  etiqueta: string
  error?: string
  ayuda?: string
}

export function CampoSelect({ etiqueta, error, ayuda, id, children, ...seleccion }: CampoSelectProps) {
  const idCampo = id ?? idDesdeEtiqueta(etiqueta)
  const idDescripcion = error ? `${idCampo}-error` : ayuda ? `${idCampo}-ayuda` : undefined

  return (
    <div className="space-y-1">
      <label htmlFor={idCampo} className="block text-sm font-medium text-slate-700">
        {etiqueta}
      </label>
      <select
        id={idCampo}
        aria-invalid={error ? true : undefined}
        aria-describedby={idDescripcion}
        className={`w-full rounded-lg border bg-white px-3 py-2.5 text-base text-slate-900 outline-none focus:ring-2 ${
          error
            ? 'border-red-400 focus:ring-red-200'
            : 'border-slate-300 focus:border-emerald-500 focus:ring-emerald-200'
        }`}
        {...seleccion}
      >
        {children}
      </select>
      {ayuda && !error && (
        <p id={`${idCampo}-ayuda`} className="text-xs text-slate-500">
          {ayuda}
        </p>
      )}
      {error && (
        <p id={`${idCampo}-error`} className="text-sm text-red-600">
          {error}
        </p>
      )}
    </div>
  )
}

type BotonPrimarioProps = ButtonHTMLAttributes<HTMLButtonElement> & {
  cargando?: boolean
}

export function BotonPrimario({ cargando = false, children, disabled, ...boton }: BotonPrimarioProps) {
  return (
    <button
      type="submit"
      disabled={disabled || cargando}
      className="w-full rounded-lg bg-emerald-600 px-4 py-3 text-base font-semibold text-white transition hover:bg-emerald-700 disabled:cursor-not-allowed disabled:opacity-60"
      {...boton}
    >
      {cargando ? 'Un momento…' : children}
    </button>
  )
}

export function Alerta({ tipo, children }: { tipo: 'error' | 'exito'; children: ReactNode }) {
  const estilos =
    tipo === 'error'
      ? 'border-red-200 bg-red-50 text-red-700'
      : 'border-emerald-200 bg-emerald-50 text-emerald-800'

  return (
    <div role={tipo === 'error' ? 'alert' : 'status'} className={`rounded-lg border px-4 py-3 text-sm ${estilos}`}>
      {children}
    </div>
  )
}
