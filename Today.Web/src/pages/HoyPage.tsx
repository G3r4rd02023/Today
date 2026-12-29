import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { FilaEntregaHoy } from '../components/FilaEntregaHoy'
import { Alerta } from '../components/formulario'
import { mensajeDeError } from '../lib/api'
import { obtenerResumenHoy } from '../panel/hoyApi'
import type { ResumenHoy } from '../panel/hoyApi'
import { cambiarEstadoPedido } from '../pedidos/pedidosApi'
import { useTienda } from '../tienda/useTienda'
import { obtenerResumenCobros } from '../cobros/cobrosApi'
import type { ResumenCobros } from '../cobros/cobrosApi'
import { formatearMonto } from '../pedidos/formato'

export function HoyPage() {
  const { tienda } = useTienda()
  const [resumen, setResumen] = useState<ResumenHoy | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [guardandoId, setGuardandoId] = useState<string | null>(null)
  const [cobros, setCobros] = useState<ResumenCobros | null>(null)

  useEffect(() => {
    let vigente = true

    Promise.all([obtenerResumenHoy(), obtenerResumenCobros()])
      .then(([resultado, resumenCobros]) => {
        if (vigente) {
          setResumen(resultado)
          setCobros(resumenCobros)
          setError(null)
        }
      })
      .catch((err: unknown) => {
        if (vigente) {
          setError(mensajeDeError(err))
        }
      })

    return () => {
      vigente = false
    }
  }, [])

  if (!tienda) {
    return null
  }

  async function marcarEntregado(id: string) {
    if (guardandoId !== null) {
      return
    }

    setGuardandoId(id)
    setError(null)

    try {
      const actualizado = await cambiarEstadoPedido(id, 'Entregado')
      setResumen((previo) =>
        previo
          ? {
              ...previo,
              entregasHoy: {
                ...previo.entregasHoy,
                pedidos: previo.entregasHoy.pedidos.map((pedido) =>
                  pedido.id === actualizado.id ? actualizado : pedido,
                ),
              },
            }
          : previo,
      )
    } catch (err: unknown) {
      setError(mensajeDeError(err))
    } finally {
      setGuardandoId(null)
    }
  }

  const pedidos = resumen?.entregasHoy.pedidos ?? []
  const cargando = resumen === null && error === null

  return (
    <section className="mx-auto max-w-2xl space-y-6">
      <div className="flex items-end justify-between gap-4">
        <div>
          <h2 className="text-2xl font-semibold tracking-tight text-slate-950">Hoy</h2>
          <p className="mt-1 text-sm text-slate-500">Lo que tienes que entregar, de un vistazo.</p>
        </div>
        <Link
          to="/pedidos/nuevo"
          className="shrink-0 rounded-xl bg-emerald-600 px-4 py-2.5 text-sm font-semibold text-white shadow-sm transition hover:bg-emerald-700 focus:outline-none focus:ring-2 focus:ring-emerald-300 focus:ring-offset-2"
        >
          Nuevo pedido
        </Link>
      </div>

      {error && <Alerta tipo="error">{error}</Alerta>}

      <div className="grid gap-3 sm:grid-cols-2">
        <article className="rounded-2xl bg-emerald-700 p-5 text-white shadow-sm sm:p-6">
          <p className="text-sm font-medium text-emerald-100">Entregas de hoy</p>
          {cargando ? (
            <div className="mt-3 h-12 w-20 animate-pulse rounded-lg bg-emerald-600" aria-label="Cargando" />
          ) : (
            <p className="mt-1 text-5xl font-semibold tracking-tight tabular-nums">
              {resumen?.entregasHoy.total ?? 0}
            </p>
          )}
          <p className="mt-2 text-sm text-emerald-100">
            {resumen?.entregasHoy.total === 1 ? 'pedido programado para hoy' : 'pedidos programados para hoy'}
          </p>
        </article>

        <Link
          to="/cobros"
          className="rounded-2xl bg-white p-5 shadow-sm ring-1 ring-slate-200 transition hover:ring-emerald-300 focus:outline-none focus:ring-2 focus:ring-emerald-300 sm:p-6"
        >
          <p className="text-sm font-medium text-slate-500">Total que te deben</p>
          {cargando ? (
            <div className="mt-3 h-12 w-32 animate-pulse rounded-lg bg-slate-200" aria-label="Cargando" />
          ) : (
            <p className="mt-1 text-4xl font-semibold tracking-tight tabular-nums text-slate-950">
              {formatearMonto(cobros?.total ?? 0, tienda.moneda)}
            </p>
          )}
          <p className="mt-2 text-sm text-slate-500">
            {cobros?.cantidad === 1 ? '1 pedido pendiente' : `${cobros?.cantidad ?? 0} pedidos pendientes`}
          </p>
        </Link>
      </div>

      <div className="space-y-3">
        <div className="flex items-baseline justify-between gap-3">
          <h3 className="text-lg font-semibold text-slate-900">Lista del día</h3>
          {resumen && <span className="text-sm text-slate-500">{resumen.entregasHoy.total} en total</span>}
        </div>

        {cargando && (
          <ul className="space-y-3" aria-label="Cargando entregas">
            {[1, 2, 3].map((item) => (
              <li key={item} className="h-28 animate-pulse rounded-2xl bg-slate-200" />
            ))}
          </ul>
        )}

        {!cargando && pedidos.length === 0 && (
          <div className="rounded-2xl bg-white p-6 text-center ring-1 ring-slate-200">
            <p className="font-medium text-slate-900">No tienes entregas para hoy.</p>
            <p className="mt-1 text-sm text-slate-500">Registra un pedido y elige la fecha de entrega.</p>
            <Link
              to="/pedidos/nuevo"
              className="mt-4 inline-flex rounded-xl px-4 py-2.5 text-sm font-semibold text-emerald-700 ring-1 ring-emerald-200 transition hover:bg-emerald-50 focus:outline-none focus:ring-2 focus:ring-emerald-300"
            >
              Crear pedido
            </Link>
          </div>
        )}

        {pedidos.length > 0 && (
          <ul className="space-y-3">
            {pedidos.map((pedido) => (
              <FilaEntregaHoy
                key={pedido.id}
                pedido={pedido}
                moneda={tienda.moneda}
                guardando={guardandoId === pedido.id}
                onEntregar={() => marcarEntregado(pedido.id)}
              />
            ))}
          </ul>
        )}
      </div>
    </section>
  )
}
