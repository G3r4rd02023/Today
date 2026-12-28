import { ESTADOS_PEDIDO } from '../pedidos/pedidosApi'
import type { EstadoPedido } from '../pedidos/pedidosApi'

type Props = {
  estado: EstadoPedido
  etiqueta: string
  disabled?: boolean
  onCambiar: (estado: EstadoPedido) => void
}

export function SelectorEstadoPedido({ estado, etiqueta, disabled = false, onCambiar }: Props) {
  return (
    <div role="group" aria-label={etiqueta} className="grid grid-cols-3 gap-2">
      {ESTADOS_PEDIDO.map((opcion) => {
        const activo = opcion === estado

        return (
          <button
            key={opcion}
            type="button"
            aria-pressed={activo}
            disabled={disabled}
            onClick={() => onCambiar(opcion)}
            className={`min-h-11 rounded-lg px-2 text-sm font-medium ring-1 transition disabled:cursor-wait disabled:opacity-60 ${
              activo
                ? 'bg-emerald-600 text-white ring-emerald-600'
                : 'bg-white text-slate-600 ring-slate-300 hover:bg-slate-50'
            }`}
          >
            {opcion}
          </button>
        )
      })}
    </div>
  )
}
