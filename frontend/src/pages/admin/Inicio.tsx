import {
  AlertTriangle,
  CalendarClock,
  CircleDollarSign,
  Clock,
  GraduationCap,
  Hourglass,
  PauseCircle,
  Receipt,
  Repeat,
  TrendingDown,
  TrendingUp,
  UserMinus,
  UserPlus,
  Users,
  Wallet,
  Wrench,
} from 'lucide-react'
import { lazy, Suspense, useState } from 'react'
import { Link } from 'react-router'
import { equipamientoApi } from '../../api/equipamiento'
import { intelligenceApi } from '../../api/negocio'
import { resumenApi } from '../../api/resumen'
import type { Intelligence, IntelligenceMes } from '../../api/tipos'
import { useVersion } from '../../auth/useAuth'
import { Alerta, Cargando, PageHeader, StatTile, Tarjeta, Vacio } from '../../components/ui'
import { hoyISO, pesos, textoDia } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'
import { AdentroAhoraTile } from './AdentroAhoraTile'
import { BadgeRiesgo } from './Riesgo'

// Recharts es pesado: se carga solo al abrir el dashboard (los socios desde el celular no lo descargan).
const GraficoBarrasDoble = lazy(() => import('../../components/Graficos').then((m) => ({ default: m.GraficoBarrasDoble })))
const GraficoBarrasHorizontal = lazy(() => import('../../components/Graficos').then((m) => ({ default: m.GraficoBarrasHorizontal })))
const GraficoLinea = lazy(() => import('../../components/Graficos').then((m) => ({ default: m.GraficoLinea })))

const nombreMesCorto = (mes: string) => {
  const [a, m] = mes.split('-').map(Number)
  const t = new Date(a, m - 1, 1).toLocaleDateString('es-AR', { month: 'short' }).replace('.', '')
  return t.charAt(0).toUpperCase() + t.slice(1)
}

const nombreMesLargo = (mes: string) => {
  const [a, m] = mes.split('-').map(Number)
  return new Date(a, m - 1, 1).toLocaleDateString('es-AR', { month: 'long', year: 'numeric' })
}

const porcentaje = (v: number | null) => (v === null ? '—' : `${v.toLocaleString('es-AR', { maximumFractionDigits: 1 })}%`)

function variacion(serie: IntelligenceMes[] | null, mes: string, campo: 'ingresos' | 'gastos'): string | undefined {
  if (!serie) return undefined
  const i = serie.findIndex((m) => m.mes === mes)
  if (i < 1) return undefined
  const actual = serie[i][campo]
  const anterior = serie[i - 1][campo]
  if (anterior === 0) return undefined
  const pct = Math.round(((actual - anterior) / anterior) * 100)
  return `${pct >= 0 ? '+' : ''}${pct}% vs ${nombreMesCorto(serie[i - 1].mes).toLowerCase()}`
}

/** Gym Intelligence: el estado del gimnasio hoy y los números del negocio de cada mes. */
export function AdminInicio() {
  const [mesHoy] = useState(() => hoyISO().slice(0, 7))
  const [mes, setMes] = useState(mesHoy)
  const esActual = mes === mesHoy
  const intel = useCarga(() => intelligenceApi.obtener(mes), [mes])
  const serie = useCarga(() => intelligenceApi.serie(12), [])
  const i = intel.datos

  return (
    <>
      <PageHeader
        titulo="Gym Intelligence"
        subtitulo="El estado del gimnasio hoy y los números del negocio"
        acciones={
          <label className="selector-mes">
            Mes
            <input type="month" value={mes} max={mesHoy} onChange={(e) => setMes(e.target.value || mesHoy)} />
          </label>
        }
      />

      {esActual && <Hoy />}

      <h2 className="titulo-seccion">
        {esActual ? 'Este mes' : nombreMesLargo(mes)}
        {i?.esMesActual && <span className="texto-suave"> · hasta hoy</span>}
      </h2>
      <Alerta>{intel.error}</Alerta>
      {intel.cargando && !i && <Cargando />}
      {i && <Negocio i={i} serie={serie.datos} />}

      {serie.datos && i && (
        <Suspense fallback={<Cargando texto="Cargando gráficos…" />}>
          <div className="grilla-graficos">
            <Tarjeta titulo="Ingresos y gastos" subtitulo="Últimos 12 meses">
              <GraficoBarrasDoble
                datos={serie.datos.map((m) => ({ etiqueta: nombreMesCorto(m.mes), a: m.ingresos, b: m.gastos }))}
                nombres={['Ingresos', 'Gastos']}
                formato={pesos}
                extra={(p) => `Resultado: ${pesos(p.a - p.b)}`}
              />
            </Tarjeta>
            <Tarjeta titulo="Gastos por categoría" subtitulo={nombreMesLargo(mes)} acciones={<Link to={`/admin/gastos${esActual ? '' : `?mes=${mes}`}`} className="btn btn-chico">Ver gastos</Link>}>
              {i.finanzas.gastosPorCategoria.length === 0 ? (
                <Vacio>No hay gastos cargados en el mes.</Vacio>
              ) : (
                <GraficoBarrasHorizontal
                  datos={i.finanzas.gastosPorCategoria.map((c) => ({ etiqueta: c.categoria, valor: c.total }))}
                  columna="Gasto"
                  formato={pesos}
                />
              )}
            </Tarjeta>
            <Tarjeta titulo="Altas y bajas" subtitulo="Socios nuevos y bajas por mes">
              <GraficoBarrasDoble
                datos={serie.datos.map((m) => ({ etiqueta: nombreMesCorto(m.mes), a: m.nuevos, b: m.bajas }))}
                nombres={['Altas', 'Bajas']}
                formato={(v) => String(v)}
                extra={(p) => `Neto: ${p.a - p.b >= 0 ? '+' : ''}${p.a - p.b}`}
                enteros
              />
            </Tarjeta>
            <Tarjeta titulo="Socios activos" subtitulo="Con una cuota vigente en el mes">
              <GraficoLinea datos={serie.datos.map((m) => ({ etiqueta: nombreMesCorto(m.mes), valor: m.activos }))} columna="Socios activos" formato={(v) => `${v} socios`} />
            </Tarjeta>
          </div>
        </Suspense>
      )}
    </>
  )
}

/** Lo operativo del día: quién está adentro, cuotas y pagos para atender. */
function Hoy() {
  const { datos: r, error } = useCarga(() => resumenApi.obtener(), [])
  const { datos: eq } = useCarga(() => equipamientoApi.resumen(), [])
  return (
    <>
      <h2 className="titulo-seccion">Hoy</h2>
      <Alerta>{error}</Alerta>
      {r && (
        <div className="grilla-stats grilla-stats-dash">
          <AdentroAhoraTile />
          <StatTile titulo="Cuotas vencidas" valor={r.cuotasVencidas} icono={AlertTriangle} to="/admin/cuotas?f=Vencidas" tono={r.cuotasVencidas ? 'error' : undefined} detalle="Sin renovar" />
          <StatTile titulo="Por vencer" valor={r.cuotasPorVencer} icono={CalendarClock} to="/admin/cuotas?f=PorVencer" tono={r.cuotasPorVencer ? 'aviso' : undefined} detalle="Próximos 7 días" />
          <StatTile titulo="Socios con deuda" valor={r.sociosConDeuda} icono={CircleDollarSign} to="/admin/cuotas?f=ConDeuda" tono={r.sociosConDeuda ? 'aviso' : undefined} detalle="Saldo pendiente" />
          <StatTile titulo="Pagos a confirmar" valor={r.pagosPendientes} icono={Hourglass} to="/admin/pagos?estado=Pendiente" tono={r.pagosPendientes ? 'aviso' : undefined} detalle="Transferencias sin acreditar" />
          <StatTile titulo="Suspendidos" valor={r.sociosSuspendidos} icono={PauseCircle} to="/admin/socios?estado=Suspendido" />
          {eq && (
            <>
              <StatTile
                titulo="Fuera de servicio"
                valor={eq.fueraDeServicio}
                icono={Wrench}
                to="/admin/equipamiento?tab=fallas"
                tono={eq.fueraDeServicio ? 'error' : undefined}
                detalle={eq.conFalla ? `${eq.conFalla} más con fallas` : 'Máquinas que no se pueden usar'}
              />
              <StatTile
                titulo="Mantenimientos vencidos"
                valor={eq.mantenimientosVencidos}
                icono={CalendarClock}
                to="/admin/equipamiento?tab=mantenimiento"
                tono={eq.mantenimientosVencidos ? 'error' : undefined}
                detalle={`${eq.mantenimientosProximos} en los próximos 7 días`}
              />
            </>
          )}
        </div>
      )}
    </>
  )
}

function Negocio({ i, serie }: { i: Intelligence; serie: IntelligenceMes[] | null }) {
  const { finanzas: f, socios: s, uso: u } = i
  const { usaRutinas } = useVersion()
  const p = f.proyeccion
  const enPerdida = f.resultado < 0

  return (
    <>
      <div className="grilla-stats grilla-stats-dash">
        <StatTile titulo="Ingresos" valor={pesos(f.ingresos)} icono={Wallet} to="/admin/pagos" detalle={variacion(serie, i.mes, 'ingresos') ?? 'Pagos confirmados'} />
        <StatTile titulo="Gastos" valor={pesos(f.gastos)} icono={Receipt} to="/admin/gastos" detalle={variacion(serie, i.mes, 'gastos') ?? 'Sin anulados'} />
        <StatTile
          titulo="Rentabilidad"
          valor={pesos(f.resultado)}
          icono={enPerdida ? TrendingDown : TrendingUp}
          tono={enPerdida ? 'error' : undefined}
          detalle={f.margen === null ? 'Sin ingresos en el mes' : `Margen ${porcentaje(f.margen)}${enPerdida ? ' · pérdida' : ''}`}
        />
        {p && (
          <StatTile
            titulo="Proyección del mes"
            valor={pesos(p.total)}
            icono={TrendingUp}
            detalle={`Cobrado ${pesos(p.cobrado)} + falta cobrar ${pesos(p.saldoCuotasDelMes)} + renovaciones ${pesos(p.renovacionesEsperadas)}`}
          />
        )}
      </div>

      <div className="grilla-stats grilla-stats-dash grilla-stats-5">
        <StatTile titulo="Socios activos" valor={s.activos} icono={Users} to="/admin/socios?estado=Activo" detalle={`${s.inactivos} sin cuota en el mes`} />
        <StatTile titulo="Nuevos" valor={s.nuevos} icono={UserPlus} detalle="Se inscribieron en el mes" />
        <StatTile titulo="Bajas" valor={s.bajas} icono={UserMinus} tono={s.bajas ? 'aviso' : undefined} detalle="No renovaron en 30 días o pasaron a inactivo" />
        <StatTile
          titulo="Renovación"
          valor={porcentaje(s.porcentajeRenovacion)}
          icono={Repeat}
          detalle={
            s.renovadas + s.noRenovadas + s.renovacionEnPlazo === 0
              ? 'No venció ninguna cuota todavía'
              : `${s.renovadas} renovaron · ${s.noRenovadas} no${s.renovacionEnPlazo ? ` · ${s.renovacionEnPlazo} en plazo` : ''}`
          }
        />
        <StatTile
          titulo="Vienen con regularidad"
          valor={porcentaje(u.porcentajeRegulares)}
          icono={Clock}
          detalle={`${u.regulares} de ${u.sociosConCuota} con cuota · 2 o más veces por semana`}
        />
      </div>

      <div className="grilla-detalle">
        <Tarjeta titulo="Riesgo de abandono" subtitulo={`${i.riesgo.alto} en riesgo alto · ${i.riesgo.medio} en riesgo medio`} acciones={<Link to="/admin/riesgo" className="btn btn-chico">Ver todos</Link>}>
          {i.riesgo.principales.length === 0 ? (
            <Vacio>No hay socios en riesgo. 👏</Vacio>
          ) : (
            <ul className="lista-simple">
              {i.riesgo.principales.map((r) => (
                <li key={r.socioId}>
                  <span>
                    <Link to={`/admin/socios/${r.socioId}`}>{r.nombre}</Link>
                    <div className="texto-suave texto-chico">{r.motivos.join(' · ')}</div>
                  </span>
                  <BadgeRiesgo r={r} />
                </li>
              ))}
            </ul>
          )}
        </Tarjeta>

        <Tarjeta titulo="Horarios más concurridos" subtitulo={`${u.visitas} ${u.visitas === 1 ? 'visita' : 'visitas'} en el mes`} acciones={<Link to="/admin/asistencias" className="btn btn-chico">Ver mapa</Link>}>
          {u.horariosPico.length === 0 ? (
            <Vacio>Todavía no hay visitas en el mes.</Vacio>
          ) : (
            <ol className="lista-ranking">
              {u.horariosPico.map((h) => (
                <li key={`${h.dia}-${h.hora}`}>
                  <span>
                    {textoDia[h.dia]} de {h.hora}:00 a {h.hora + 1}:00
                  </span>
                  <strong>{h.visitas}</strong>
                </li>
              ))}
            </ol>
          )}
        </Tarjeta>

        {i.actividades && (
          <Tarjeta titulo="Actividades" subtitulo="Socios con cuota e ingresos del mes" acciones={<Link to="/admin/planes?ver=actividades" className="btn btn-chico">Ver todas</Link>}>
            {i.actividades.length === 0 ? (
              <Vacio>No hay cuotas en el mes.</Vacio>
            ) : (
              <ul className="lista-ranking">
                {i.actividades.map((a) => (
                  <li key={a.actividadId ?? 0}>
                    <span>
                      {a.actividad}
                      <div className="texto-suave texto-chico">
                        {a.actividadId === null ? 'Planes a los que les falta la actividad' : `${a.socios} ${a.socios === 1 ? 'socio' : 'socios'}`}
                      </div>
                    </span>
                    <strong>{pesos(a.ingresos)}</strong>
                  </li>
                ))}
              </ul>
            )}
            <p className="texto-suave texto-chico">El que tiene un plan combinado cuenta en cada actividad, y su pago se reparte.</p>
          </Tarjeta>
        )}

        {usaRutinas && <Tarjeta titulo="Profesores" subtitulo="Alumnos con una rutina activa" acciones={<Link to="/admin/profesores" className="btn btn-chico">Ver todos</Link>}>
          {i.profesores.length === 0 ? (
            <Vacio>No hay profesores activos.</Vacio>
          ) : (
            <ol className="lista-ranking">
              {i.profesores.map((p, n) => (
                <li key={p.profesorId}>
                  <span>
                    {n === 0 && p.alumnos > 0 && <GraduationCap size={16} aria-label="El que más alumnos tiene" />} {p.nombre}
                  </span>
                  <strong>{p.alumnos}</strong>
                </li>
              ))}
            </ol>
          )}
        </Tarjeta>}

        {s.detalleBajas.length > 0 && (
          <Tarjeta titulo="Bajas del mes">
            <ul className="lista-simple">
              {s.detalleBajas.map((b) => (
                <li key={b.id}>
                  <Link to={`/admin/socios/${b.id}`}>{b.nombre}</Link>
                  <span className="texto-suave texto-chico">{b.detalle}</span>
                </li>
              ))}
            </ul>
          </Tarjeta>
        )}
      </div>
    </>
  )
}
