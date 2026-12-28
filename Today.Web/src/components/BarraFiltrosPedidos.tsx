import { ESTADOS_PEDIDO } from '../pedidos/pedidosApi'
import { Campo } from './formulario'

export type OpcionEstado = 'Todos' | (typeof ESTADOS_PEDIDO)[number]

const OPCIONES_ESTADO: OpcionEstado[] = ['Todos', ...ESTADOS_PEDIDO]

type Props = {
  busqueda: string
  onBusqueda: (texto: string) => void
  estado: OpcionEstado
  onEstado: (estado: OpcionEstado) => void
  desde: string
  hasta: string
  onDesde: (fecha: string) => void
  onHasta: (fecha: string) => void
  onLimpiarFechas: () => void
}

export function BarraFiltrosPedidos({
  busqueda,
  onBusqueda,
  estado,
  onEstado,
  desde,
  hasta,
  onDesde,
  onHasta,
  onLimpiarFechas,
}: Props) {
  return (
    <div className="space-y-4">
      <Campo
        etiqueta="Buscar cliente o teléfono"
        type="search"
        autoComplete="off"
        maxLength={100}
        placeholder="Ej.: María o 555 1234"
        value={busqueda}
        onChange={(e) => onBusqueda(e.target.value)}
      />

      <div role="group" aria-label="Filtrar por estado" className="flex gap-2 overflow-x-auto pb-1">
        {OPCIONES_ESTADO.map((opcion) => {
          const activo = opcion === estado

          return (
            <button
              key={opcion}
              type="button"
              aria-pressed={activo}
              onClick={() => onEstado(opcion)}
              className={`shrink-0 rounded-full px-4 py-2 text-sm font-medium ring-1 transition ${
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

      <div className="grid gap-3 sm:grid-cols-2">
        <Campo
          etiqueta="Entrega desde"
          type="date"
          value={desde}
          max={hasta || undefined}
          onChange={(e) => onDesde(e.target.value)}
        />
        <Campo
          etiqueta="Entrega hasta"
          type="date"
          value={hasta}
          min={desde || undefined}
          onChange={(e) => onHasta(e.target.value)}
        />
      </div>

      {(desde || hasta) && (
        <button
          type="button"
          onClick={onLimpiarFechas}
          className="text-sm font-medium text-emerald-700 hover:text-emerald-800"
        >
          Quitar rango de fechas
        </button>
      )}
    </div>
  )
}
