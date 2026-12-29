import { useState } from 'react'
import { useNavigate } from 'react-router-dom'
import { ImportarPedidosPanel } from '../components/ImportarPedidosPanel'
import { FormularioPedido } from '../components/FormularioPedido'
import { fechaHoyIso } from '../pedidos/formato'
import { crearPedido } from '../pedidos/pedidosApi'
import type { DatosPedido, EstadoPedido } from '../pedidos/pedidosApi'
import { useTienda } from '../tienda/useTienda'

export function NuevoPedidoPage() {
  const { tienda } = useTienda()
  const navigate = useNavigate()
  const [pestana, setPestana] = useState<'manual' | 'importar'>('manual')

  if (!tienda) {
    return null
  }

  async function guardar(datos: DatosPedido, estado: EstadoPedido) {
    await crearPedido(datos, estado)
    navigate('/pedidos')
  }

  return (
    <section className="space-y-5">
      <div className="space-y-1">
        <h2 className="text-xl font-semibold text-slate-900">Nuevo pedido</h2>
        <p className="text-sm text-slate-500">Cliente, teléfono, monto y entrega. Lo demás es opcional.</p>
      </div>

      <div role="tablist" aria-label="Tipo de alta" className="grid grid-cols-2 rounded-xl bg-slate-100 p-1">
        <button
          type="button"
          role="tab"
          aria-selected={pestana === 'manual'}
          onClick={() => setPestana('manual')}
          className={`rounded-lg px-3 py-2.5 text-sm font-semibold transition ${
            pestana === 'manual' ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-500 hover:text-slate-800'
          }`}
        >
          Pedido manual
        </button>
        <button
          type="button"
          role="tab"
          aria-selected={pestana === 'importar'}
          onClick={() => setPestana('importar')}
          className={`rounded-lg px-3 py-2.5 text-sm font-semibold transition ${
            pestana === 'importar' ? 'bg-white text-slate-900 shadow-sm' : 'text-slate-500 hover:text-slate-800'
          }`}
        >
          Importar Excel
        </button>
      </div>

      <div className="rounded-2xl bg-white p-5 shadow-sm ring-1 ring-slate-200">
        {pestana === 'manual' ? (
          <FormularioPedido
            valoresIniciales={{ cliente: '', telefono: '', monto: '', fechaEntrega: fechaHoyIso(), notas: '' }}
            moneda={tienda.moneda}
            textoBoton="Guardar pedido"
            conEstado
            onGuardar={guardar}
            onCancelar={() => navigate('/pedidos')}
          />
        ) : (
          <ImportarPedidosPanel onCancelar={() => navigate('/pedidos')} />
        )}
      </div>
    </section>
  )
}
