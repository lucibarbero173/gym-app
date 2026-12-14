import { Camera, Columns2, Lock, Trash2 } from 'lucide-react'
import { useEffect, useMemo, useState, type FormEvent } from 'react'
import { miEvolucionApi } from '../../api/evolucion'
import type { Foto, PoseFoto } from '../../api/tipos'
import { ImagenPrivada } from '../../components/ArchivoPrivado'
import { Alerta, Campo, Cargando, Modal, Tarjeta, Vacio } from '../../components/ui'
import { fecha, hoyISO, poses } from '../../utils/formato'
import { mensajeError, useCarga } from '../../utils/useCarga'

const MAXIMO_MB = 10

/** Fotos de progreso: privadas; el socio decide si las ven sus profes. */
export function FotosPanel() {
  const fotos = useCarga(() => miEvolucionApi.fotos(), [])
  const privacidad = useCarga(() => miEvolucionApi.privacidad(), [])
  const [subiendo, setSubiendo] = useState(false)
  const [viendo, setViendo] = useState<Foto | null>(null)
  const [comparando, setComparando] = useState(false)
  const [aviso, setAviso] = useState<string | null>(null)

  const porFecha = useMemo(() => {
    const grupos = new Map<string, Foto[]>()
    for (const f of fotos.datos ?? []) grupos.set(f.fecha, [...(grupos.get(f.fecha) ?? []), f])
    return [...grupos.entries()]
  }, [fotos.datos])

  async function cambiarPrivacidad() {
    if (!privacidad.datos) return
    try {
      privacidad.setDatos(await miEvolucionApi.guardarPrivacidad(!privacidad.datos.compartirFotosConProfesores))
    } catch (e) {
      setAviso(mensajeError(e))
    }
  }

  const compartidas = privacidad.datos?.compartirFotosConProfesores ?? false

  return (
    <>
      <Tarjeta className="tarjeta-privacidad">
        <button
          type="button"
          role="switch"
          aria-checked={compartidas}
          className="fila-switch"
          onClick={cambiarPrivacidad}
          disabled={!privacidad.datos}
        >
          <Lock size={18} aria-hidden />
          <span>
            <strong>Compartir mis fotos con mis profes</strong>
            <span className="texto-suave chico">
              {compartidas
                ? 'Las ven los profes que te armaron una rutina. Nadie más.'
                : 'Ahora solo las ves vos. Ni los profes ni la administración tienen acceso.'}
            </span>
          </span>
          <span className={`switch ${compartidas ? 'on' : ''}`} aria-hidden />
        </button>
      </Tarjeta>

      <div className="barra-acciones">
        <button className="btn btn-primario" onClick={() => setSubiendo(true)}>
          <Camera size={18} /> Subir foto
        </button>
        {(fotos.datos?.length ?? 0) >= 2 && (
          <button className="btn" onClick={() => setComparando(true)}>
            <Columns2 size={18} /> Comparar
          </button>
        )}
      </div>

      <Alerta>{fotos.error ?? privacidad.error ?? aviso}</Alerta>
      {fotos.cargando && !fotos.datos && <Cargando />}
      {fotos.datos && fotos.datos.length === 0 && (
        <Tarjeta>
          <Vacio>
            Sacate una foto de frente, de perfil y de espalda, con la misma luz y ropa cada vez. En unas semanas vas a poder compararlas.
          </Vacio>
        </Tarjeta>
      )}
      {porFecha.map(([dia, lista]) => (
        <section key={dia} className="grupo-fotos">
          <h2 className="titulo-grupo">{fecha(dia)}</h2>
          <ul className="grilla-fotos">
            {lista.map((f) => (
              <li key={f.id}>
                <button className="foto-miniatura" onClick={() => setViendo(f)} aria-label={`Ver foto de ${f.pose.toLowerCase()} del ${fecha(f.fecha)}`}>
                  <ImagenPrivada ruta={miEvolucionApi.rutaFoto(f.id, true)} alt="" />
                  <span className="foto-pose">{f.pose}</span>
                </button>
              </li>
            ))}
          </ul>
        </section>
      ))}

      {subiendo && (
        <SubirFotoModal
          onCerrar={() => setSubiendo(false)}
          onListo={() => {
            setSubiendo(false)
            fotos.recargar()
          }}
        />
      )}
      {viendo && (
        <VisorFoto
          foto={viendo}
          onCerrar={() => setViendo(null)}
          onBorrada={() => {
            setViendo(null)
            fotos.recargar()
          }}
        />
      )}
      {comparando && fotos.datos && <CompararFotos fotos={fotos.datos} ruta={(id) => miEvolucionApi.rutaFoto(id)} onCerrar={() => setComparando(false)} />}
    </>
  )
}

function SubirFotoModal({ onCerrar, onListo }: { onCerrar: () => void; onListo: () => void }) {
  const [archivo, setArchivo] = useState<File | null>(null)
  const [vista, setVista] = useState<string | null>(null)
  const [pose, setPose] = useState<PoseFoto>('Frente')
  const [dia, setDia] = useState(hoyISO())
  const [error, setError] = useState<string | null>(null)
  const [enviando, setEnviando] = useState(false)

  // Vista previa local (la foto todavía no salió del celular). Se libera al cambiarla o al cerrar.
  useEffect(() => () => {
    if (vista) URL.revokeObjectURL(vista)
  }, [vista])

  function elegir(f: File | undefined) {
    setError(null)
    if (!f) return
    if (f.size > MAXIMO_MB * 1024 * 1024) return setError(`La foto supera los ${MAXIMO_MB} MB.`)
    setArchivo(f)
    setVista(URL.createObjectURL(f))
  }

  async function enviar(e: FormEvent) {
    e.preventDefault()
    if (!archivo) return setError('Elegí una foto.')
    setEnviando(true)
    setError(null)
    try {
      await miEvolucionApi.subirFoto(archivo, pose, dia)
      onListo()
    } catch (err) {
      setError(mensajeError(err))
    } finally {
      setEnviando(false)
    }
  }

  return (
    <Modal titulo="Subir foto de progreso" onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <label className={`zona-archivo ${vista ? 'con-vista' : ''}`}>
          {vista ? <img src={vista} alt="Vista previa de la foto elegida" /> : <Camera size={28} aria-hidden />}
          <span>{archivo ? 'Cambiar foto' : 'Sacar o elegir una foto'}</span>
          <input type="file" accept="image/*" className="sr-only" onChange={(e) => elegir(e.target.files?.[0])} />
        </label>
        <fieldset className="campo">
          <legend className="campo-label">Pose</legend>
          <div className="chips">
            {poses.map((p) => (
              <button type="button" key={p} className={`chip ${p === pose ? 'on' : ''}`} aria-pressed={p === pose} onClick={() => setPose(p)}>
                {p}
              </button>
            ))}
          </div>
        </fieldset>
        <Campo label="Fecha">
          <input type="date" value={dia} max={hoyISO()} onChange={(e) => setDia(e.target.value)} required />
        </Campo>
        <p className="texto-suave chico">
          <Lock size={13} aria-hidden /> Se guarda privada. Le borramos la ubicación y los datos de la cámara antes de guardarla.
        </p>
        <Alerta>{error}</Alerta>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={enviando || !archivo}>
            {enviando ? 'Subiendo…' : 'Subir'}
          </button>
        </div>
      </form>
    </Modal>
  )
}

function VisorFoto({ foto, onCerrar, onBorrada }: { foto: Foto; onCerrar: () => void; onBorrada: () => void }) {
  const [error, setError] = useState<string | null>(null)

  async function borrar() {
    if (!confirm('¿Borrar esta foto? Se elimina definitivamente.')) return
    try {
      await miEvolucionApi.borrarFoto(foto.id)
      onBorrada()
    } catch (e) {
      setError(mensajeError(e))
    }
  }

  return (
    <Modal titulo={`${foto.pose} · ${fecha(foto.fecha)}`} onCerrar={onCerrar}>
      <ImagenPrivada ruta={miEvolucionApi.rutaFoto(foto.id)} alt={`Foto de ${foto.pose.toLowerCase()} del ${fecha(foto.fecha)}`} className="foto-grande" />
      <Alerta>{error}</Alerta>
      <div className="acciones-form">
        <button className="btn btn-peligro" onClick={borrar}>
          <Trash2 size={16} /> Borrar
        </button>
      </div>
    </Modal>
  )
}

/** Antes y después, lado a lado. Por defecto: la primera y la última foto de la misma pose. */
export function CompararFotos({ fotos, ruta, onCerrar }: { fotos: Foto[]; ruta: (id: number) => string; onCerrar: () => void }) {
  const ordenadas = [...fotos].sort((a, b) => a.fecha.localeCompare(b.fecha) || a.id - b.id)
  const ultima = ordenadas.at(-1)!
  const primeraMismaPose = ordenadas.find((f) => f.pose === ultima.pose && f.id !== ultima.id) ?? ordenadas[0]
  const [antes, setAntes] = useState(primeraMismaPose.id)
  const [despues, setDespues] = useState(ultima.id)
  const etiqueta = (f: Foto) => `${fecha(f.fecha)} · ${f.pose}`
  const fa = fotos.find((f) => f.id === antes)!
  const fd = fotos.find((f) => f.id === despues)!

  return (
    <Modal titulo="Comparar fotos" onCerrar={onCerrar}>
      <div className="comparar">
        {[
          { titulo: 'Antes', valor: antes, set: setAntes, foto: fa },
          { titulo: 'Después', valor: despues, set: setDespues, foto: fd },
        ].map((lado) => (
          <figure key={lado.titulo}>
            <select value={lado.valor} onChange={(e) => lado.set(Number(e.target.value))} aria-label={`Foto de ${lado.titulo.toLowerCase()}`}>
              {ordenadas.map((f) => (
                <option key={f.id} value={f.id}>
                  {etiqueta(f)}
                </option>
              ))}
            </select>
            <ImagenPrivada ruta={ruta(lado.foto.id)} alt={`${lado.titulo}: ${etiqueta(lado.foto)}`} />
            <figcaption>{lado.titulo}</figcaption>
          </figure>
        ))}
      </div>
    </Modal>
  )
}
