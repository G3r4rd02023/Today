import { Link } from 'react-router-dom'
import { formatearFecha, formatearMonto } from '../pedidos/formato'
import type { EstadoPedido, Pedido } from '../pedidos/pedidosApi'

type Props = {
  pedido: Pedido
  moneda: string
  guardando: boolean
  onEntregar: () => void
}

const ESTILOS_ESTADO: Record<EstadoPedido, string> = {
  Pendiente: 'bg-amber-50 text-amber-800 ring-amber-200',
  Pagado: 'bg-emerald-50 text-emerald-800 ring-emerald-200',
  Entregado: 'bg-slate-100 text-slate-600 ring-slate-200',
}

const ETIQUETAS_ESTADO: Record<EstadoPedido, string> = {
  Pendiente: 'Pendiente de cobro',
  Pagado: 'Pagado',
  Entregado: 'Entregado',
}

export function FilaEntregaHoy({ pedido, moneda, guardando, onEntregar }: Props) {
  const entregado = pedido.estado === 'Entregado'

  return (
    <li
      className={`rounded-2xl bg-white p-4 ring-1 ring-slate-200 transition ${
        entregado ? 'opacity-65' : 'shadow-sm'
      }`}
    >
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
        <div className="flex items-center gap-2">
          <span className="text-sm text-slate-500">{formatearFecha(pedido.fechaEntrega)}</span>
          <span className={`rounded-full px-2.5 py-1 text-xs font-semibold ring-1 ${ESTILOS_ESTADO[pedido.estado]}`}>
            {ETIQUETAS_ESTADO[pedido.estado]}
          </span>
        </div>
        {!entregado && (
          <button
            type="button"
            disabled={guardando}
            onClick={onEntregar}
            className="min-h-11 rounded-xl bg-slate-900 px-4 py-2 text-sm font-semibold text-white transition hover:bg-slate-700 focus:outline-none focus:ring-2 focus:ring-emerald-300 focus:ring-offset-2 disabled:cursor-wait disabled:opacity-60"
          >
            {guardando ? 'Guardando…' : 'Entregado'}
          </button>
        )}
      </div>
    </li>
  )
}
