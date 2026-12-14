import { useState } from 'react'
import { Bar, BarChart, CartesianGrid, Line, LineChart, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'

/**
 * Gráficos de una sola serie (sin leyenda: el título dice qué se grafica).
 * Colores por variables CSS para que cambien con el tema: --chart (serie), --chart-grid, --chart-texto.
 */

interface Punto {
  etiqueta: string
  valor: number
}

// Sin animación de entrada si el sistema pide reducir movimiento.
const animar = !window.matchMedia('(prefers-reduced-motion: reduce)').matches

const compacto = new Intl.NumberFormat('es-AR', { notation: 'compact', maximumFractionDigits: 1 })
const ejeY = (v: number) => (Math.abs(v) >= 10000 ? compacto.format(v) : v.toLocaleString('es-AR'))

const ejeProps = {
  tickLine: false,
  axisLine: false,
  tick: { fill: 'var(--chart-texto)', fontSize: 12 },
} as const

function TooltipContenido({
  active,
  payload,
  label,
  formato,
}: {
  active?: boolean
  payload?: { value: number }[]
  label?: string
  formato: (v: number) => string
}) {
  if (!active || !payload?.length) return null
  return (
    <div className="grafico-tooltip">
      <span className="texto-suave">{label}</span>
      <strong>{formato(payload[0].value)}</strong>
    </div>
  )
}

function TablaDatos({ datos, columna, formato, eje = 'Mes' }: { datos: Punto[]; columna: string; formato: (v: number) => string; eje?: string }) {
  const [ver, setVer] = useState(false)
  return (
    <>
      <button className="btn-link btn-ver-tabla" onClick={() => setVer((v) => !v)} aria-expanded={ver}>
        {ver ? 'Ocultar tabla' : 'Ver como tabla'}
      </button>
      {ver && (
        <table className="tabla tabla-compacta">
          <thead>
            <tr>
              <th>{eje}</th>
              <th>{columna}</th>
            </tr>
          </thead>
          <tbody>
            {datos.map((d) => (
              <tr key={d.etiqueta}>
                <td>{d.etiqueta}</td>
                <td>{formato(d.valor)}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  )
}

export function GraficoBarras({ datos, columna, formato }: { datos: Punto[]; columna: string; formato: (v: number) => string }) {
  return (
    <>
      <div className="grafico" role="img" aria-label={`${columna} por mes`}>
        <ResponsiveContainer width="100%" height={240}>
          <BarChart data={datos} margin={{ top: 8, right: 8, left: 0, bottom: 0 }}>
            <CartesianGrid vertical={false} stroke="var(--chart-grid)" />
            <XAxis dataKey="etiqueta" {...ejeProps} />
            <YAxis {...ejeProps} width={48} tickFormatter={ejeY} allowDecimals={false} />
            <Tooltip cursor={{ fill: 'var(--chart-hover)' }} content={<TooltipContenido formato={formato} />} />
            <Bar dataKey="valor" fill="var(--chart)" radius={[4, 4, 0, 0]} maxBarSize={24} isAnimationActive={animar} />
          </BarChart>
        </ResponsiveContainer>
      </div>
      <TablaDatos datos={datos} columna={columna} formato={formato} />
    </>
  )
}

export function GraficoLinea({
  datos,
  columna,
  formato,
  eje = 'Mes',
  decimales = false,
}: {
  datos: Punto[]
  columna: string
  formato: (v: number) => string
  /** Qué representa el eje X (para la tabla y la descripción accesible). */
  eje?: string
  decimales?: boolean
}) {
  return (
    <>
      <div className="grafico" role="img" aria-label={`${columna} por ${eje.toLowerCase()}`}>
        <ResponsiveContainer width="100%" height={240}>
          <LineChart data={datos} margin={{ top: 8, right: 16, left: 0, bottom: 0 }}>
            <CartesianGrid vertical={false} stroke="var(--chart-grid)" />
            <XAxis dataKey="etiqueta" {...ejeProps} tickMargin={8} padding={{ left: 12, right: 12 }} />
            <YAxis {...ejeProps} width={48} tickFormatter={ejeY} allowDecimals={decimales} domain={['auto', 'auto']} />
            <Tooltip
              cursor={{ stroke: 'var(--chart-texto)', strokeWidth: 1 }}
              content={<TooltipContenido formato={formato} />}
            />
            <Line
              type="monotone"
              dataKey="valor"
              stroke="var(--chart)"
              strokeWidth={2}
              strokeLinecap="round"
              strokeLinejoin="round"
              isAnimationActive={animar}
              dot={{ r: 4, fill: 'var(--chart)', stroke: 'var(--surface)', strokeWidth: 2 }}
              activeDot={{ r: 6, fill: 'var(--chart)', stroke: 'var(--surface)', strokeWidth: 2 }}
            />
          </LineChart>
        </ResponsiveContainer>
      </div>
      <TablaDatos datos={datos} columna={columna} formato={formato} eje={eje} />
    </>
  )
}
