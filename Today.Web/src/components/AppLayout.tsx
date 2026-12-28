import { NavLink, Outlet } from 'react-router-dom'

const navItems = [
  { to: '/', label: 'Hoy', end: true },
  { to: '/pedidos', label: 'Pedidos', end: false },
  { to: '/cobros', label: 'Cobros', end: false },
]

export function AppLayout() {
  return (
    <div className="mx-auto flex min-h-svh max-w-5xl flex-col bg-white shadow-sm md:border-x md:border-slate-200">
      <header className="sticky top-0 z-10 border-b border-slate-200 bg-white px-4 py-3">
        <h1 className="text-lg font-semibold text-slate-900">Today</h1>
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
                  `block py-3 text-center text-sm font-medium ${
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
