/** Marca provisoria del gimnasio. */
export function Logo({ grande = false }: { grande?: boolean }) {
  return (
    <span className={`logo ${grande ? 'logo-grande' : ''}`} aria-label="Lua.Dev_ Fitness">
      <span className="logo-marca">
        Lua<span className="logo-punto">.</span>Dev<span className="logo-cursor">_</span>
      </span>
      <span className="logo-sub">Fitness</span>
    </span>
  )
}
