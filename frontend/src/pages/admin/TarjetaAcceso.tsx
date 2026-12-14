import { DoorOpen } from 'lucide-react'
import { useState } from 'react'
import { Link } from 'react-router'
import { sociosApi } from '../../api/socios'
import type { SocioDetalle } from '../../api/tipos'
import { Alerta, Badge, Tarjeta, Vacio } from '../../components/ui'
import { duracion, fecha, fechaHora } from '../../utils/formato'
import { mensajeError, useCarga } from '../../utils/useCarga'
import { IngresoManualModal } from './IngresoManualModal'

/** Ficha del socio: si hoy puede entrar, su apto físico y sus últimas visitas. */
export function TarjetaAcceso({ socio, onSocio }: { socio: SocioDetalle; onSocio: (s: SocioDetalle) => void }) {
  const evaluacion = useCarga(() => sociosApi.acceso(socio.id), [socio.id, socio.estado, socio.aptoFisicoVencimiento])
  const visitas = useCarga(() => sociosApi.asistencias(socio.id), [socio.id])
  const [apto, setApto] = useState(socio.aptoFisicoVencimiento ?? '')
  const [aviso, setAviso] = useState<{ tipo: 'ok' | 'error'; texto: string } | null>(null)
  const [manual, setManual] = useState(false)
  const e = evaluacion.datos

  async function guardarApto(valor: string | null) {
    setAviso(null)
    try {
      const nuevo = await sociosApi.cambiarApto(socio.id, valor)
      onSocio(nuevo)
      setApto(nuevo.aptoFisicoVencimiento ?? '')
      setAviso({ tipo: 'ok', texto: valor ? `Apto físico válido hasta el ${fecha(valor)}.` : 'Se quitó el apto físico.' })
    } catch (err) {
      setAviso({ tipo: 'error', texto: mensajeError(err) })
    }
  }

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
          {e.permitido ? <Badge tono="ok">Puede ingresar</Badge> : <Badge tono="error">Acceso bloqueado</Badge>}
          {e.accesosTotales !== null && (
            <span className="texto-suave">
              {e.accesosUsados ?? 0} de {e.accesosTotales} accesos usados
            </span>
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

      <h3>Apto físico</h3>
      <form
        className="fila-apto"
        onSubmit={(ev) => {
          ev.preventDefault()
          guardarApto(apto || null)
        }}
      >
        <label className="sr-only" htmlFor="apto">
          Vencimiento del apto físico
        </label>
        <input id="apto" type="date" value={apto} onChange={(ev) => setApto(ev.target.value)} />
        <button className="btn btn-chico btn-primario" disabled={apto === (socio.aptoFisicoVencimiento ?? '')}>
          Guardar
        </button>
        {socio.aptoFisicoVencimiento && (
          <button type="button" className="btn btn-chico" onClick={() => guardarApto(null)}>
            Quitar
          </button>
        )}
      </form>
      <p className="texto-suave">
        {socio.aptoFisicoVencimiento ? `Vence el ${fecha(socio.aptoFisicoVencimiento)}. Vencido, bloquea el ingreso.` : 'Sin cargar: puede entrar, pero se le avisa.'}
      </p>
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
