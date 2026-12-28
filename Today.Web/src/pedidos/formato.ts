export function formatearMonto(monto: number, moneda: string): string {
  const cantidad = new Intl.NumberFormat('es-MX', {
    minimumFractionDigits: 2,
    maximumFractionDigits: 2,
  }).format(monto)

  return `${moneda} ${cantidad}`
}

// La fecha de entrega llega como AAAA-MM-DD (sin hora): se arma en local para no desplazarla por zona horaria.
export function formatearFecha(fechaIso: string): string {
  const [anio, mes, dia] = fechaIso.split('-').map(Number)

  return new Date(anio, mes - 1, dia).toLocaleDateString('es-MX', {
    weekday: 'short',
    day: 'numeric',
    month: 'short',
  })
}

export function formatearFechaHora(fechaIso: string): string {
  return new Date(fechaIso).toLocaleString('es-MX', {
    day: 'numeric',
    month: 'short',
    year: 'numeric',
    hour: '2-digit',
    minute: '2-digit',
  })
}

// Fecha local de hoy (o de dentro de algunos días) como AAAA-MM-DD.
export function fechaHoyIso(desplazamientoDias = 0): string {
  const fecha = new Date()
  fecha.setDate(fecha.getDate() + desplazamientoDias)

  const anio = fecha.getFullYear()
  const mes = String(fecha.getMonth() + 1).padStart(2, '0')
  const dia = String(fecha.getDate()).padStart(2, '0')

  return `${anio}-${mes}-${dia}`
}
