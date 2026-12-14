import { Medal, Pencil, Target } from 'lucide-react'
import { useState, type FormEvent } from 'react'
import { miEvolucionApi } from '../../api/evolucion'
import type { Objetivos } from '../../api/tipos'
import { Alerta, Campo, Modal, Tarjeta, Vacio } from '../../components/ui'
import { fecha, kg } from '../../utils/formato'
import { mensajeError } from '../../utils/useCarga'

/** Objetivos personales del socio: peso meta y días por semana, con su avance y los logros. */
export function TarjetaObjetivos({ objetivos, onCambio }: { objetivos: Objetivos; onCambio: (o: Objetivos) => void }) {
  const [editando, setEditando] = useState(false)
  const { peso, dias, logros } = objetivos
  const vacio = !peso && !dias

  return (
    <Tarjeta
      titulo="Mis objetivos"
      acciones={
        !vacio && (
          <button className="btn btn-chico" onClick={() => setEditando(true)}>
            <Pencil size={14} /> Editar
          </button>
        )
      }
    >
      {vacio && (
        <div className="objetivos-vacio">
          <Vacio>Fijate una meta: un peso al que querés llegar o cuántos días por semana querés entrenar.</Vacio>
          <button className="btn btn-primario" onClick={() => setEditando(true)}>
            <Target size={16} /> Elegir mis objetivos
          </button>
        </div>
      )}

      {peso && (
        <div className="objetivo">
          <div className="fila-entre">
            <strong>Llegar a {kg(peso.meta)}</strong>
            <span className="texto-suave">{peso.porcentaje}%</span>
          </div>
          <div
            className="barra-progreso"
            role="progressbar"
            aria-label={`Avance hacia ${kg(peso.meta)}`}
            aria-valuemin={0}
            aria-valuemax={100}
            aria-valuenow={peso.porcentaje}
          >
            <span style={{ width: `${peso.porcentaje}%` }} />
          </div>
          <p className="texto-suave chico">
            {peso.alcanzado
              ? `¡Lo lograste el ${fecha(peso.alcanzado)}!`
              : `Empezaste en ${kg(peso.inicial)}${peso.actual !== null ? ` · hoy ${kg(peso.actual)}` : ''}`}
          </p>
        </div>
      )}

      {dias && (
        <div className="objetivo">
          <div className="fila-entre">
            <strong>
              Entrenar {dias.meta} {dias.meta === 1 ? 'día' : 'días'} por semana
            </strong>
            <span className="texto-suave">
              {dias.estaSemana} de {dias.meta}
            </span>
          </div>
          <div className="puntos-semana" role="img" aria-label={`Esta semana entrenaste ${dias.estaSemana} de ${dias.meta} días`}>
            {Array.from({ length: dias.meta }, (_, i) => (
              <span key={i} className={i < dias.estaSemana ? 'lleno' : ''} />
            ))}
          </div>
          <p className="texto-suave chico">
            {dias.estaSemana >= dias.meta
              ? '¡Cumpliste la meta de esta semana! · '
              : `Te ${dias.meta - dias.estaSemana === 1 ? 'falta 1 día' : `faltan ${dias.meta - dias.estaSemana} días`} esta semana · `}
            {dias.semanasCumplidasMes} de {dias.semanasMes} {dias.semanasMes === 1 ? 'semana cumplida' : 'semanas cumplidas'} en el mes
          </p>
        </div>
      )}

      {logros.length > 0 && (
        <>
          <h3>Logros</h3>
          <ul className="lista-logros">
            {logros.slice(0, 4).map((l) => (
              <li key={l.descripcion + l.fecha}>
                <Medal size={18} aria-hidden />
                <span>{l.descripcion}</span>
                <span className="texto-suave chico">{fecha(l.fecha)}</span>
              </li>
            ))}
          </ul>
        </>
      )}

      {editando && (
        <ObjetivosModal
          objetivos={objetivos}
          onCerrar={() => setEditando(false)}
          onListo={(o) => {
            setEditando(false)
            onCambio(o)
          }}
        />
      )}
    </Tarjeta>
  )
}

function ObjetivosModal({ objetivos, onCerrar, onListo }: { objetivos: Objetivos; onCerrar: () => void; onListo: (o: Objetivos) => void }) {
  const [pesoMeta, setPesoMeta] = useState(objetivos.peso ? String(objetivos.peso.meta) : '')
  const [dias, setDias] = useState(objetivos.dias ? String(objetivos.dias.meta) : '')
  const [error, setError] = useState<string | null>(null)
  const [guardando, setGuardando] = useState(false)

  async function guardar(e: FormEvent) {
    e.preventDefault()
    setGuardando(true)
    setError(null)
    try {
      const meta = pesoMeta.trim() ? Number(pesoMeta.replace(',', '.')) : null
      onListo(await miEvolucionApi.guardarObjetivos(meta, dias ? Number(dias) : null))
    } catch (err) {
      setError(mensajeError(err))
    } finally {
      setGuardando(false)
    }
  }

  return (
    <Modal titulo="Mis objetivos" onCerrar={onCerrar}>
      <form onSubmit={guardar}>
        <Campo label="Peso al que querés llegar (kg)" ayuda="Dejalo vacío si no querés una meta de peso. Se compara con tu último peso cargado.">
          <input type="text" inputMode="decimal" value={pesoMeta} onChange={(e) => setPesoMeta(e.target.value)} placeholder="Ej.: 75" />
        </Campo>
        <Campo label="Días por semana que querés entrenar">
          <select value={dias} onChange={(e) => setDias(e.target.value)}>
            <option value="">Sin meta</option>
            {[1, 2, 3, 4, 5, 6, 7].map((n) => (
              <option key={n} value={n}>
                {n} {n === 1 ? 'día' : 'días'}
              </option>
            ))}
          </select>
        </Campo>
        <Alerta>{error}</Alerta>
        <div className="acciones-form">
          <button type="button" className="btn" onClick={onCerrar}>
            Cancelar
          </button>
          <button className="btn btn-primario" disabled={guardando}>
            {guardando ? 'Guardando…' : 'Guardar'}
          </button>
        </div>
      </form>
    </Modal>
  )
}
