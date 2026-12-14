import { Check, Eye, FileUp, X } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { aptosApi } from '../../api/evolucion'
import type { Apto, FechaISO } from '../../api/tipos'
import { abrirArchivoPrivado } from '../../utils/archivoPrivado'
import { ListaCertificados } from '../../components/ListaCertificados'
import { Alerta, Badge, Campo, Cargando, Modal, Tarjeta } from '../../components/ui'
import { fecha, fechaHora, hoyISO, textoApto, tonoApto } from '../../utils/formato'
import { mensajeError, useCarga } from '../../utils/useCarga'

/**
 * Apto físico en la ficha del socio: revisar el certificado que envió (aprobar corrigiendo la fecha, o rechazar
 * con motivo) o cargar uno presentado en recepción. Al aprobarse cambia el vencimiento que usa el control de acceso.
 */
export function TarjetaApto({ socioId, onVencimiento }: { socioId: number; onVencimiento: (v: FechaISO | null) => void }) {
  const { datos: apto, error, cargando, setDatos } = useCarga(() => aptosApi.deSocio(socioId), [socioId])
  const [vencimiento, setVencimiento] = useState<string | null>(null)
  const [rechazando, setRechazando] = useState(false)
  const [motivo, setMotivo] = useState('')
  const [cargar, setCargar] = useState(false)
  const [aviso, setAviso] = useState<{ tipo: 'ok' | 'error'; texto: string } | null>(null)
  const [todos, setTodos] = useState(false)

  function aplicar(nuevo: Apto, texto: string) {
    setDatos(nuevo)
    onVencimiento(nuevo.vencimiento)
    setAviso({ tipo: 'ok', texto })
    setRechazando(false)
    setMotivo('')
    setVencimiento(null)
  }

  async function accion(fn: () => Promise<Apto>, texto: string) {
    setAviso(null)
    try {
      aplicar(await fn(), texto)
    } catch (e) {
      setAviso({ tipo: 'error', texto: mensajeError(e) })
    }
  }

  async function ver(id: number) {
    try {
      await abrirArchivoPrivado(aptosApi.ruta(id))
    } catch (e) {
      setAviso({ tipo: 'error', texto: mensajeError(e) })
    }
  }

  const p = apto?.pendiente
  const fechaAprobar = vencimiento ?? p?.vencimiento ?? ''
  const historial = (apto?.certificados ?? []).filter((c) => c.id !== p?.id)

  return (
    <Tarjeta
      titulo="Apto físico"
      acciones={
        <button className="btn btn-chico" onClick={() => setCargar(true)}>
          <FileUp size={16} /> Cargar certificado
        </button>
      }
    >
      <Alerta>{error}</Alerta>
      {cargando && !apto && <Cargando />}
      {apto && (
        <>
          <div className="fila-badges">
            <Badge tono={tonoApto[apto.situacion]}>{textoApto[apto.situacion]}</Badge>
            <span className="texto-suave">
              {!apto.vencimiento
                ? 'Sin cargar: puede entrar, pero se le avisa.'
                : apto.situacion === 'Vencido'
                  ? `Venció el ${fecha(apto.vencimiento)}: tiene el ingreso bloqueado.`
                  : `Vence el ${fecha(apto.vencimiento)}. Cuando venza, se le bloquea el ingreso.`}
            </span>
          </div>

          {p && (
            <div className="revision">
              <p>
                <strong>Para revisar:</strong> certificado enviado por el socio ({fechaHora(p.fechaSubida)}). Según el socio, vence el{' '}
                <strong>{fecha(p.vencimiento)}</strong>.
              </p>
              <button className="btn btn-chico" onClick={() => ver(p.id)}>
                <Eye size={15} /> Ver certificado
              </button>
              {!rechazando ? (
                <form
                  className="fila-apto"
                  onSubmit={(e) => {
                    e.preventDefault()
                    accion(() => aptosApi.aprobar(p.id, fechaAprobar), `Apto aprobado hasta el ${fecha(fechaAprobar)}.`)
                  }}
                >
                  <label className="sr-only" htmlFor="apto-vto">
                    Vencimiento a aprobar
                  </label>
                  <input id="apto-vto" type="date" min={hoyISO()} value={fechaAprobar} onChange={(e) => setVencimiento(e.target.value)} required />
                  <button className="btn btn-chico btn-primario">
                    <Check size={15} /> Aprobar
                  </button>
                  <button type="button" className="btn btn-chico" onClick={() => setRechazando(true)}>
                    <X size={15} /> Rechazar
                  </button>
                </form>
              ) : (
                <form
                  className="fila-apto"
                  onSubmit={(e) => {
                    e.preventDefault()
                    accion(() => aptosApi.rechazar(p.id, motivo), 'Certificado rechazado. El socio ve el motivo.')
                  }}
                >
                  <label className="sr-only" htmlFor="apto-motivo">
                    Motivo del rechazo
                  </label>
                  <input
                    id="apto-motivo"
                    value={motivo}
                    maxLength={300}
                    onChange={(e) => setMotivo(e.target.value)}
                    placeholder="Motivo (lo ve el socio)"
                    required
                    autoFocus
                  />
                  <button className="btn btn-chico btn-peligro" disabled={!motivo.trim()}>
                    Rechazar
                  </button>
                  <button type="button" className="btn btn-chico" onClick={() => setRechazando(false)}>
                    Cancelar
                  </button>
                </form>
              )}
            </div>
          )}

          {aviso && <Alerta tipo={aviso.tipo}>{aviso.texto}</Alerta>}

          {historial.length > 0 && (
            <>
              <h3>Certificados</h3>
              <ListaCertificados certificados={todos ? historial : historial.slice(0, 2)} onVer={ver} />
              {historial.length > 2 && (
                <button className="btn-link" onClick={() => setTodos((t) => !t)}>
                  {todos ? 'Ver menos' : `Ver los ${historial.length}`}
                </button>
              )}
            </>
          )}
        </>
      )}

      {cargar && (
        <CargarAptoModal
          socioId={socioId}
          onCerrar={() => setCargar(false)}
          onListo={(nuevo) => {
            setCargar(false)
            aplicar(nuevo, `Certificado cargado. Apto vigente hasta el ${fecha(nuevo.vencimiento)}.`)
          }}
        />
      )}
    </Tarjeta>
  )
}

function CargarAptoModal({ socioId, onCerrar, onListo }: { socioId: number; onCerrar: () => void; onListo: (a: Apto) => void }) {
  const [archivo, setArchivo] = useState<File | null>(null)
  const [vencimiento, setVencimiento] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)

  async function enviar(e: FormEvent) {
    e.preventDefault()
    if (!archivo) return setError('Elegí el archivo del certificado.')
    setEnviando(true)
    setError(null)
    try {
      onListo(await aptosApi.subir(socioId, archivo, vencimiento))
    } catch (err) {
      setError(mensajeError(err))
    } finally {
      setEnviando(false)
    }
  }

  return (
    <Modal titulo="Cargar certificado de aptitud física" onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <p className="texto-suave">Para un certificado presentado en recepción: queda aprobado directamente.</p>
        <Campo label="Archivo (PDF o foto)">
          <input type="file" accept="application/pdf,image/*" onChange={(e) => setArchivo(e.target.files?.[0] ?? null)} required />
        </Campo>
        <Campo label="Vencimiento">
          <input type="date" min={hoyISO()} value={vencimiento} onChange={(e) => setVencimiento(e.target.value)} required />
        </Campo>
        <Alerta>{error}</Alerta>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={enviando}>
            {enviando ? 'Cargando…' : 'Cargar'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
