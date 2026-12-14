import { useState } from 'react'
import { Link } from 'react-router'
import { intelligenceApi } from '../../api/negocio'
import type { NivelRiesgo, RiesgoSocio } from '../../api/tipos'
import { Alerta, Badge, Cargando, PageHeader, Vacio } from '../../components/ui'
import { fecha } from '../../utils/formato'
import { useCarga } from '../../utils/useCarga'

const tonoNivel = { Alto: 'error', Medio: 'aviso', Bajo: 'neutro' } as const

export function BadgeRiesgo({ r }: { r: Pick<RiesgoSocio, 'nivel' | 'puntaje'> }) {
  return (
    <Badge tono={tonoNivel[r.nivel]}>
      Riesgo {r.nivel.toLowerCase()} · {r.puntaje}
    </Badge>
  )
}

/** Socios en riesgo de abandono, con los motivos de cada puntaje. */
export function Riesgo() {
  const { datos, error, cargando } = useCarga(() => intelligenceApi.riesgo(), [])
  const [nivel, setNivel] = useState<NivelRiesgo | 'Todos'>('Todos')
  const enRiesgo = datos?.filter((r) => r.nivel !== 'Bajo') ?? []
  const visibles = nivel === 'Todos' ? enRiesgo : enRiesgo.filter((r) => r.nivel === nivel)
  const cantidad = (n: NivelRiesgo) => enRiesgo.filter((r) => r.nivel === n).length

  return (
    <>
      <PageHeader
        titulo="Riesgo de abandono"
        subtitulo="Puntaje de 0 a 100 calculado con reglas: días sin venir, caída de la frecuencia, cuota sin renovar, deuda y socios nuevos que vienen poco."
      />
      <div className="filtros">
        {(['Todos', 'Alto', 'Medio'] as const).map((n) => (
          <button key={n} className={`chip ${nivel === n ? 'on' : ''}`} onClick={() => setNivel(n)} aria-pressed={nivel === n}>
            {n === 'Todos' ? `Todos (${enRiesgo.length})` : `${n} (${cantidad(n)})`}
          </button>
        ))}
        {datos && <span className="texto-suave texto-chico">{datos.length} socios evaluados (activos, con cuota vigente o vencida hace poco)</span>}
      </div>
      <Alerta>{error}</Alerta>
      {cargando && <Cargando />}
      {datos && visibles.length === 0 && <Vacio>No hay socios en riesgo {nivel === 'Todos' ? 'medio ni alto' : nivel.toLowerCase()}. 👏</Vacio>}
      {visibles.length > 0 && (
        <div className="tabla-contenedor">
          <table className="tabla">
            <thead>
              <tr>
                <th>Socio</th>
                <th>Riesgo</th>
                <th>Motivos</th>
                <th className="ocultar-movil">Última visita</th>
                <th className="ocultar-movil numero">Visitas por semana</th>
              </tr>
            </thead>
            <tbody>
              {visibles.map((r) => (
                <tr key={r.socioId}>
                  <td>
                    <Link to={`/admin/socios/${r.socioId}`}>{r.nombre}</Link>
                    {r.riesgoAltoDesde && <div className="texto-suave texto-chico">En riesgo alto desde el {fecha(r.riesgoAltoDesde)}</div>}
                  </td>
                  <td className="sin-salto">
                    <BadgeRiesgo r={r} />
                  </td>
                  <td>
                    <ul className="lista-motivos">
                      {r.motivos.map((m) => (
                        <li key={m}>{m}</li>
                      ))}
                    </ul>
                  </td>
                  <td className="ocultar-movil sin-salto">{r.ultimaVisita ? fecha(r.ultimaVisita) : 'Nunca'}</td>
                  <td className="ocultar-movil numero">
                    {r.visitasSemanaActual.toLocaleString('es-AR')}
                    <div className="texto-suave texto-chico">antes {r.visitasSemanaAnterior.toLocaleString('es-AR')}</div>
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </>
  )
}
