import { useNavigate } from 'react-router-dom'
import { FormularioPedido } from '../components/FormularioPedido'
import { fechaHoyIso } from '../pedidos/formato'
import { crearPedido } from '../pedidos/pedidosApi'
import type { DatosPedido, EstadoPedido } from '../pedidos/pedidosApi'
import { useTienda } from '../tienda/useTienda'

export function NuevoPedidoPage() {
  const { tienda } = useTienda()
  const navigate = useNavigate()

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

      <div className="rounded-2xl bg-white p-5 shadow-sm ring-1 ring-slate-200">
        <FormularioPedido
          valoresIniciales={{ cliente: '', telefono: '', monto: '', fechaEntrega: fechaHoyIso(), notas: '' }}
          moneda={tienda.moneda}
          textoBoton="Guardar pedido"
          conEstado
          onGuardar={guardar}
          onCancelar={() => navigate('/pedidos')}
        />
      </div>
    </section>
  )
}
