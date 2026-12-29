import { useEffect, useState } from 'react'
import { Link } from 'react-router-dom'
import { Alerta } from '../components/formulario'
import { FilaCobroPendiente } from '../components/FilaCobroPendiente'
import { mensajeDeError } from '../lib/api'
import { formatearMonto } from '../pedidos/formato'
import { cambiarEstadoPedido } from '../pedidos/pedidosApi'
import { listarCobrosPendientes, obtenerResumenCobros } from '../cobros/cobrosApi'
import type { CobrosPendientes, OrdenCobros, ResumenCobros } from '../cobros/cobrosApi'
import { useTienda } from '../tienda/useTienda'

export function CobrosPage() {
  const { tienda } = useTienda()
  const [orden, setOrden] = useState<OrdenCobros>('antiguedad')
  const [lista, setLista] = useState<CobrosPendientes | null>(null)
  const [resumen, setResumen] = useState<ResumenCobros | null>(null)
  const [error, setError] = useState<string | null>(null)
  const [cargando, setCargando] = useState(true)
  const [guardandoId, setGuardandoId] = useState<string | null>(null)

  useEffect(() => {
    let vigente = true

    Promise.all([listarCobrosPendientes(orden), obtenerResumenCobros()])
      .then(([pendientes, resumenCobros]) => {
        if (vigente) {
          setLista(pendientes)
          setResumen(resumenCobros)
          setError(null)
        }
      })
      .catch((err: unknown) => {
        if (vigente) {
          setError(mensajeDeError(err))
        }
      })
      .finally(() => {
        if (vigente) {
          setCargando(false)
        }
      })

    return () => {
      vigente = false
    }
  }, [orden])

  if (!tienda) {
    return null
  }

  async function marcarPagado(id: string) {
    if (guardandoId !== null) {
      return
    }

    const pedido = lista?.pedidos.find((item) => item.id === id)
    if (!pedido) {
      return
    }

    setGuardandoId(id)
    setError(null)

    try {
      const actualizado = await cambiarEstadoPedido(id, 'Pagado')
      setLista((previa) =>
        previa
          ? { ...previa, pedidos: previa.pedidos.filter((item) => item.id !== actualizado.id) }
          : previa,
      )
      setResumen((previo) =>
        previo
          ? {
              total: previo.total - pedido.monto,
              cantidad: Math.max(0, previo.cantidad - 1),
            }
          : previo,
      )
    } catch (err: unknown) {
      setError(mensajeDeError(err))
    } finally {
      setGuardandoId(null)
    }
  }

  const pedidos = lista?.pedidos ?? []

  return (
    <section className="mx-auto max-w-2xl space-y-6">
      <div className="flex items-end justify-between gap-4">
        <div>
          <h2 className="text-2xl font-semibold tracking-tight text-slate-950">Pendientes de cobro</h2>
          <p className="mt-1 text-sm text-slate-500">Consulta lo que te deben y decide a quién cobrar primero.</p>
        </div>
        <Link
          to="/pedidos/nuevo"
          className="shrink-0 rounded-xl bg-emerald-600 px-4 py-2.5 text-sm font-semibold text-white shadow-sm transition hover:bg-emerald-700 focus:outline-none focus:ring-2 focus:ring-emerald-300 focus:ring-offset-2"
        >
          Nuevo pedido
        </Link>
      </div>

      {error && <Alerta tipo="error">{error}</Alerta>}

      <article className="rounded-2xl bg-amber-50 p-5 ring-1 ring-amber-200 sm:p-6">
        <p className="text-sm font-medium text-amber-800">Total que te deben</p>
        {cargando ? (
          <div className="mt-3 h-10 w-32 animate-pulse rounded-lg bg-amber-100" aria-label="Cargando" />
        ) : (
          <p className="mt-1 text-4xl font-semibold tracking-tight tabular-nums text-amber-950">
            {formatearMonto(resumen?.total ?? 0, tienda.moneda)}
          </p>
        )}
        <p className="mt-2 text-sm text-amber-800">
          {resumen?.cantidad === 1 ? '1 pedido pendiente' : `${resumen?.cantidad ?? 0} pedidos pendientes`}
        </p>
      </article>

      <div className="flex items-center justify-between gap-3">
        <h3 className="text-lg font-semibold text-slate-900">Pedidos pendientes</h3>
        <label className="flex items-center gap-2 text-sm text-slate-500">
          <span className="sr-only">Ordenar por</span>
          <select
            value={orden}
            onChange={(event) => {
              setCargando(true)
              setOrden(event.target.value as OrdenCobros)
            }}
            className="rounded-xl border-slate-300 bg-white py-2 pl-3 pr-8 text-sm font-medium text-slate-700 shadow-sm outline-none focus:border-emerald-500 focus:ring-2 focus:ring-emerald-200"
          >
            <option value="antiguedad">Más antiguos</option>
            <option value="entrega">Entrega más próxima</option>
          </select>
        </label>
      </div>

      {cargando && (
        <ul className="space-y-3" aria-label="Cargando pendientes">
          {[1, 2, 3].map((item) => (
            <li key={item} className="h-32 animate-pulse rounded-2xl bg-slate-200" />
          ))}
        </ul>
      )}

      {!cargando && pedidos.length === 0 && (
        <div className="rounded-2xl bg-white p-6 text-center ring-1 ring-slate-200">
          <p className="font-medium text-slate-900">No tienes cobros pendientes.</p>
          <p className="mt-1 text-sm text-slate-500">Cuando registres un pedido pendiente, aparecerá aquí.</p>
        </div>
      )}

      {!cargando && pedidos.length > 0 && (
        <ul className="space-y-3">
          {pedidos.map((pedido) => (
            <FilaCobroPendiente
              key={pedido.id}
              pedido={pedido}
              moneda={tienda.moneda}
              nombreTienda={tienda.nombre}
              guardando={guardandoId === pedido.id}
              onMarcarPagado={() => marcarPagado(pedido.id)}
            />
          ))}
        </ul>
      )}
    </section>
  )
}
