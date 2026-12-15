/** Una fila del formulario de un plan: la actividad y su parte del precio. */
export interface ParteEdit {
  actividadId: number | ''
  importe: string
}

export const sumaPartes = (partes: ParteEdit[]) => Math.round(partes.reduce((t, p) => t + (Number(p.importe) || 0), 0) * 100) / 100
