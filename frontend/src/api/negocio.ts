import { api, qs } from './client'
import type {
  CategoriaGasto,
  Gasto,
  GastoFijoPropuesto,
  GuardarGasto,
  Intelligence,
  IntelligenceMes,
  ListadoGastos,
  RiesgoSocio,
} from './tipos'

export const gastosApi = {
  listar: (f: { desde: string; hasta: string; categoriaId?: number; texto?: string; incluirAnulados?: boolean }) =>
    api.get<ListadoGastos>('/gastos' + qs({ ...f })),
  crear: (g: GuardarGasto) => api.post<Gasto>('/gastos', g),
  editar: (id: number, g: GuardarGasto) => api.put<Gasto>(`/gastos/${id}`, g),
  anular: (id: number, motivo: string) => api.put<Gasto>(`/gastos/${id}/anular`, { motivo }),
  subirComprobante: (id: number, archivo: File) => {
    const fd = new FormData()
    fd.append('archivo', archivo)
    return api.subir<Gasto>(`/gastos/${id}/comprobante`, fd)
  },
  rutaComprobante: (id: number) => `/gastos/${id}/comprobante`,
  fijosPendientes: (anio: number, mes: number) => api.get<GastoFijoPropuesto[]>(`/gastos/fijos/${anio}/${mes}`),
  cargarFijos: (anio: number, mes: number, gastos: { origenId: number; fecha: string; importe: number }[]) =>
    api.post<Gasto[]>(`/gastos/fijos/${anio}/${mes}`, { gastos }),
  categorias: () => api.get<CategoriaGasto[]>('/gastos/categorias'),
  crearCategoria: (nombre: string) => api.post<CategoriaGasto>('/gastos/categorias', { nombre, activa: true }),
  editarCategoria: (id: number, nombre: string, activa: boolean) => api.put<CategoriaGasto>(`/gastos/categorias/${id}`, { nombre, activa }),
}

export const intelligenceApi = {
  obtener: (mes?: string) => api.get<Intelligence>('/intelligence' + qs({ mes })),
  serie: (meses = 12) => api.get<IntelligenceMes[]>('/intelligence/serie' + qs({ meses })),
  riesgo: () => api.get<RiesgoSocio[]>('/riesgo'),
  riesgoSocio: (socioId: number) => api.get<RiesgoSocio>(`/socios/${socioId}/riesgo`),
}
