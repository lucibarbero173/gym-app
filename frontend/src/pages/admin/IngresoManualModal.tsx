import { useEffect, useState } from 'react'
import { accesoApi } from '../../api/acceso'
import { sociosApi } from '../../api/socios'
import type { SocioListado } from '../../api/tipos'
import { Alerta, Badge, Campo, Modal } from '../../components/ui'
import { tonoEstadoSocio } from '../../utils/formato'
import { mensajeError } from '../../utils/useCarga'

/**
 * Ingreso manual (sin QR ni DNI): para cuando falla el lector o se hace una excepción.
 * Saltea las validaciones, por eso pide un motivo y queda en el historial.
 */
export function IngresoManualModal({ socio: inicial, onCerrar, onListo }: { socio?: { id: number; nombre: string }; onCerrar: () => void; onListo: () => void }) {
  const [busqueda, setBusqueda] = useState('')
  const [resultados, setResultados] = useState<SocioListado[]>([])
  const [socio, setSocio] = useState(inicial ?? null)
  const [motivo, setMotivo] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)

  useEffect(() => {
    if (socio || busqueda.trim().length < 2) return
    let vigente = true
    const t = setTimeout(() => {
      sociosApi
        .listar({ busqueda, tamanioPagina: 6 })
        .then((p) => vigente && setResultados(p.items))
        .catch(() => {})
    }, 250)
    return () => {
      vigente = false
      clearTimeout(t)
    }
  }, [busqueda, socio])

  async function enviar(e: React.FormEvent) {
    e.preventDefault()
    if (!socio) return
    setError(null)
    setEnviando(true)
    try {
      await accesoApi.manual(socio.id, motivo)
      onListo()
    } catch (err) {
      setError(mensajeError(err))
    } finally {
      setEnviando(false)
    }
  }

  return (
    <Modal titulo="Ingreso manual" onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Alerta tipo="aviso">El ingreso manual no valida la cuota ni el apto físico. Queda registrado en el historial con tu usuario.</Alerta>
        {socio ? (
          <Campo label="Socio">
            <div className="fila-entre">
              <strong>{socio.nombre}</strong>
              {!inicial && (
                <button type="button" className="btn btn-chico" onClick={() => setSocio(null)}>
                  Cambiar
                </button>
              )}
            </div>
          </Campo>
        ) : (
          <Campo label="Buscar socio" ayuda="Nombre, apellido o DNI">
            <input autoFocus value={busqueda} onChange={(e) => setBusqueda(e.target.value)} placeholder="Ej.: Gómez o 30111222" />
            {busqueda.trim().length >= 2 && (
              <ul className="buscador-resultados">
                {resultados.length === 0 && <li className="texto-suave">Sin resultados</li>}
                {resultados.map((s) => (
                  <li key={s.id}>
                    <button type="button" onClick={() => setSocio({ id: s.id, nombre: `${s.nombre} ${s.apellido}` })}>
                      <span>
                        {s.nombre} {s.apellido} <span className="texto-suave">· DNI {s.dni}</span>
                      </span>
                      <Badge tono={tonoEstadoSocio[s.estado]}>{s.estado}</Badge>
                    </button>
                  </li>
                ))}
              </ul>
            )}
          </Campo>
        )}
        <Campo label="Motivo">
          <input value={motivo} onChange={(e) => setMotivo(e.target.value)} placeholder="Ej.: no anda el lector" maxLength={200} required />
        </Campo>
        <Alerta>{error}</Alerta>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={!socio || !motivo.trim() || enviando}>
            {enviando ? 'Registrando…' : 'Registrar ingreso'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
