import { useState } from 'react'
import { Link } from 'react-router'
import { profesoresApi, rutinasApi } from '../../api/entrenamiento'
import type { RutinaListado } from '../../api/tipos'
import { Alerta, Badge, Campo, Modal, Tarjeta, Vacio } from '../../components/ui'
import { fecha, textoObjetivo, tonoEstadoRutina } from '../../utils/formato'
import { mensajeError, useCarga } from '../../utils/useCarga'

/** Ficha del socio (admin): sus rutinas, con la opción de reasignarlas a otro profesor. */
export function TarjetaRutinas({ socioId }: { socioId: number }) {
  const { datos, error, recargar } = useCarga(() => rutinasApi.listar({ socioId }), [socioId])
  const [reasignando, setReasignando] = useState<RutinaListado | null>(null)

  return (
    <Tarjeta titulo="Rutinas">
      <Alerta>{error}</Alerta>
      {datos && datos.length === 0 && <Vacio>Ningún profesor le armó una rutina todavía.</Vacio>}
      <ul className="lista-simple">
        {datos?.map((r) => (
          <li key={r.id}>
            <span>
              <Link to={`/admin/rutinas/${r.id}`}>{r.nombre}</Link> <Badge tono={tonoEstadoRutina[r.estado]}>{r.estado}</Badge>
              <div className="texto-suave">
                {textoObjetivo[r.objetivo]} · {r.profesor} · desde {fecha(r.fechaInicio)}
              </div>
            </span>
            {r.estado !== 'Finalizada' && (
              <button className="btn btn-chico" onClick={() => setReasignando(r)}>
                Reasignar
              </button>
            )}
          </li>
        ))}
      </ul>
      {reasignando && (
        <ReasignarModal
          rutina={reasignando}
          onCerrar={() => setReasignando(null)}
          onListo={() => {
            setReasignando(null)
            recargar()
          }}
        />
      )}
    </Tarjeta>
  )
}

function ReasignarModal({ rutina, onCerrar, onListo }: { rutina: RutinaListado; onCerrar: () => void; onListo: () => void }) {
  const profesores = useCarga(() => profesoresApi.listar(), [])
  const [profesorId, setProfesorId] = useState(rutina.profesorId)
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)

  async function enviar(e: React.FormEvent) {
    e.preventDefault()
    setError(null)
    setEnviando(true)
    try {
      await rutinasApi.reasignar(rutina.id, profesorId)
      onListo()
    } catch (err) {
      setError(mensajeError(err))
    } finally {
      setEnviando(false)
    }
  }

  return (
    <Modal titulo={`Reasignar "${rutina.nombre}"`} onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <p className="texto-suave">El nuevo profesor va a poder editarla; {rutina.profesor} solo la va a poder ver.</p>
        <Campo label="Profesor">
          <select value={profesorId} onChange={(e) => setProfesorId(Number(e.target.value))}>
            {profesores.datos?.map((p) => (
              <option key={p.id} value={p.id}>
                {p.nombre} {p.apellido}
              </option>
            ))}
          </select>
        </Campo>
        <Alerta>{error ?? profesores.error}</Alerta>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={enviando || profesorId === rutina.profesorId}>
            {enviando ? 'Guardando…' : 'Reasignar'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
