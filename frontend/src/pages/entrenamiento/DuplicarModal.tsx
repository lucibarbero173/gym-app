import { useEffect, useState } from 'react'
import { alumnosApi, rutinasApi } from '../../api/entrenamiento'
import type { AlumnoListado, Rutina } from '../../api/tipos'
import { Alerta, Campo, Modal } from '../../components/ui'
import { mensajeError } from '../../utils/useCarga'

/** Duplica una rutina como borrador nuevo, para el mismo socio o para otro. */
export function DuplicarModal({ rutina, onCerrar, onListo }: { rutina: Rutina; onCerrar: () => void; onListo: (r: Rutina) => void }) {
  const [destino, setDestino] = useState<{ id: number; nombre: string }>({ id: rutina.socioId, nombre: rutina.socio })
  const [busqueda, setBusqueda] = useState('')
  const [resultados, setResultados] = useState<AlumnoListado[]>([])
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)

  useEffect(() => {
    if (busqueda.trim().length < 2) return
    let vigente = true
    const t = setTimeout(() => {
      alumnosApi.listar({ busqueda, todos: true }).then((r) => vigente && setResultados(r)).catch(() => {})
    }, 250)
    return () => {
      vigente = false
      clearTimeout(t)
    }
  }, [busqueda])

  async function enviar(e: React.FormEvent) {
    e.preventDefault()
    setError(null)
    setEnviando(true)
    try {
      onListo(await rutinasApi.duplicar(rutina.id, destino.id))
    } catch (err) {
      setError(mensajeError(err))
    } finally {
      setEnviando(false)
    }
  }

  return (
    <Modal titulo="Duplicar rutina" onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <p className="texto-suave">Se crea un borrador nuevo a tu nombre con los mismos días y ejercicios. La original no cambia.</p>
        <Campo label="Para">
          <div className="fila-entre">
            <strong>{destino.nombre}</strong>
            {destino.id !== rutina.socioId && (
              <button type="button" className="btn btn-chico" onClick={() => setDestino({ id: rutina.socioId, nombre: rutina.socio })}>
                Volver a {rutina.socio.split(' ')[0]}
              </button>
            )}
          </div>
        </Campo>
        <Campo label="O elegí otro socio" ayuda="Nombre, apellido o DNI">
          <input value={busqueda} onChange={(e) => setBusqueda(e.target.value)} placeholder="Buscar socio activo" />
          {busqueda.trim().length >= 2 && (
            <ul className="buscador-resultados">
              {resultados.length === 0 && <li className="texto-suave">Sin resultados</li>}
              {resultados.map((s) => (
                <li key={s.id}>
                  <button
                    type="button"
                    onClick={() => {
                      setDestino({ id: s.id, nombre: `${s.nombre} ${s.apellido}` })
                      setBusqueda('')
                    }}
                  >
                    {s.nombre} {s.apellido}
                    {s.rutinaActiva && <span className="texto-suave">Tiene: {s.rutinaActiva}</span>}
                  </button>
                </li>
              ))}
            </ul>
          )}
        </Campo>
        <Alerta>{error}</Alerta>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={enviando}>
            {enviando ? 'Duplicando…' : 'Duplicar'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
