import { Link } from 'react-router-dom'
import { useState } from 'react'
import { construirMensajeCobro } from '../cobros/mensajeCobro'
import { DialogoMensajeCobro } from './DialogoMensajeCobro'
import { formatearFecha, formatearMonto } from '../pedidos/formato'
import type { Pedido } from '../pedidos/pedidosApi'

type Props = {
  pedido: Pedido
  moneda: string
  nombreTienda: string
  guardando: boolean
  onMarcarPagado: () => void
}

export function FilaCobroPendiente({ pedido, moneda, nombreTienda, guardando, onMarcarPagado }: Props) {
  const [dialogoAbierto, setDialogoAbierto] = useState(false)
  const mensajeInicial = construirMensajeCobro(pedido, nombreTienda, moneda)

  return (
    <>
      <li className="rounded-2xl bg-white p-4 shadow-sm ring-1 ring-slate-200">
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <Link
            to={`/pedidos/${pedido.id}`}
            className="block truncate font-semibold text-slate-900 underline-offset-2 hover:text-emerald-700 hover:underline focus:outline-none focus:ring-2 focus:ring-emerald-300"
          >
            {pedido.cliente}
          </Link>
          <p className="mt-1 text-sm text-slate-500">+{pedido.telefono}</p>
        </div>
        <p className="shrink-0 font-semibold tabular-nums text-slate-900">
          {formatearMonto(pedido.monto, moneda)}
        </p>
      </div>

      <div className="mt-3 flex flex-wrap items-center justify-between gap-3">
        <div>
          <p className="text-sm text-slate-500">Entrega {formatearFecha(pedido.fechaEntrega)}</p>
          <p className="mt-1 text-xs font-medium text-amber-700">Pendiente de cobro</p>
        </div>
        <div className="flex flex-wrap justify-end gap-2">
          <Link
            to={`/pedidos/${pedido.id}`}
            className="min-h-11 rounded-xl px-4 py-2 text-sm font-semibold text-slate-700 ring-1 ring-slate-300 transition hover:bg-slate-50 focus:outline-none focus:ring-2 focus:ring-emerald-300"
          >
            Ver pedido
          </Link>
          <button
            type="button"
            onClick={() => setDialogoAbierto(true)}
            disabled={guardando}
            className="min-h-11 rounded-xl bg-emerald-600 px-4 py-2 text-sm font-semibold text-white transition hover:bg-emerald-700 focus:outline-none focus:ring-2 focus:ring-emerald-300 focus:ring-offset-2"
          >
            Cobrar por WhatsApp
          </button>
          <button
            type="button"
            onClick={onMarcarPagado}
            disabled={guardando}
            className="min-h-11 rounded-xl bg-slate-900 px-4 py-2 text-sm font-semibold text-white transition hover:bg-slate-700 focus:outline-none focus:ring-2 focus:ring-emerald-300 focus:ring-offset-2 disabled:cursor-wait disabled:opacity-60"
          >
            {guardando ? 'Guardando…' : 'Marcar pagado'}
          </button>
        </div>
      </div>
      </li>
      <DialogoMensajeCobro
        key={dialogoAbierto ? 'abierto' : 'cerrado'}
        pedido={pedido}
        mensajeInicial={mensajeInicial}
        abierto={dialogoAbierto}
        onCerrar={() => setDialogoAbierto(false)}
      />
    </>
  )
}
