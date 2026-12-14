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

// ---------- Fase 6: dos series (agrupadas) y barras horizontales ----------

export interface PuntoDoble {
  etiqueta: string
  a: number
  b: number
}

function TooltipDoble({
  active,
  payload,
  label,
  nombres,
  formato,
  extra,
}: {
  active?: boolean
  payload?: { value: number; dataKey: string; payload: PuntoDoble }[]
  label?: string
  nombres: [string, string]
  formato: (v: number) => string
  extra?: (p: PuntoDoble) => string | null
}) {
  if (!active || !payload?.length) return null
  const p = payload[0].payload
  const linea = extra?.(p)
  return (
    <div className="grafico-tooltip">
      <span className="texto-suave">{label}</span>
      <span className="tooltip-serie"><i className="muestra serie-1" />{nombres[0]}: <strong>{formato(p.a)}</strong></span>
      <span className="tooltip-serie"><i className="muestra serie-2" />{nombres[1]}: <strong>{formato(p.b)}</strong></span>
      {linea && <span className="texto-suave">{linea}</span>}
    </div>
  )
}

/** Dos series comparables (misma unidad, un solo eje) en barras agrupadas, con leyenda y tabla. */
export function GraficoBarrasDoble({
  datos,
  nombres,
  formato,
  extra,
  enteros = false,
}: {
  datos: PuntoDoble[]
  nombres: [string, string]
  formato: (v: number) => string
  /** Una línea más en el tooltip (por ejemplo, el resultado del mes). */
  extra?: (p: PuntoDoble) => string | null
  enteros?: boolean
}) {
  const [ver, setVer] = useState(false)
  return (
    <>
      <div className="leyenda" aria-hidden>
        <span><i className="muestra serie-1" />{nombres[0]}</span>
        <span><i className="muestra serie-2" />{nombres[1]}</span>
      </div>
      <div className="grafico" role="img" aria-label={`${nombres[0]} y ${nombres[1]} por mes`}>
        <ResponsiveContainer width="100%" height={250}>
          <BarChart data={datos} margin={{ top: 8, right: 8, left: 0, bottom: 0 }} barGap={2} barCategoryGap="22%">
            <CartesianGrid vertical={false} stroke="var(--chart-grid)" />
            <XAxis dataKey="etiqueta" {...ejeProps} />
            <YAxis {...ejeProps} width={48} tickFormatter={ejeY} allowDecimals={!enteros} />
            <Tooltip cursor={{ fill: 'var(--chart-hover)' }} content={<TooltipDoble nombres={nombres} formato={formato} extra={extra} />} />
            <Bar dataKey="a" name={nombres[0]} fill="var(--serie-1)" radius={[4, 4, 0, 0]} maxBarSize={18} isAnimationActive={animar} />
            <Bar dataKey="b" name={nombres[1]} fill="var(--serie-2)" radius={[4, 4, 0, 0]} maxBarSize={18} isAnimationActive={animar} />
          </BarChart>
        </ResponsiveContainer>
      </div>
      <button className="btn-link btn-ver-tabla" onClick={() => setVer((v) => !v)} aria-expanded={ver}>
        {ver ? 'Ocultar tabla' : 'Ver como tabla'}
      </button>
      {ver && (
        <table className="tabla tabla-compacta">
          <thead>
            <tr>
              <th>Mes</th>
              <th>{nombres[0]}</th>
              <th>{nombres[1]}</th>
              {extra && <th />}
            </tr>
          </thead>
          <tbody>
            {datos.map((d) => (
              <tr key={d.etiqueta}>
                <td>{d.etiqueta}</td>
                <td>{formato(d.a)}</td>
                <td>{formato(d.b)}</td>
                {extra && <td className="texto-suave">{extra(d)}</td>}
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </>
  )
}

/** Ranking de una sola serie (por ejemplo, gastos por categoría): barras horizontales con el valor al lado. */
export function GraficoBarrasHorizontal({ datos, columna, formato }: { datos: Punto[]; columna: string; formato: (v: number) => string }) {
  const alto = Math.max(120, datos.length * 34 + 16)
  return (
    <>
      <div className="grafico" role="img" aria-label={columna}>
        <ResponsiveContainer width="100%" height={alto}>
          <BarChart data={datos} layout="vertical" margin={{ top: 4, right: 96, left: 0, bottom: 4 }} barCategoryGap={8}>
            <XAxis type="number" hide domain={[0, 'dataMax']} />
            <YAxis type="category" dataKey="etiqueta" {...ejeProps} width={110} />
            <Tooltip cursor={{ fill: 'var(--chart-hover)' }} content={<TooltipContenido formato={formato} />} />
            <Bar
              dataKey="valor"
              fill="var(--chart)"
              radius={[0, 4, 4, 0]}
              maxBarSize={20}
              isAnimationActive={animar}
              label={{ position: 'right', fill: 'var(--texto-2)', fontSize: 12, formatter: (v: unknown) => formato(Number(v)) }}
            />
          </BarChart>
        </ResponsiveContainer>
      </div>
      <TablaDatos datos={datos} columna={columna} formato={formato} eje="Categoría" />
    </>
  )
}
