import { useState } from 'react'
import { profesoresApi, profesorApi } from '../api/entrenamiento'
import type { Horario } from '../api/tipos'
import { useAuth } from '../auth/useAuth'
import { EditorHorarios, GrillaHorarios } from '../components/Horarios'
import { Alerta, Cargando, PageHeader, Tarjeta } from '../components/ui'
import { mensajeError, useCarga } from '../utils/useCarga'

/** Grilla semanal de profesores. El profesor además edita sus propias franjas. */
export function Horarios() {
  const { usuario } = useAuth()
  const esProfesor = usuario?.rol === 'Profesor'
  const grilla = useCarga(() => profesoresApi.horarios(), [])

  return (
    <>
      <PageHeader titulo="Horarios" subtitulo="Quién está en el gimnasio cada día" />
      {esProfesor && <MisHorarios onGuardado={grilla.recargar} />}
      <Tarjeta titulo="Semana del equipo">
        <Alerta>{grilla.error}</Alerta>
        {grilla.cargando && !grilla.datos && <Cargando />}
        {grilla.datos && <GrillaHorarios franjas={grilla.datos} />}
      </Tarjeta>
    </>
  )
}

function MisHorarios({ onGuardado }: { onGuardado: () => void }) {
  const [horarios, setHorarios] = useState<Horario[] | null>(null)
  const perfil = useCarga(async () => {
    const p = await profesorApi.perfil()
    setHorarios(p.horarios)
    return p
  }, [])
  const [aviso, setAviso] = useState<{ tipo: 'ok' | 'error'; texto: string } | null>(null)
  const [enviando, setEnviando] = useState(false)

  async function guardar(e: React.FormEvent) {
    e.preventDefault()
    if (!horarios) return
    setAviso(null)
    setEnviando(true)
    try {
      const p = await profesorApi.guardarHorarios(horarios)
      setHorarios(p.horarios)
      setAviso({ tipo: 'ok', texto: 'Tus horarios quedaron guardados.' })
      onGuardado()
    } catch (err) {
      setAviso({ tipo: 'error', texto: mensajeError(err) })
    } finally {
      setEnviando(false)
    }
  }

  return (
    <Tarjeta titulo="Mis horarios" subtitulo="Los días y horas en que estás en el gimnasio">
      <Alerta>{perfil.error}</Alerta>
      {!horarios && !perfil.error && <Cargando />}
      {horarios && (
        <form onSubmit={guardar}>
          <EditorHorarios horarios={horarios} onChange={setHorarios} />
          {aviso && <Alerta tipo={aviso.tipo}>{aviso.texto}</Alerta>}
          <div className="acciones-form">
            <button className="btn btn-primario" disabled={enviando}>
              {enviando ? 'Guardando…' : 'Guardar mis horarios'}
            </button>
          </div>
        </form>
      )}
    </Tarjeta>
  )
}
