import { NavLink, Outlet, useNavigate } from 'react-router-dom'
import { useAuth } from '../auth/useAuth'
import { useTienda } from '../tienda/useTienda'

const navItems = [
  { to: '/', label: 'Hoy', end: true },
  { to: '/pedidos', label: 'Pedidos', end: false },
  { to: '/cobros', label: 'Cobros', end: false },
  { to: '/configuracion', label: 'Configuración', end: false },
]

export function AppLayout() {
  const { sesion, cerrar } = useAuth()
  const { tienda } = useTienda()
  const navigate = useNavigate()

  function salir() {
    cerrar()
    navigate('/login', { replace: true })
  }

  return (
    <div className="mx-auto flex min-h-svh max-w-5xl flex-col bg-white shadow-sm md:border-x md:border-slate-200">
      <header className="sticky top-0 z-10 flex items-center justify-between gap-3 border-b border-slate-200 bg-white px-4 py-3">
        <div className="min-w-0">
          <h1 className="text-lg font-semibold text-slate-900">Today</h1>
          {tienda && <p className="truncate text-xs text-slate-500">{tienda.nombre}</p>}
        </div>

        <div className="flex shrink-0 items-center gap-3">
          <span className="hidden text-sm text-slate-500 sm:inline">{sesion?.nombre}</span>
          <button
            type="button"
            onClick={salir}
            className="rounded-lg px-3 py-1.5 text-sm font-medium text-slate-600 hover:bg-slate-100 hover:text-slate-900"
          >
            Salir
          </button>
        </div>
      </header>

      <main className="flex-1 p-4 pb-24 md:pb-6">
        <Outlet />
      </main>

      <nav className="fixed inset-x-0 bottom-0 z-10 border-t border-slate-200 bg-white md:static md:border-t-0">
        <ul className="mx-auto flex max-w-5xl justify-around">
          {navItems.map((item) => (
            <li key={item.to} className="flex-1">
              <NavLink
                to={item.to}
                end={item.end}
                className={({ isActive }) =>
                  `block py-3 text-center text-xs font-medium sm:text-sm ${
                    isActive ? 'text-emerald-600' : 'text-slate-500 hover:text-slate-800'
                  }`
                }
              >
                {item.label}
              </NavLink>
            </li>
          ))}
        </ul>
      </nav>
    </div>
  )
}
