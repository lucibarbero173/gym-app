import { miApi } from '../../api/mi'
import type { Membresia } from '../../api/tipos'
import { useAuth } from '../../auth/useAuth'
import { Alerta, Badge, Cargando, PageHeader, Tarjeta } from '../../components/ui'
import { diasTexto, fecha, pesos, textoActividades, textoSituacion, tonoSituacion } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'
import { AvisoEmail } from './AvisoEmail'
import { OcupacionIndicador } from '../../components/Ocupacion'
import { HoyTeToca } from './HoyTeToca'
import { QrCode } from 'lucide-react'
import { Link } from 'react-router'
import { miEvolucionApi } from '../../api/evolucion'
import { EsteMes } from './EsteMes'
import { TarjetaObjetivos } from './TarjetaObjetivos'
import { TarjetaPuntos } from './TarjetaPuntos'

export function SocioInicio() {
  const { usuario } = useAuth()
  const { datos, error, cargando } = useCarga(() => miApi.membresias(), [])
  const dashboard = useCarga(() => miEvolucionApi.dashboard(), [])
  const d = dashboard.datos

  const activas = (datos ?? []).filter((m) => m.estado === 'Activa')
  // Cuota actual: la que está en curso; si no hay, la última vencida.
  const actual =
    activas.find((m) => m.situacion === 'Vigente' || m.situacion === 'PorVencer') ??
    [...activas].sort((a, b) => b.fechaVencimiento.localeCompare(a.fechaVencimiento)).find((m) => m.situacion === 'Vencida') ??
    null
  const proximas = activas.filter((m) => m.situacion === 'Futura')
  const deudaTotal = activas.filter((m) => m.situacion !== 'Futura').reduce((t, m) => t + m.saldo, 0)

  return (
    <>
      <PageHeader titulo={<>Hola, <span className="acento">{usuario?.nombre.split(' ')[0]}</span></>} subtitulo="Tu entrenamiento, el gimnasio y tu cuota de un vistazo" />
      {/* Lo primero que se ve: si debe, que no se pierda entre las tarjetas. */}
      {deudaTotal > 0 && (
        <Alerta tipo="error">
          Tenés un saldo pendiente de <strong>{pesos(deudaTotal)}</strong>. <Link to="/socio/pagos">Ver mis pagos</Link>
        </Alerta>
      )}
      <AvisoEmail />
      <Link to="/socio/qr" className="btn btn-primario btn-bloque btn-qr">
        <QrCode size={20} /> Mostrar mi QR para entrar
      </Link>
      <HoyTeToca />
      <Alerta>{dashboard.error}</Alerta>
      {d && <EsteMes d={d} />}
      <TarjetaPuntos />
      <Alerta>{error}</Alerta>
      {cargando && <Cargando />}
      {!cargando && datos && (
        <>
          {actual ? (
            <CuotaActual m={actual} />
          ) : (
            proximas.length === 0 && (
              <Tarjeta titulo="Mi cuota">
                <p>No tenés un plan activo. Acercate a recepción para asignarte uno.</p>
              </Tarjeta>
            )
          )}
          {proximas.map((m) => (
            <Tarjeta key={m.id} titulo={actual ? 'Próximo período' : `Tu plan empieza el ${fecha(m.fechaInicio)}`}>
              <p>
                <strong>{m.planNombre}</strong> del {fecha(m.fechaInicio)} al {fecha(m.fechaVencimiento)}
              </p>
              <p>{m.saldo > 0 ? <span className="texto-error">Falta pagar {pesos(m.saldo)}</span> : <span className="texto-ok">Pagado ✓</span>}</p>
            </Tarjeta>
          ))}
        </>
      )}
      {d && <TarjetaObjetivos objetivos={d.objetivos} onCambio={(objetivos) => dashboard.setDatos({ ...d, objetivos })} />}
      <OcupacionIndicador />
    </>
  )
}

function CuotaActual({ m }: { m: Membresia }) {
  const urgente = m.situacion === 'Vencida' || m.situacion === 'PorVencer'
  return (
    <section className={`tarjeta tarjeta-cuota ${urgente ? `tarjeta-${m.situacion === 'Vencida' ? 'error' : 'aviso'}` : ''}`}>
      <div className="tarjeta-cabecera">
        <h2>Mi cuota</h2>
        <Badge tono={tonoSituacion[m.situacion]}>{textoSituacion[m.situacion]}</Badge>
      </div>
      <p className="cuota-plan">{m.planNombre}</p>
      {m.actividades.length > 0 && <p className="texto-suave">Incluye {textoActividades(m.actividades)}</p>}
      <p className="cuota-dias">{diasTexto(m.diasRestantes)}</p>
      <dl className="datos">
        <div className="dato">
          <dt>Vencimiento</dt>
          <dd>{fecha(m.fechaVencimiento)}</dd>
        </div>
        <div className="dato">
          <dt>Accesos</dt>
          <dd>{m.cantidadAccesos ?? 'Ilimitados'}</dd>
        </div>
        <div className="dato">
          <dt>Precio</dt>
          <dd>{pesos(m.precio)}</dd>
        </div>
        <div className="dato">
          <dt>Saldo</dt>
          <dd className={m.saldo > 0 ? 'texto-error' : 'texto-ok'}>{m.saldo > 0 ? pesos(m.saldo) : 'Pagada ✓'}</dd>
        </div>
      </dl>
      {m.pendienteDeConfirmar > 0 && <p className="texto-suave">Hay {pesos(m.pendienteDeConfirmar)} pendientes de confirmar por el gimnasio.</p>}
    </section>
  )
}
