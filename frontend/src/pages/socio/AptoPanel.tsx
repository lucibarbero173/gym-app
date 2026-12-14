import { FileText, Upload } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { miEvolucionApi } from '../../api/evolucion'
import { abrirArchivoPrivado } from '../../utils/archivoPrivado'
import { Alerta, Badge, Campo, Cargando, Tarjeta } from '../../components/ui'
import { fecha, fechaHora, hoyISO, textoApto, textoCertificado, tonoApto } from '../../utils/formato'
import { mensajeError, useCarga } from '../../utils/useCarga'
import { ListaCertificados } from '../../components/ListaCertificados'

const MAXIMO_MB = 10

const explicacion = {
  SinCargar: 'Podés entrar igual, pero te lo vamos a pedir. Subilo y la administración lo revisa.',
  Vigente: 'Está todo en orden.',
  PorVencer: 'Vence pronto: cuando lo renueves, subí el nuevo.',
  Vencido: 'Con el apto vencido no vas a poder entrar al gimnasio. Subí uno nuevo.',
} as const

/** Apto físico del socio: estado, subida del certificado y su historial. */
export function AptoPanel() {
  const { datos: apto, error, cargando, setDatos } = useCarga(() => miEvolucionApi.apto(), [])
  const [archivo, setArchivo] = useState<File | null>(null)
  const [vencimiento, setVencimiento] = useState('')
  const [enviando, setEnviando] = useState(false)
  const [aviso, setAviso] = useState<{ tipo: 'ok' | 'error'; texto: string } | null>(null)

  async function enviar(e: FormEvent) {
    e.preventDefault()
    if (!archivo) return setAviso({ tipo: 'error', texto: 'Elegí el archivo del certificado.' })
    if (archivo.size > MAXIMO_MB * 1024 * 1024) return setAviso({ tipo: 'error', texto: `El archivo supera los ${MAXIMO_MB} MB.` })
    setEnviando(true)
    setAviso(null)
    try {
      setDatos(await miEvolucionApi.subirApto(archivo, vencimiento))
      setArchivo(null)
      setVencimiento('')
      setAviso({ tipo: 'ok', texto: 'Listo. La administración lo va a revisar.' })
    } catch (err) {
      setAviso({ tipo: 'error', texto: mensajeError(err) })
    } finally {
      setEnviando(false)
    }
  }

  async function ver(id: number) {
    try {
      await abrirArchivoPrivado(miEvolucionApi.rutaApto(id))
    } catch (err) {
      setAviso({ tipo: 'error', texto: mensajeError(err) })
    }
  }

  if (cargando && !apto) return <Cargando />
  if (!apto) return <Alerta>{error}</Alerta>

  const ultimo = apto.certificados[0]
  const rechazado = !apto.pendiente && ultimo?.estado === 'Rechazado' ? ultimo : null

  return (
    <>
      <Tarjeta titulo="Apto físico" acciones={<Badge tono={tonoApto[apto.situacion]}>{textoApto[apto.situacion]}</Badge>}>
        {apto.vencimiento && (
          <p className="dato-grande">
            Vence el <strong>{fecha(apto.vencimiento)}</strong>
          </p>
        )}
        <p className="texto-suave">{explicacion[apto.situacion]}</p>
        {apto.pendiente && (
          <Alerta tipo="info">
            Enviaste un certificado el {fechaHora(apto.pendiente.fechaSubida)} (vence el {fecha(apto.pendiente.vencimiento)}). Está{' '}
            {textoCertificado.Pendiente.toLowerCase()}.
          </Alerta>
        )}
        {rechazado && (
          <Alerta tipo="error">
            El último certificado que enviaste fue rechazado: {rechazado.motivoRechazo}. Subí uno nuevo.
          </Alerta>
        )}
      </Tarjeta>

      <Tarjeta titulo={apto.pendiente ? 'Reemplazar el certificado enviado' : 'Subir certificado'}>
        <form onSubmit={enviar}>
          <label className="zona-archivo zona-archivo-chica">
            {archivo ? <FileText size={22} aria-hidden /> : <Upload size={22} aria-hidden />}
            <span>{archivo ? archivo.name : 'Elegí el PDF o sacale una foto'}</span>
            <input type="file" accept="application/pdf,image/*" className="sr-only" onChange={(e) => setArchivo(e.target.files?.[0] ?? null)} />
          </label>
          <Campo label="¿Hasta cuándo vale?" ayuda="La fecha de vencimiento que figura en el certificado.">
            <input type="date" value={vencimiento} min={hoyISO()} onChange={(e) => setVencimiento(e.target.value)} required />
          </Campo>
          {aviso && <Alerta tipo={aviso.tipo}>{aviso.texto}</Alerta>}
          <div className="acciones-form">
            <button className="btn btn-primario" disabled={enviando || !archivo || !vencimiento}>
              {enviando ? 'Enviando…' : 'Enviar certificado'}
            </button>
          </div>
        </form>
      </Tarjeta>

      {apto.certificados.length > 0 && (
        <Tarjeta titulo="Certificados enviados">
          <ListaCertificados certificados={apto.certificados} onVer={ver} />
        </Tarjeta>
      )}
    </>
  )
}

