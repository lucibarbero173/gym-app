import { useState, type FormEvent } from 'react'
import { equipamientoApi } from '../api/equipamiento'
import type { GravedadFalla } from '../api/tipos'
import { textoGravedad } from '../utils/equipamiento'
import { mensajeError } from '../utils/useCarga'
import { useEnvio } from '../utils/useEnvio'
import { Alerta, Campo, Modal } from './ui'

/** Reporte de una falla. Lo usan el admin y los profesores. */
export function ReportarFallaModal({
  equipo,
  onCerrar,
  onListo,
}: {
  equipo: { id: number; nombre: string; cantidad: number }
  onCerrar: () => void
  /** Si la falla se guardó pero la foto no, llega el aviso para mostrarlo. */
  onListo: (aviso?: string) => void
}) {
  const [descripcion, setDescripcion] = useState('')
  const [gravedad, setGravedad] = useState<GravedadFalla | null>(null)
  const [foto, setFoto] = useState<File | null>(null)
  const { error, enviando, ejecutar } = useEnvio()
  const esLote = equipo.cantidad > 1

  function enviar(e: FormEvent) {
    e.preventDefault()
    if (!gravedad) return
    ejecutar(async () => {
      const { id } = await equipamientoApi.reportarFalla(equipo.id, descripcion, gravedad)
      let aviso: string | undefined
      if (foto) {
        // La falla ya quedó reportada: si la foto falla no hay que volver a mandarla.
        try {
          await equipamientoApi.subirFotoFalla(id, foto)
        } catch (err) {
          aviso = `La falla quedó reportada, pero no se pudo subir la foto: ${mensajeError(err)}`
        }
      }
      onListo(aviso)
    })
  }

  return (
    <Modal titulo="Reportar una falla" onCerrar={onCerrar}>
      <form onSubmit={enviar}>
        <Alerta>{error}</Alerta>
        <p>
          <strong>{equipo.nombre}</strong>
        </p>
        <Campo label="¿Qué le pasa? *">
          <textarea
            required
            rows={3}
            maxLength={500}
            value={descripcion}
            onChange={(e) => setDescripcion(e.target.value)}
            placeholder={esLote ? 'Por ejemplo, hay 2 con la funda rota' : 'Por ejemplo, se frena de golpe'}
          />
        </Campo>
        <fieldset className="opciones-gravedad">
          <legend className="campo-label">{esLote ? '¿Se pueden usar las que fallan? *' : '¿Se puede usar? *'}</legend>
          {(['Leve', 'Grave'] as const).map((g) => (
            <label key={g} className={gravedad === g ? 'elegida' : ''}>
              <input type="radio" name="gravedad" required checked={gravedad === g} onChange={() => setGravedad(g)} />
              {textoGravedad[g]}
            </label>
          ))}
        </fieldset>
        {gravedad === 'Grave' && !esLote && <p className="texto-suave texto-chico">El equipo va a figurar fuera de servicio hasta que se repare.</p>}
        <Campo label="Foto" ayuda="Opcional.">
          <input type="file" accept="image/*" onChange={(e) => setFoto(e.target.files?.[0] ?? null)} />
        </Campo>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={enviando || !descripcion.trim() || !gravedad}>
            {enviando ? 'Enviando…' : 'Reportar'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
