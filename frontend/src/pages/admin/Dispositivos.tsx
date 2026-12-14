import { Check, Copy, Plus, ScanLine } from 'lucide-react'
import { useState } from 'react'
import { dispositivosApi } from '../../api/acceso'
import type { DispositivoCreado } from '../../api/tipos'
import { Alerta, Badge, Campo, Cargando, Modal, PageHeader, Vacio } from '../../components/ui'
import { fechaHora } from '../../utils/formato'
import { mensajeError, useCarga } from '../../utils/useCarga'

/** Un dispositivo está "en línea" si se conectó en los últimos minutos. */
const EN_LINEA_MS = 3 * 60 * 1000

export function Dispositivos() {
  const { datos, error, cargando, recargar } = useCarga(() => dispositivosApi.listar(), [])
  const [creando, setCreando] = useState(false)
  const [creado, setCreado] = useState<DispositivoCreado | null>(null)
  const [aviso, setAviso] = useState<string | null>(null)
  const [ahora] = useState(() => Date.now())

  async function ejecutar(fn: () => Promise<unknown>) {
    setAviso(null)
    try {
      await fn()
      recargar()
    } catch (e) {
      setAviso(mensajeError(e))
    }
  }

  async function regenerar(id: number, nombre: string) {
    if (!confirm(`¿Generar un código nuevo para "${nombre}"? El código actual deja de funcionar y vas a tener que vincularlo de nuevo.`)) return
    await ejecutar(async () => setCreado(await dispositivosApi.regenerar(id)))
  }

  return (
    <>
      <PageHeader
        titulo="Dispositivos"
        subtitulo="Lectores de QR y kioscos de DNI de la entrada"
        acciones={
          <button className="btn btn-primario" onClick={() => setCreando(true)}>
            <Plus size={18} /> Nuevo dispositivo
          </button>
        }
      />
      <Alerta tipo="info">
        Cada lector (una tablet, una PC con lector USB o con webcam) se vincula una sola vez abriendo el link que se genera acá. Después funciona solo, sin que nadie inicie sesión.
      </Alerta>
      <Alerta>{error ?? aviso}</Alerta>
      {cargando && !datos && <Cargando />}
      {datos && datos.length === 0 && <Vacio>Todavía no vinculaste ningún dispositivo.</Vacio>}
      {datos && datos.length > 0 && (
        <ul className="lista-tarjetas">
          {datos.map((d) => {
            const enLinea = d.activo && d.ultimaConexion && ahora - new Date(d.ultimaConexion).getTime() < EN_LINEA_MS
            return (
              <li key={d.id} className={`tarjeta dispositivo ${d.activo ? '' : 'fila-inactiva'}`}>
                <span className="stat-icono">
                  <ScanLine size={20} />
                </span>
                <div className="dispositivo-info">
                  <strong>{d.nombre}</strong>
                  <div className="texto-suave">
                    {d.ultimaConexion ? `Última conexión: ${fechaHora(d.ultimaConexion)}` : 'Nunca se conectó'}
                  </div>
                </div>
                {!d.activo ? <Badge tono="neutro">Desactivado</Badge> : enLinea ? <Badge tono="ok">En línea</Badge> : <Badge tono="aviso">Sin conexión reciente</Badge>}
                <div className="acciones">
                  <button className="btn btn-chico" onClick={() => regenerar(d.id, d.nombre)}>
                    Nuevo código
                  </button>
                  <button className="btn btn-chico" onClick={() => ejecutar(() => dispositivosApi.cambiarActivo(d.id, !d.activo))}>
                    {d.activo ? 'Desactivar' : 'Activar'}
                  </button>
                </div>
              </li>
            )
          })}
        </ul>
      )}

      {creando && (
        <CrearDispositivoModal
          onCerrar={() => setCreando(false)}
          onListo={(c) => {
            setCreando(false)
            setCreado(c)
            recargar()
          }}
        />
      )}
      {creado && <VincularModal creado={creado} onCerrar={() => setCreado(null)} />}
    </>
  )
}

function CrearDispositivoModal({ onCerrar, onListo }: { onCerrar: () => void; onListo: (c: DispositivoCreado) => void }) {
  const [nombre, setNombre] = useState('')
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)

  async function enviar(e: React.FormEvent) {
    e.preventDefault()
    setError(null)
    setEnviando(true)
    try {
      onListo(await dispositivosApi.crear(nombre))
    } catch (err) {
      setError(mensajeError(err))
    } finally {
      setEnviando(false)
    }
  }

  return (
    <Modal titulo="Nuevo dispositivo" onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Campo label="Nombre" ayuda="Para reconocerlo en los reportes">
          <input autoFocus value={nombre} onChange={(e) => setNombre(e.target.value)} placeholder="Ej.: Tablet recepción" maxLength={100} required />
        </Campo>
        <Alerta>{error}</Alerta>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={!nombre.trim() || enviando}>
            {enviando ? 'Creando…' : 'Crear'}
          </button>
        </div>
      </form>
    </Modal>
  )
}

function VincularModal({ creado, onCerrar }: { creado: DispositivoCreado; onCerrar: () => void }) {
  const link = `${window.location.origin}/kiosco?vincular=${encodeURIComponent(creado.token)}`
  const [copiado, setCopiado] = useState(false)

  async function copiar() {
    try {
      await navigator.clipboard.writeText(link)
      setCopiado(true)
      setTimeout(() => setCopiado(false), 2000)
    } catch {
      /* sin permiso para el portapapeles: queda el texto para copiarlo a mano */
    }
  }

  return (
    <Modal titulo={`Vincular "${creado.dispositivo.nombre}"`} onCerrar={onCerrar}>
      <ol className="pasos">
        <li>En el dispositivo de la entrada, abrí este link en el navegador (Chrome o Edge).</li>
        <li>Queda vinculado y muestra la pantalla de ingreso. Conviene ponerlo en pantalla completa (F11).</li>
        <li>Si tiene un lector de QR USB, enchufalo: funciona como un teclado y no hace falta configurar nada.</li>
      </ol>
      <div className="link-copiar">
        <code>{link}</code>
        <button type="button" className="btn btn-chico" onClick={copiar}>
          {copiado ? <Check size={16} /> : <Copy size={16} />} {copiado ? 'Copiado' : 'Copiar'}
        </button>
      </div>
      <Alerta tipo="aviso">Este link se muestra una sola vez y equivale a una llave del gimnasio: no lo compartas. Si se pierde, generá un código nuevo.</Alerta>
      <div className="acciones-form">
        <button type="button" className="btn btn-primario" onClick={onCerrar}>
          Listo
        </button>
      </div>
    </Modal>
  )
}
