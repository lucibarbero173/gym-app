import { AdentroAhoraTile } from './AdentroAhoraTile'
import { AptosPendientes } from './AptosPendientes'
import { AlertTriangle, CalendarClock, CircleDollarSign, Hourglass, PauseCircle, Users, Wallet } from 'lucide-react'
import { resumenApi } from '../../api/resumen'
import type { EvolucionMes } from '../../api/tipos'
import { lazy, Suspense } from 'react'
import { useAuth } from '../../auth/useAuth'
import { Alerta, Cargando, PageHeader, StatTile, Tarjeta } from '../../components/ui'
import { pesos } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'

// Recharts es pesado: se carga solo al abrir el dashboard (los socios desde el celular no lo descargan).
const GraficoBarras = lazy(() => import('../../components/Graficos').then((m) => ({ default: m.GraficoBarras })))
const GraficoLinea = lazy(() => import('../../components/Graficos').then((m) => ({ default: m.GraficoLinea })))

const nombreMes = (mes: string) => {
  const [a, m] = mes.split('-').map(Number)
  const t = new Date(a, m - 1, 1).toLocaleDateString('es-AR', { month: 'short' }).replace('.', '')
  return t.charAt(0).toUpperCase() + t.slice(1)
}

function variacion(serie: EvolucionMes[] | null, campo: 'cobrado' | 'sociosNuevos'): string | undefined {
  if (!serie || serie.length < 2) return undefined
  const actual = serie[serie.length - 1][campo]
  const anterior = serie[serie.length - 2][campo]
  if (anterior === 0) return actual > 0 ? 'Primer mes con movimiento' : undefined
  const pct = Math.round(((actual - anterior) / anterior) * 100)
  return `${pct >= 0 ? '+' : ''}${pct}% vs mes anterior`
}

export function AdminInicio() {
  const { usuario } = useAuth()
  const resumen = useCarga(() => resumenApi.obtener(), [])
  const evolucion = useCarga(() => resumenApi.evolucion(6), [])
  const r = resumen.datos
  const serie = evolucion.datos

  return (
    <>
      <PageHeader titulo="Dashboard" subtitulo={`Bienvenido${usuario ? `, ${usuario.email}` : ''}. Este es el estado del gimnasio hoy.`} />
      <Alerta>{resumen.error ?? evolucion.error}</Alerta>
      {resumen.cargando && !r && <Cargando />}
      {r && (
        <div className="grilla-stats">
          <AdentroAhoraTile />
          <StatTile titulo="Socios activos" valor={r.sociosActivos} icono={Users} to="/admin/socios?estado=Activo"
            detalle={serie ? `${serie[serie.length - 1].sociosNuevos} altas este mes` : undefined} />
          <StatTile titulo="Cobrado este mes" valor={pesos(r.cobradoMes)} icono={Wallet} to="/admin/pagos" detalle={variacion(serie, 'cobrado')} />
          <StatTile titulo="Cuotas vencidas" valor={r.cuotasVencidas} icono={AlertTriangle} to="/admin/cuotas?f=Vencidas"
            tono={r.cuotasVencidas ? 'error' : undefined} detalle="Sin renovar" />
          <StatTile titulo="Por vencer" valor={r.cuotasPorVencer} icono={CalendarClock} to="/admin/cuotas?f=PorVencer"
            tono={r.cuotasPorVencer ? 'aviso' : undefined} detalle="Próximos 7 días" />
          <StatTile titulo="Socios con deuda" valor={r.sociosConDeuda} icono={CircleDollarSign} to="/admin/cuotas?f=ConDeuda"
            tono={r.sociosConDeuda ? 'aviso' : undefined} detalle="Saldo pendiente" />
          <StatTile titulo="Pagos a confirmar" valor={r.pagosPendientes} icono={Hourglass} to="/admin/pagos?estado=Pendiente"
            tono={r.pagosPendientes ? 'aviso' : undefined} detalle="Transferencias sin acreditar" />
          <StatTile titulo="Suspendidos" valor={r.sociosSuspendidos} icono={PauseCircle} to="/admin/socios?estado=Suspendido" />
        </div>
      )}
      <AptosPendientes />
      {serie && (
        <Suspense fallback={<Cargando texto="Cargando gráficos…" />}>
        <div className="grilla-graficos">
          <Tarjeta titulo="Cobrado por mes" subtitulo="Pagos confirmados, últimos 6 meses">
            <GraficoBarras datos={serie.map((m) => ({ etiqueta: nombreMes(m.mes), valor: m.cobrado }))} columna="Cobrado" formato={pesos} />
          </Tarjeta>
          <Tarjeta titulo="Socios activos" subtitulo="Con una membresía vigente en el mes">
            <GraficoLinea
              datos={serie.map((m) => ({ etiqueta: nombreMes(m.mes), valor: m.sociosActivos }))}
              columna="Socios activos"
              formato={(v) => `${v} socios`}
            />
          </Tarjeta>
        </div>
        </Suspense>
      )}
    </>
  )
}
