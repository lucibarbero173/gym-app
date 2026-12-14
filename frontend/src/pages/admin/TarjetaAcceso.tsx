import { DoorOpen } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router'
import { sociosApi } from '../../api/socios'
import type { SocioDetalle } from '../../api/tipos'
import { Alerta, Badge, Tarjeta, Vacio } from '../../components/ui'
import { duracion, fechaHora } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'
import { IngresoManualModal } from './IngresoManualModal'

/** Ficha del socio: si hoy puede entrar y sus últimas visitas. El apto físico tiene su propia tarjeta. */
export function TarjetaAcceso({ socio }: { socio: SocioDetalle }) {
  const evaluacion = useCarga(() => sociosApi.acceso(socio.id), [socio.id, socio.estado, socio.aptoFisicoVencimiento])
  const visitas = useCarga(() => sociosApi.asistencias(socio.id), [socio.id])
  const [aviso, setAviso] = useState<{ tipo: 'ok' | 'error'; texto: string } | null>(null)
  const [manual, setManual] = useState(false)
  const e = evaluacion.datos

  return (
    <Tarjeta
      titulo="Acceso"
      acciones={
        <button className="btn btn-chico" onClick={() => setManual(true)}>
          <DoorOpen size={16} /> Ingreso manual
        </button>
      }
    >
      <Alerta>{evaluacion.error}</Alerta>
      {e && (
        <div className="acceso-estado">
          {e.permitido ? <Badge tono="ok">Hoy puede entrar</Badge> : <Badge tono="error">Hoy no puede entrar</Badge>}
          {e.accesosTotales !== null && (
            <span className="texto-suave">
              {e.accesosUsados ?? 0} de {e.accesosTotales} accesos usados
            </span>
          )}
          {!e.permitido && socio.estado === 'Activo' && (
            <p className="texto-suave texto-chico">La cuenta está activa, pero el control de acceso no lo deja pasar por:</p>
          )}
          {e.motivos.length > 0 && (
            <ul className="lista-motivos texto-error">
              {e.motivos.map((m) => (
                <li key={m}>{m}</li>
              ))}
            </ul>
          )}
          {e.avisos.length > 0 && (
            <ul className="lista-motivos texto-aviso">
              {e.avisos.map((a) => (
                <li key={a}>{a}</li>
              ))}
            </ul>
          )}
        </div>
      )}

      {aviso && <Alerta tipo={aviso.tipo}>{aviso.texto}</Alerta>}

      <h3>Últimas visitas</h3>
      <Alerta>{visitas.error}</Alerta>
      {visitas.datos && visitas.datos.items.length === 0 && <Vacio>Todavía no vino.</Vacio>}
      {visitas.datos && visitas.datos.items.length > 0 && (
        <ul className="lista-simple">
          {visitas.datos.items.slice(0, 6).map((a) => (
            <li key={a.id}>
              <span>{fechaHora(a.fechaEntrada)}</span>
              <span className="texto-suave">{a.fechaSalida ? duracion(a.minutosAdentro) : 'Adentro'}</span>
            </li>
          ))}
        </ul>
      )}
      {visitas.datos && visitas.datos.total > 6 && (
        <p className="texto-suave">
          {visitas.datos.total} visitas en total · <Link to="/admin/asistencias?ver=historial">Ver historial</Link>
        </p>
      )}

      {manual && (
        <IngresoManualModal
          socio={{ id: socio.id, nombre: `${socio.nombre} ${socio.apellido}` }}
          onCerrar={() => setManual(false)}
          onListo={() => {
            setManual(false)
            setAviso({ tipo: 'ok', texto: 'Ingreso registrado.' })
            visitas.recargar()
            evaluacion.recargar()
          }}
        />
      )}
    </Tarjeta>
  )
}
