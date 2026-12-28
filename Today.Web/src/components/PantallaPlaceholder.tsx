type Props = {
  titulo: string
  descripcion: string
}

export function PantallaPlaceholder({ titulo, descripcion }: Props) {
  return (
    <section className="space-y-2">
      <h2 className="text-xl font-semibold text-slate-900">{titulo}</h2>
      <p className="text-sm text-slate-500">{descripcion}</p>
    </section>
  )
}
