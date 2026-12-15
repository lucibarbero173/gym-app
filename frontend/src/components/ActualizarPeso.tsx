import { useState, type FormEvent } from 'react'
import { rutinasApi } from '../api/entrenamiento'
import type { SugerenciaCarga } from '../api/tipos'
import { kg } from '../utils/formato'
import { mensajeError } from '../utils/useCarga'
import { Alerta, Campo, Modal } from './ui'

/** Botón para que el profe suba el peso indicado sin entrar a editar la rutina. El peso se puede corregir antes de confirmar. */
export function ActualizarPeso({ sugerencia: s, socio, onGuardado }: { sugerencia: SugerenciaCarga; socio: string; onGuardado: () => void }) {
  const [abierto, setAbierto] = useState(false)
  return (
    <>
      <button type="button" className="btn btn-chico" onClick={() => setAbierto(true)} aria-label={`Actualizar ${s.ejercicio} de ${socio} a ${kg(s.pesoPropuesto)}`}>
        Actualizar a {kg(s.pesoPropuesto)}
      </button>
      {abierto && <Formulario sugerencia={s} socio={socio} onCerrar={() => setAbierto(false)} onGuardado={onGuardado} />}
    </>
  )
}

function Formulario({ sugerencia: s, socio, onCerrar, onGuardado }: { sugerencia: SugerenciaCarga; socio: string; onCerrar: () => void; onGuardado: () => void }) {
  const [peso, setPeso] = useState(String(s.pesoPropuesto))
  const [error, setError] = useState<string | null>(null)
  const [guardando, setGuardando] = useState(false)

  async function guardar(e: FormEvent) {
    e.preventDefault()
    setError(null)
    setGuardando(true)
    try {
      await rutinasApi.actualizarPeso(s.rutinaEjercicioId, Number(peso))
      onCerrar()
      onGuardado()
    } catch (err) {
      setError(mensajeError(err))
      setGuardando(false)
    }
  }

  return (
    <Modal titulo={s.ejercicio} onCerrar={onCerrar}>
      <form onSubmit={guardar}>
        <Alerta>{error}</Alerta>
        <p>
          {socio} viene completando todo con <strong>{kg(s.pesoActual)}</strong>.{' '}
          {s.pesoIndicado === null ? 'La rutina no tiene un peso indicado.' : <>En la rutina le indicaste <strong>{kg(s.pesoIndicado)}</strong>.</>}
        </p>
        <Campo label="Peso nuevo (kg) *" ayuda="La próxima vez que entrene va a arrancar con este peso.">
          <input type="number" inputMode="decimal" required min={0.25} max={1000} step="0.25" value={peso} onChange={(e) => setPeso(e.target.value)} />
        </Campo>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={guardando}>
            {guardando ? 'Guardando…' : 'Actualizar peso'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
