import { Route, Routes } from 'react-router-dom'
import { RutaProtegida } from './auth/RutaProtegida'
import { AppLayout } from './components/AppLayout'
import { CobrosPage } from './pages/CobrosPage'
import { HoyPage } from './pages/HoyPage'
import { IniciarSesionPage } from './pages/IniciarSesionPage'
import { NotFoundPage } from './pages/NotFoundPage'
import { NuevoPedidoPage } from './pages/NuevoPedidoPage'
import { OnboardingPage } from './pages/OnboardingPage'
import { PedidoDetallePage } from './pages/PedidoDetallePage'
import { PedidosPage } from './pages/PedidosPage'
import { RecuperarPage } from './pages/RecuperarPage'
import { RegistroPage } from './pages/RegistroPage'
import { RestablecerPage } from './pages/RestablecerPage'

function App() {
  return (
    <Routes>
      <Route path="/login" element={<IniciarSesionPage />} />
      <Route path="/registro" element={<RegistroPage />} />
      <Route path="/recuperar" element={<RecuperarPage />} />
      <Route path="/restablecer" element={<RestablecerPage />} />
      <Route element={<RutaProtegida />}>
        <Route path="/onboarding" element={<OnboardingPage />} />
        <Route element={<AppLayout />}>
          <Route index element={<HoyPage />} />
          <Route path="/pedidos" element={<PedidosPage />} />
          <Route path="/pedidos/nuevo" element={<NuevoPedidoPage />} />
          <Route path="/pedidos/:id" element={<PedidoDetallePage />} />
          <Route path="/cobros" element={<CobrosPage />} />
        </Route>
      </Route>
      <Route path="*" element={<NotFoundPage />} />
    </Routes>
  )
}

export default App
