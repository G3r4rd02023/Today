import { Link } from 'react-router-dom'
import { formatearFecha, formatearMonto } from '../pedidos/formato'
import type { EstadoPedido, Pedido } from '../pedidos/pedidosApi'
import { SelectorEstadoPedido } from './SelectorEstadoPedido'

type Props = {
  pedido: Pedido
  moneda: string
  guardando: boolean
  onCambiarEstado: (estado: EstadoPedido) => void
}

export function FilaPedido({ pedido, moneda, guardando, onCambiarEstado }: Props) {
  return (
    <li className="space-y-3 rounded-xl bg-white p-4 shadow-sm ring-1 ring-slate-200">
      <div className="flex items-start justify-between gap-3">
        <div className="min-w-0">
          <Link
            to={`/pedidos/${pedido.id}`}
            className="block truncate font-semibold text-slate-900 hover:text-emerald-700"
          >
            {pedido.cliente}
          </Link>
          <p className="text-sm text-slate-500">+{pedido.telefono}</p>
        </div>
        <p className="shrink-0 font-semibold text-slate-900">{formatearMonto(pedido.monto, moneda)}</p>
      </div>

      <div className="flex flex-wrap items-center gap-x-3 text-sm text-slate-500">
        <span>Entrega {formatearFecha(pedido.fechaEntrega)}</span>
        {pedido.notas && <span className="min-w-0 truncate">· {pedido.notas}</span>}
      </div>

      <SelectorEstadoPedido
        estado={pedido.estado}
        etiqueta={`Estado de ${pedido.cliente}`}
        disabled={guardando}
        onCambiar={onCambiarEstado}
      />
    </li>
  )
}
