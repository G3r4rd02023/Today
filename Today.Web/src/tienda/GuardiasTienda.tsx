import { Navigate, Outlet } from 'react-router-dom'
import { useTienda } from './useTienda'

function CargandoTienda() {
  return (
    <div role="status" className="flex min-h-svh items-center justify-center bg-slate-50 text-sm text-slate-500">
      Cargando tu tienda…
    </div>
  )
}

function ErrorTienda({ mensaje, onReintentar }: { mensaje: string; onReintentar: () => void }) {
  return (
    <div className="flex min-h-svh flex-col items-center justify-center gap-3 bg-slate-50 px-4 text-center">
      <p role="alert" className="text-sm text-red-600">
        {mensaje}
      </p>
      <button
        type="button"
        onClick={onReintentar}
        className="rounded-lg bg-emerald-600 px-4 py-2 text-sm font-semibold text-white hover:bg-emerald-700"
      >
        Reintentar
      </button>
    </div>
  )
}

function GuardiaTienda({ requiereTienda }: { requiereTienda: boolean }) {
  const { tienda, cargando, error, recargar } = useTienda()

  if (cargando) {
    return <CargandoTienda />
  }

  if (error) {
    return <ErrorTienda mensaje={error} onReintentar={recargar} />
  }

  if (requiereTienda && !tienda) {
    return <Navigate to="/onboarding" replace />
  }

  if (!requiereTienda && tienda) {
    return <Navigate to="/" replace />
  }

  return <Outlet />
}

export function RutaConTienda() {
  return <GuardiaTienda requiereTienda />
}

export function RutaSinTienda() {
  return <GuardiaTienda requiereTienda={false} />
}
