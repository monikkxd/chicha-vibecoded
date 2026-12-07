-- Palatro: genera todo el arte en pixel art con Aseprite (estilo v2).
-- Uso: powershell -ExecutionPolicy Bypass -File Art/Scripts/build_art.ps1
--
-- Estilo v2 (inspirado en el pixel art moderno y detallado):
--   * resolución doble que la v1: en Unity 1 píxel del sprite = 2 unidades de UI (50 px/u)
--   * rampas de color con cambio de tono: luces hacia el amarillo, sombras hacia el morado
--   * luz desde arriba a la izquierda; volumen con sombreado de esfera posterizado
--   * contorno de color selectivo (más suave en el lado de la luz) y sin negro puro
-- La versión anterior está en Art/Scripts/legacy/build_art_v1.lua.

local out = app.params.out
local src = app.params.src
assert(out and src, "Faltan los parámetros out y src")

-- ==================================================================
-- PALETA
-- ==================================================================

local function hex(h, a)
  return app.pixelColor.rgba(tonumber(h:sub(1, 2), 16), tonumber(h:sub(3, 4), 16), tonumber(h:sub(5, 6), 16), a or 255)
end

local function ramp(list)
  local r = {}
  for i, h in ipairs(list) do r[i] = hex(h) end
  return r
end

local INK = hex("2b2140")      -- "negro" morado de los contornos
local INK_SOFT = hex("4a3a5e") -- contorno del lado de la luz
local WHITE = hex("ffffff")
local CLEAR = app.pixelColor.rgba(0, 0, 0, 0)

-- Rampas: índice 1 = luz, el último = sombra más profunda.
local R = {
  paper  = ramp({ "fffaf0", "f6ecd6", "e8d8b8", "c9b493", "9c8a76" }),
  cork   = ramp({ "e8bb8f", "cf9566", "ad6f4a", "84503c", "5a3540" }),
  wood   = ramp({ "a8704e", "8a5a44", "6b4234", "4f2f2c", "35202a" }),
  leather= ramp({ "d9965f", "b87346", "8f5238", "643633", "42232f" }),
  skin   = ramp({ "ffe6cc", "f9c49e", "de9575", "ad6660" }),
  hair   = ramp({ "a8704e", "7a4a3c", "523038", "35202e" }),
  suit   = ramp({ "c3cbe0", "8f9bbd", "616d96", "3f4670", "282b4a" }),
  red    = ramp({ "ff9a85", "e8524a", "b33045", "7a1f3f" }),
  tech   = ramp({ "b8e4ff", "6fb3f5", "3f7ad6", "2c4fa0", "1f2c66" }),
  purple = ramp({ "f2c2ff", "c98aeb", "9a5ccf", "6b3a9e", "45266e" }),
  orange = ramp({ "ffe0b0", "ffb35c", "e8862e", "b85a2a", "7f3a2e" }),
  green  = ramp({ "d8f5b0", "9fdc80", "5fb86a", "3d8a5a", "285e4e" }),
  gold   = ramp({ "fff3a8", "f5c84c", "d0903a", "94582e" }),
  metal  = ramp({ "f0f4f8", "c4cdd8", "8a96a8", "5a6478", "3a3f55" }),
  yellow = ramp({ "fffbd0", "f7e26b", "e8c84e", "c9a43a", "8f6e2a" }),
  bulb   = ramp({ "fffbe0", "fff0a0", "f5d060", "d8a040", "a8702e" }),
  ceramic= ramp({ "ffffff", "eef0f6", "cfd3e0", "a5a9c0", "6e6f8f" }),
  tyre   = ramp({ "6e6f8f", "4a4a66", "33334a", "222233" }),
  beer   = ramp({ "ffe9a0", "f7c548", "e0952e", "b0662a" }),
  -- grises para sprites que se tiñen en Unity (multiplican por el color del sector)
  grey   = ramp({ "ffffff", "e6e6e6", "c8c8c8", "a0a0a0", "787878" }),
}

-- Luz desde arriba a la izquierda y un poco de frente.
local LX, LY, LZ = -0.55, -0.65, 0.52
do local n = math.sqrt(LX * LX + LY * LY + LZ * LZ); LX, LY, LZ = LX / n, LY / n, LZ / n end

-- ==================================================================
-- HERRAMIENTAS
-- ==================================================================

local function new(w, h)
  local spr = Sprite(w, h, ColorMode.RGB)
  return spr, spr.cels[1].image
end

local function save(spr, name)
  spr:saveAs(src .. "/" .. name .. ".aseprite")
  spr:saveCopyAs(out .. "/" .. name .. ".png")
  spr:close()
end

local function px(img, x, y, c)
  if x >= 0 and y >= 0 and x < img.width and y < img.height then img:drawPixel(x, y, c) end
end

-- Máscaras: m[y][x] = true
local function mask()
  return setmetatable({}, { __index = function(t, k) local row = {}; rawset(t, k, row); return row end })
end
local function has(m, x, y) return rawget(m, y) ~= nil and m[y][x] == true end
local function each(m, fn)
  for y, row in pairs(m) do for x, v in pairs(row) do if v then fn(x, y) end end end
end
local function union(...)
  local u = mask()
  for _, m in ipairs({ ... }) do each(m, function(x, y) u[y][x] = true end) end
  return u
end
local function subtract(a, b)
  each(b, function(x, y) if has(a, x, y) then a[y][x] = nil end end)
  return a
end
local function copy(m) return union(m) end

local function rect(m, x0, y0, x1, y1)
  for y = y0, y1 do for x = x0, x1 do m[y][x] = true end end
  return m
end

local function rrect(m, x0, y0, x1, y1, r)
  for y = y0, y1 do for x = x0, x1 do
    local dx = math.max(x0 + r - x, 0, x - (x1 - r))
    local dy = math.max(y0 + r - y, 0, y - (y1 - r))
    if dx * dx + dy * dy <= r * r + r * 0.6 then m[y][x] = true end
  end end
  return m
end

local function ellipse(m, cx, cy, rx, ry)
  for y = math.floor(cy - ry) - 1, math.ceil(cy + ry) + 1 do
    for x = math.floor(cx - rx) - 1, math.ceil(cx + rx) + 1 do
      local dx, dy = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
      if dx * dx + dy * dy <= 1 then m[y][x] = true end
    end
  end
  return m
end

local function circle(m, cx, cy, r) return ellipse(m, cx, cy, r, r) end

-- Polígono por regla par-impar sobre el centro de cada píxel.
local function poly(m, pts)
  local minx, miny, maxx, maxy = 1e9, 1e9, -1e9, -1e9
  for _, p in ipairs(pts) do
    minx = math.min(minx, p[1]); maxx = math.max(maxx, p[1])
    miny = math.min(miny, p[2]); maxy = math.max(maxy, p[2])
  end
  for y = math.floor(miny), math.ceil(maxy) do
    for x = math.floor(minx), math.ceil(maxx) do
      local cx, cy, inside = x + 0.5, y + 0.5, false
      local j = #pts
      for i = 1, #pts do
        local xi, yi, xj, yj = pts[i][1], pts[i][2], pts[j][1], pts[j][2]
        if ((yi > cy) ~= (yj > cy)) and (cx < (xj - xi) * (cy - yi) / (yj - yi) + xi) then inside = not inside end
        j = i
      end
      if inside then m[y][x] = true end
    end
  end
  return m
end

-- Línea gruesa: círculos estampados a lo largo del segmento.
local function line(m, x0, y0, x1, y1, w)
  local steps = math.max(1, math.ceil(math.max(math.abs(x1 - x0), math.abs(y1 - y0)) * 2))
  for i = 0, steps do
    local t = i / steps
    circle(m, x0 + (x1 - x0) * t + 0.5, y0 + (y1 - y0) * t + 0.5, w / 2)
  end
  return m
end

local function fill(img, m, c) each(m, function(x, y) px(img, x, y, c) end) end

-- Sombreado de esfera posterizado. bias > 0 aclara (caras, objetos suaves).
local function shadeSphere(img, m, rmp, cx, cy, r, bias)
  each(m, function(x, y)
    local nx, ny = (x + 0.5 - cx) / r, (y + 0.5 - cy) / r
    local nz = math.sqrt(math.max(0, 1 - nx * nx - ny * ny))
    local i = nx * LX + ny * LY + nz * LZ + (bias or 0)
    local idx
    if i > 0.82 then idx = 1 elseif i > 0.55 then idx = 2 elseif i > 0.22 then idx = 3 elseif i > -0.1 then idx = 4 else idx = 5 end
    px(img, x, y, rmp[math.min(idx, #rmp)])
  end)
end

-- Sombreado "de caja": tono base, canto de luz arriba/izquierda y sombra abajo/derecha.
local function shadeBox(img, m, rmp, base, shadowWidth)
  base = base or 2
  shadowWidth = shadowWidth or 1
  local light, dark = rmp[math.max(1, base - 1)], rmp[math.min(#rmp, base + 1)]
  each(m, function(x, y)
    local c = rmp[base]
    if not has(m, x, y + 1) or not has(m, x + 1, y) then c = dark
    elseif shadowWidth > 1 and (not has(m, x, y + shadowWidth) or not has(m, x + shadowWidth, y)) then c = dark
    elseif not has(m, x, y - 1) or not has(m, x - 1, y) then c = light end
    px(img, x, y, c)
  end)
end

-- Contorno selectivo de 1 px alrededor de la máscara (4 vecinos).
local function outline(img, m, dark, soft)
  soft = soft or dark
  local done = {}
  each(m, function(x, y)
    for _, d in ipairs({ { 0, -1 }, { -1, 0 }, { 1, 0 }, { 0, 1 } }) do
      local ox, oy = x + d[1], y + d[2]
      local key = ox * 4096 + oy
      if not has(m, ox, oy) and not done[key] then
        done[key] = true
        local litSide = has(m, ox + 1, oy) or has(m, ox, oy + 1)
        px(img, ox, oy, litSide and soft or dark)
      end
    end
  end)
end

local SHADOW = app.pixelColor.rgba(43, 33, 64, 85)
local function dropShadow(img, m, dx, dy, c)
  each(m, function(x, y) px(img, x + dx, y + dy, c or SHADOW) end)
end

local function glow(img, cx, cy, r, rgb, alpha)
  local m = circle(mask(), cx, cy, r)
  each(m, function(x, y)
    local d = math.sqrt((x + 0.5 - cx) ^ 2 + (y + 0.5 - cy) ^ 2) / r
    local a = math.floor(alpha * (1 - d))
    if a > 0 then px(img, x, y, app.pixelColor.rgba(rgb[1], rgb[2], rgb[3], a)) end
  end)
end

-- Icono de 32x32: crea el sprite, llama a draw(img) y lo guarda.
local function icon(name, draw, size)
  local spr, img = new(size or 32, size or 32)
  draw(img)
  save(spr, name)
end

-- ==================================================================
-- FUENTE DE MAPA DE BITS 5x7 (logo, sellos y letras de los iconos)
-- ==================================================================

local FONT = {
  P = { "####.", "#...#", "#...#", "####.", "#....", "#....", "#...." },
  A = { ".###.", "#...#", "#...#", "#####", "#...#", "#...#", "#...#" },
  L = { "#....", "#....", "#....", "#....", "#....", "#....", "#####" },
  T = { "#####", "..#..", "..#..", "..#..", "..#..", "..#..", "..#.." },
  R = { "####.", "#...#", "#...#", "####.", "#.#..", "#..#.", "#...#" },
  O = { ".###.", "#...#", "#...#", "#...#", "#...#", "#...#", ".###." },
  C = { ".####", "#....", "#....", "#....", "#....", "#....", ".####" },
  N = { "#...#", "##..#", "#.#.#", "#.#.#", "#..##", "#...#", "#...#" },
  D = { "####.", "#...#", "#...#", "#...#", "#...#", "#...#", "####." },
  S = { ".####", "#....", "#....", ".###.", "....#", "....#", "####." },
  B = { "####.", "#...#", "#...#", "####.", "#...#", "#...#", "####." },
  ["1"] = { "..#..", ".##..", "..#..", "..#..", "..#..", "..#..", ".###." },
  ["9"] = { ".###.", "#...#", "#...#", ".####", "....#", "...#.", ".##.." },
  ["?"] = { ".###.", "#...#", "....#", "...#.", "..#..", ".....", "..#.." },
}

local function textMask(text, scale, spacing, ox, oy)
  local m = mask()
  local w = #text * (5 * scale + spacing) - spacing
  for i = 1, #text do
    local glyph = FONT[text:sub(i, i)]
    assert(glyph, "Falta la letra " .. text:sub(i, i))
    local gx0 = (ox or 0) + (i - 1) * (5 * scale + spacing)
    for gy = 1, 7 do for gx = 1, 5 do
      if glyph[gy]:sub(gx, gx) == "#" then
        rect(m, gx0 + (gx - 1) * scale, (oy or 0) + (gy - 1) * scale,
                gx0 + gx * scale - 1, (oy or 0) + gy * scale - 1)
      end
    end end
  end
  return m, w, 7 * scale
end

-- ==================================================================
-- 9-SLICES Y FONDOS (bordes en PixelArtImporter.cs)
-- ==================================================================

-- Ficha de papel de las cartas (48x64, borde 12).
do
  local spr, img = new(48, 64)
  local m = rrect(mask(), 1, 1, 44, 60, 5)
  dropShadow(img, m, 1, 2)
  local P = R.paper
  each(m, function(x, y)
    local c = P[2]
    if not has(m, x, y + 1) or not has(m, x + 1, y) then c = P[4]
    elseif not has(m, x, y + 2) or not has(m, x + 2, y) then c = P[3]
    elseif not has(m, x, y - 1) or not has(m, x - 1, y) then c = P[1] end
    px(img, x, y, c)
  end)
  outline(img, m, P[5], P[4])
  save(spr, "card_paper")
end

-- Franja para teñir con el color del sector (16x16, borde 4): gris con brillo y sombra.
do
  local spr, img = new(16, 16)
  local G = R.grey
  for y = 0, 15 do for x = 0, 15 do
    local c = G[2]
    if y == 0 then c = G[3] elseif y == 1 then c = G[1] elseif y >= 14 then c = G[4] elseif y >= 12 then c = G[3] end
    if x == 0 or x == 15 then c = G[4] end
    px(img, x, y, c)
  end end
  save(spr, "band")
end

-- Etiqueta redondeada para teñir (16x16, borde 6).
do
  local spr, img = new(16, 16)
  local G = R.grey
  local m = rrect(mask(), 1, 1, 14, 14, 5)
  each(m, function(x, y)
    local c = G[2]
    if not has(m, x, y - 1) or not has(m, x, y - 2) then c = G[1]
    elseif not has(m, x, y + 1) then c = G[4]
    elseif not has(m, x, y + 2) or not has(m, x, y + 3) then c = G[3] end
    px(img, x, y, c)
  end)
  outline(img, m, G[5], G[4])
  save(spr, "tag")
end

-- Botón para teñir (32x32, borde 10): cara clara, brillo arriba y labio inferior.
do
  local spr, img = new(32, 32)
  local G = R.grey
  local m = rrect(mask(), 1, 1, 30, 30, 4)
  each(m, function(x, y)
    local c = G[2]
    if y >= 26 then c = (not has(m, x, y + 1)) and G[5] or G[4]
    elseif y == 25 then c = G[3]
    elseif not has(m, x, y - 1) or not has(m, x, y - 2) then c = G[1]
    elseif not has(m, x - 1, y) then c = G[1]
    elseif not has(m, x + 1, y) then c = G[3] end
    px(img, x, y, c)
  end)
  outline(img, m, INK, INK_SOFT)
  save(spr, "button")
end

-- Hueco abierto del CV (32x32, borde 8): papel translúcido con borde punteado.
do
  local spr, img = new(32, 32)
  local m = rrect(mask(), 1, 1, 30, 30, 3)
  fill(img, m, hex("f6ecd6", 140))
  local ink = hex("4a3a5e", 200)
  local done = {}
  each(m, function(x, y)
    for _, d in ipairs({ { 0, -1 }, { -1, 0 }, { 1, 0 }, { 0, 1 } }) do
      local ox, oy = x + d[1], y + d[2]
      if not has(m, ox, oy) and not done[ox * 64 + oy] then
        done[ox * 64 + oy] = true
        if ((ox + oy) // 3) % 2 == 0 then px(img, ox, oy, ink) end
      end
    end
  end)
  save(spr, "slot_open")
end

-- Hueco cerrado (16x16, en mosaico): rayado con relieve.
do
  local spr, img = new(16, 16)
  for y = 0, 15 do for x = 0, 15 do
    local k = (x + y) % 8
    local c = hex("2b2140", 150)
    if k == 0 then c = hex("6e5f86", 170) elseif k == 1 then c = hex("54476e", 165) elseif k == 7 then c = hex("1e1730", 170) end
    px(img, x, y, c)
  end end
  save(spr, "slot_closed")
end

-- Corcho (48x48, mosaico sin costuras): grumos agrupados con luz.
do
  local N = 48
  local spr, img = new(N, N)
  local C = R.cork
  for y = 0, N - 1 do for x = 0, N - 1 do img:drawPixel(x, y, C[2]) end end
  local function wp(x, y, c) img:drawPixel(x % N, y % N, c) end
  math.randomseed(42)
  for i = 1, 90 do
    local cx, cy = math.random(0, N - 1), math.random(0, N - 1)
    local r = 0.7 + math.random() * 1.4
    local dark = math.random() < 0.62
    for y = math.floor(cy - r) - 1, math.ceil(cy + r) + 1 do
      for x = math.floor(cx - r) - 1, math.ceil(cx + r) + 1 do
        local dx, dy = x + 0.5 - cx, y + 0.5 - cy
        if dx * dx + dy * dy <= r * r then
          local lit = dx + dy < -0.6
          if dark then wp(x, y, lit and C[3] or C[4]) else wp(x, y, lit and C[1] or C[2]) end
        end
      end
    end
    if dark and r > 1.4 then wp(cx + 1, cy + 1, C[5]) end
  end
  for i = 1, 25 do local x, y = math.random(0, N - 1), math.random(0, N - 1); wp(x, y, C[1]); wp(x + 1, y, C[1]) end
  save(spr, "cork")
end

-- Panel de madera oscura (32x32, borde 8): bisel claro arriba/izquierda, oscuro abajo/derecha.
do
  local spr, img = new(32, 32)
  local W = R.wood
  local m = rrect(mask(), 1, 1, 30, 30, 3)
  each(m, function(x, y)
    local c = W[4]
    local top = not has(m, x, y - 1) or not has(m, x - 1, y)
    local top2 = not has(m, x, y - 2) or not has(m, x - 2, y)
    local bot = not has(m, x, y + 1) or not has(m, x + 1, y)
    local bot2 = not has(m, x, y + 2) or not has(m, x + 2, y)
    if bot then c = W[5] elseif bot2 then c = W[5] elseif top then c = W[2] elseif top2 then c = W[3] end
    px(img, x, y, c)
  end)
  outline(img, m, INK, INK)
  save(spr, "panel_dark")
end

-- Marco de certificado para los jokers (48x48, borde 12): pergamino con doble filete dorado.
do
  local spr, img = new(48, 48)
  local P, G = R.paper, R.gold
  local m = rrect(mask(), 1, 1, 45, 45, 3)
  dropShadow(img, m, 1, 2)
  fill(img, m, P[2])
  -- marco dorado exterior de 3 px con luz y sombra
  each(m, function(x, y)
    local edge = math.min(x - 1, y - 1, 45 - x, 45 - y)
    if edge <= 2 then
      local lit = (x - 1) < (45 - x) and (y - 1) < (45 - y)
      local c = (edge == 0) and (lit and G[2] or G[3]) or (edge == 1 and G[2] or G[3])
      if (x + y > 46) and edge <= 1 then c = G[3] end
      px(img, x, y, c)
    end
  end)
  -- filete interior
  for i = 6, 40 do px(img, i, 6, G[3]); px(img, i, 40, G[3]); px(img, 6, i, G[3]); px(img, 40, i, G[3]) end
  -- adornos en las esquinas
  for _, c in ipairs({ { 6, 6 }, { 40, 6 }, { 6, 40 }, { 40, 40 } }) do
    local o = circle(mask(), c[1] + 0.5, c[2] + 0.5, 2.2)
    shadeSphere(img, o, G, c[1], c[2], 3, 0.3)
  end
  outline(img, m, G[4], G[3])
  save(spr, "certificate")
end

-- Chincheta (16x16).
icon("pin", function(img)
  px(img, 10, 12, SHADOW); px(img, 11, 13, SHADOW); px(img, 11, 12, SHADOW)
  for y = 10, 14 do px(img, 8, y, R.metal[3]) end
  px(img, 9, 11, R.metal[4])
  local head = circle(mask(), 8, 6.5, 4.8)
  outline(img, head, R.red[4], R.red[3])
  shadeSphere(img, head, R.red, 7.2, 5.6, 5.8, 0.15)
  px(img, 6, 4, WHITE); px(img, 7, 4, R.red[1]); px(img, 6, 5, R.red[1])
end, 16)

-- Post-it del menú de opciones (32x32, borde 8).
do
  local spr, img = new(32, 32)
  local Y = R.yellow
  local m = rect(mask(), 0, 0, 29, 29)
  dropShadow(img, m, 1, 2)
  each(m, function(x, y)
    local c = Y[2]
    if y <= 4 then c = Y[3] end
    if y >= 27 or x >= 28 then c = Y[3] end
    if x + y >= 54 then c = Y[4] end
    if y == 5 then c = Y[1] end
    px(img, x, y, c)
  end)
  save(spr, "postit")
end

-- Casillas de formulario (24x24).
do
  local function box(img)
    local m = rrect(mask(), 1, 1, 22, 22, 3)
    local P = R.paper
    each(m, function(x, y)
      local c = P[2]
      if not has(m, x, y - 1) or not has(m, x, y - 2) or not has(m, x - 1, y) then c = P[4] -- hundida: sombra arriba
      elseif not has(m, x, y + 1) or not has(m, x + 1, y) then c = P[1] end
      px(img, x, y, c)
    end)
    outline(img, m, INK, INK_SOFT)
  end
  local spr, img = new(24, 24); box(img); save(spr, "checkbox_off")
  spr, img = new(24, 24); box(img)
  local x1 = line(mask(), 6, 6, 17, 17, 3); line(x1, 17, 6, 6, 17, 3)
  dropShadow(img, x1, 1, 1, hex("7a1f3f", 120))
  shadeBox(img, x1, R.red, 2)
  save(spr, "checkbox_on")
end

-- Riel del deslizador (24x12, bordes 6/4).
do
  local spr, img = new(24, 12)
  local m = rrect(mask(), 1, 1, 22, 10, 4)
  each(m, function(x, y)
    local c = hex("2b2633")
    if not has(m, x, y - 1) or not has(m, x, y - 2) then c = hex("1e1a26") end
    if not has(m, x, y + 1) then c = hex("5a4f6e") end
    px(img, x, y, c)
  end)
  outline(img, m, INK, INK_SOFT)
  save(spr, "slider_track")
end

-- ==================================================================
-- SECCIONES (32x32)
-- ==================================================================

icon("section_education", function(img)
  local S, G = R.suit, R.gold
  local base = rrect(mask(), 8, 13, 23, 22, 3)
  local board = poly(mask(), { { 16, 4 }, { 31, 11 }, { 16, 18 }, { 1, 11 } })
  local all = union(base, board)
  dropShadow(img, all, 1, 2)
  outline(img, all, INK, INK_SOFT)
  shadeSphere(img, base, S, 12, 14, 12, 0.1)
  each(board, function(x, y)
    local c = (y < 11) and S[2] or S[3]
    if not has(board, x, y - 1) then c = S[1] end
    if not has(board, x, y + 1) then c = S[4] end
    px(img, x, y, c)
  end)
  -- borla dorada
  local cord = line(mask(), 16, 11, 26, 13, 1); line(cord, 26, 13, 26, 20, 1)
  fill(img, cord, G[3])
  local tassel = rrect(mask(), 25, 20, 28, 26, 1)
  outline(img, tassel, G[4], G[3]); shadeBox(img, tassel, G, 2)
  local knob = circle(mask(), 16.5, 11.5, 1.6); fill(img, knob, G[2]); px(img, 16, 11, G[1])
end)

icon("section_experience", function(img)
  local L, G = R.leather, R.gold
  local body = rrect(mask(), 3, 10, 28, 27, 3)
  local handle = subtract(rrect(mask(), 11, 5, 20, 11, 2), rect(mask(), 13, 7, 18, 11))
  local all = union(body, handle)
  dropShadow(img, all, 1, 2)
  outline(img, all, INK, INK_SOFT)
  shadeSphere(img, handle, L, 14, 6, 8, 0.2)
  shadeSphere(img, body, L, 11, 13, 22, 0.35)
  for x = 4, 27 do px(img, x, 16, L[4]); px(img, x, 17, L[2]) end -- costura
  local clasp = rrect(mask(), 14, 14, 17, 19, 1)
  outline(img, clasp, G[4], G[3]); shadeBox(img, clasp, G, 2)
  px(img, 6, 12, L[1]); px(img, 7, 12, L[1]); px(img, 5, 13, L[1])
end)

icon("section_skills", function(img)
  local B, M = R.bulb, R.metal
  glow(img, 16, 12, 15, { 255, 240, 160 }, 90)
  local glass = circle(mask(), 16, 12, 9.2)
  local neck = rrect(mask(), 12, 19, 19, 22, 1)
  local base = rect(mask(), 12, 23, 19, 28)
  local tip = rrect(mask(), 14, 28, 17, 30, 1)
  local all = union(glass, neck, base, tip)
  outline(img, all, INK, INK_SOFT)
  shadeSphere(img, glass, B, 13.5, 9.5, 12, 0.3)
  fill(img, neck, B[4])
  for y = 23, 28 do for x = 12, 19 do px(img, x, y, (y % 2 == 0) and M[2] or M[4]) end end
  px(img, 12, 23, M[1]); px(img, 12, 25, M[1]); px(img, 12, 27, M[1])
  fill(img, tip, M[4])
  -- filamento
  for _, p in ipairs({ { 13, 14 }, { 14, 13 }, { 15, 14 }, { 16, 13 }, { 17, 14 }, { 18, 13 } }) do px(img, p[1], p[2], R.orange[3]) end
  px(img, 12, 7, WHITE); px(img, 11, 8, WHITE); px(img, 13, 6, B[1])
end)

-- ==================================================================
-- SECTORES (32x32)
-- ==================================================================

icon("sector_technology", function(img)
  local M, T = R.metal, R.tech
  local frame = rrect(mask(), 2, 4, 29, 22, 2)
  local neck = rect(mask(), 14, 23, 17, 25)
  local foot = rrect(mask(), 9, 26, 22, 28, 1)
  local all = union(frame, neck, foot)
  dropShadow(img, all, 1, 2)
  outline(img, all, INK, INK_SOFT)
  shadeBox(img, frame, M, 3)
  fill(img, neck, M[3]); shadeBox(img, foot, M, 2)
  for y = 7, 19 do for x = 5, 26 do px(img, x, y, (y < 10) and T[4] or T[5]) end end
  px(img, 7, 10, T[1]); px(img, 8, 11, T[1]); px(img, 9, 12, T[1]); px(img, 8, 13, T[1]); px(img, 7, 14, T[1])
  for x = 10, 13 do px(img, x, 15, T[2]) end
  for x = 15, 22 do px(img, x, 11, T[3]) end; for x = 15, 20 do px(img, x, 13, T[3]) end
  for i = 0, 3 do px(img, 23 + i, 8 + i, T[3]) end -- reflejo en la pantalla
  px(img, 26, 21, R.green[2])                       -- piloto encendido
end)

icon("sector_creativity", function(img)
  local C = R.cork
  local pal = subtract(union(ellipse(mask(), 15, 17, 12, 10)), circle(mask(), 9.5, 22, 2.6))
  local brush = line(mask(), 21, 20, 29, 4, 2)
  local all = union(pal, brush)
  dropShadow(img, all, 1, 2)
  outline(img, all, INK, INK_SOFT)
  shadeSphere(img, pal, C, 11, 12, 16, 0.3)
  -- pegotes de pintura
  for _, d in ipairs({ { 9, 13, R.red }, { 15, 10, R.tech }, { 21, 12, R.gold }, { 19, 20, R.green }, { 13, 19, R.purple } }) do
    local b = circle(mask(), d[1] + 0.5, d[2] + 0.5, 2.3)
    shadeSphere(img, b, d[3], d[1], d[2], 3, 0.3)
  end
  -- pincel encima
  fill(img, brush, R.wood[2]); fill(img, line(mask(), 22, 19, 29, 5, 1), R.wood[1])
  local ferrule = rect(mask(), 20, 19, 22, 22); fill(img, ferrule, R.metal[2])
  local tipm = poly(mask(), { { 18, 22 }, { 22, 22 }, { 19, 27 } }); fill(img, tipm, R.purple[3])
end)

icon("sector_sales", function(img)
  local O, G = R.orange, R.green
  local b1 = rrect(mask(), 3, 18, 9, 28, 1)
  local b2 = rrect(mask(), 12, 12, 18, 28, 1)
  local b3 = rrect(mask(), 21, 7, 27, 28, 1)
  local bars = union(b1, b2, b3)
  dropShadow(img, bars, 1, 2)
  outline(img, bars, INK, INK_SOFT)
  for _, b in ipairs({ b1, b2, b3 }) do shadeBox(img, b, O, 2) end
  for x = 1, 30 do px(img, x, 29, R.suit[4]); px(img, x, 30, R.suit[5]) end
  -- flecha verde que sube
  local arrow = line(mask(), 3, 15, 22, 3, 2)
  poly(arrow, { { 19, 0 }, { 28, 0 }, { 26, 8 } })
  outline(img, arrow, G[5], G[4])
  shadeBox(img, arrow, G, 2)
end)

icon("sector_operations", function(img)
  local G, P = R.green, R.paper
  local front = rect(mask(), 3, 12, 25, 28)
  local top = poly(mask(), { { 3, 12 }, { 8, 6 }, { 30, 6 }, { 25.9, 12 } })
  local side = poly(mask(), { { 26, 12 }, { 30, 6 }, { 30, 22 }, { 26, 28.9 } })
  local all = union(front, top, side)
  dropShadow(img, all, 1, 2)
  outline(img, all, INK, INK_SOFT)
  fill(img, front, G[3]); fill(img, top, G[2]); fill(img, side, G[4])
  each(top, function(x, y) if not has(top, x, y - 1) then px(img, x, y, G[1]) end end)
  for y = 12, 28 do px(img, 3, y, G[2]) end
  -- cinta de embalar
  for y = 12, 28 do px(img, 13, y, P[3]); px(img, 14, y, P[2]); px(img, 15, y, P[3]) end
  for x = 0, 8 do local ty = 6 + math.floor((12 - 6) * (1 - x / 8)); end
  local tape = poly(mask(), { { 13, 12 }, { 16, 12 }, { 21, 6 }, { 18, 6 } }); fill(img, tape, P[2])
  -- etiqueta
  local label = rect(mask(), 5, 20, 10, 25); fill(img, label, P[1])
  for x = 6, 9 do px(img, x, 22, P[4]) end; for x = 6, 8 do px(img, x, 24, P[4]) end
end)

-- ==================================================================
-- TIPOS DE EMPRESA (pantalla de la tanda)
-- ==================================================================

icon("tier_small", function(img)
  local C, Rd = R.cork, R.red
  local counter = rect(mask(), 3, 18, 28, 28)
  local posts = union(rect(mask(), 5, 11, 6, 17), rect(mask(), 25, 11, 26, 17))
  local awning = poly(mask(), { { 1, 11 }, { 4, 4 }, { 28, 4 }, { 31, 11 } })
  local all = union(counter, posts, awning)
  dropShadow(img, all, 1, 2)
  outline(img, all, INK, INK_SOFT)
  shadeBox(img, counter, C, 2, 2)
  for x = 3, 28 do px(img, x, 18, C[1]) end
  for x = 5, 26, 7 do for y = 20, 27 do px(img, x, y, C[4]) end end -- tablones
  fill(img, posts, R.wood[3])
  each(awning, function(x, y)
    local stripe = ((x - math.floor((11 - y) * 0.4)) // 4) % 2 == 0
    local c = stripe and Rd[2] or R.ceramic[1]
    if y >= 10 then c = stripe and Rd[3] or R.ceramic[3] end
    if y == 4 then c = stripe and Rd[1] or WHITE end
    px(img, x, y, c)
  end)
  -- fruta en el mostrador
  for _, f in ipairs({ { 8, 15 }, { 11, 15 }, { 20, 15 }, { 23, 15 } }) do
    local o = circle(mask(), f[1] + 0.5, f[2] + 0.5, 1.9)
    shadeSphere(img, o, (f[1] < 15) and R.orange or R.green, f[1], f[2], 2.6, 0.3)
  end
end)

icon("tier_big", function(img)
  local S = R.suit
  local main = rect(mask(), 6, 7, 25, 29)
  local roof = rect(mask(), 10, 3, 21, 6)
  local ant = rect(mask(), 15, 0, 16, 2)
  local all = union(main, roof, ant)
  dropShadow(img, all, 1, 1)
  outline(img, all, INK, INK_SOFT)
  shadeBox(img, main, S, 2, 2)
  shadeBox(img, roof, S, 3)
  fill(img, ant, S[4])
  math.randomseed(5)
  for row = 0, 4 do for col = 0, 2 do
    local wx, wy = 8 + col * 6, 9 + row * 4
    local lit = math.random() < 0.6
    for y = wy, wy + 2 do for x = wx, wx + 3 do px(img, x, y, lit and R.bulb[2] or S[4]) end end
    if lit then px(img, wx, wy, R.bulb[1]) else px(img, wx, wy, S[3]) end
  end end
  for y = 26, 29 do for x = 14, 17 do px(img, x, y, S[5]) end end
end)

icon("tier_boss", function(img)
  local S = R.suit
  local tower = poly(mask(), { { 16, 0 }, { 19, 6 }, { 21, 12 }, { 25, 29 }, { 7, 29 }, { 11, 12 }, { 13, 6 } })
  local all = union(tower)
  dropShadow(img, all, 1, 1)
  outline(img, all, INK, INK)
  each(tower, function(x, y)
    local c = S[5]
    if x < 15 then c = S[4] end
    if not has(tower, x - 1, y) then c = S[3] end
    px(img, x, y, c)
  end)
  -- ojos rojos que brillan
  glow(img, 13.5, 12.5, 4, { 255, 90, 80 }, 120)
  glow(img, 18.5, 12.5, 4, { 255, 90, 80 }, 120)
  px(img, 13, 12, R.red[1]); px(img, 14, 12, R.red[2]); px(img, 18, 12, R.red[1]); px(img, 19, 12, R.red[2])
  for _, w in ipairs({ { 12, 18 }, { 19, 18 }, { 11, 23 }, { 20, 23 }, { 15, 21 } }) do px(img, w[1], w[2], S[3]) end
  for x = 3, 28 do px(img, x, 30, INK) end
end)

-- ==================================================================
-- TIENDA Y MENÚ
-- ==================================================================

icon("icon_strike", function(img)
  local P, Rd = R.paper, R.red
  local sheet = rrect(mask(), 5, 2, 26, 29, 1)
  dropShadow(img, sheet, 1, 2)
  outline(img, sheet, P[5], P[4])
  shadeBox(img, sheet, P, 2)
  for _, y in ipairs({ 7, 11, 15, 19, 23 }) do for x = 9, 22 do px(img, x, y, P[4]) end end
  local x1 = line(mask(), 8, 6, 23, 25, 3); line(x1, 23, 6, 8, 25, 3)
  dropShadow(img, x1, 1, 1, hex("7a1f3f", 110))
  shadeBox(img, x1, Rd, 2)
end)

icon("icon_play", function(img)
  local P = R.paper
  local env = rrect(mask(), 2, 7, 29, 25, 1)
  dropShadow(img, env, 1, 2)
  outline(img, env, P[5], P[4])
  shadeBox(img, env, P, 2)
  local flap = line(mask(), 3, 8, 15, 17, 1); line(flap, 15, 17, 28, 8, 1)
  fill(img, flap, P[4])
  local under = line(mask(), 3, 9, 15, 18, 1); line(under, 15, 18, 28, 9, 1)
  each(under, function(x, y) if not has(flap, x, y) then px(img, x, y, P[3]) end end)
  local seal = circle(mask(), 15.5, 17.5, 3.6)
  outline(img, seal, R.red[4], R.red[3])
  shadeSphere(img, seal, R.red, 14.5, 16.5, 4.5, 0.2)
end)

icon("icon_options", function(img)
  local M = R.metal
  local gear = mask()
  for y = 0, 31 do for x = 0, 31 do
    local dx, dy = x + 0.5 - 16, y + 0.5 - 16
    local d = math.sqrt(dx * dx + dy * dy)
    local a = (math.deg(math.atan(dy, dx)) + 360 + 22.5) % 45
    if d <= 10.5 or (d <= 14 and a > 11 and a < 34) then gear[y][x] = true end
  end end
  subtract(gear, circle(mask(), 16, 16, 4.2))
  dropShadow(img, gear, 1, 2)
  outline(img, gear, INK, INK_SOFT)
  shadeSphere(img, gear, M, 12, 12, 20, 0.25)
  local inner = subtract(circle(mask(), 16, 16, 6.5), circle(mask(), 16, 16, 4.2))
  each(inner, function(x, y) if x + y > 32 then px(img, x, y, M[4]) end end)
end)

icon("icon_exit", function(img)
  local W = R.wood
  local frame = rect(mask(), 4, 2, 20, 29)
  local door = rect(mask(), 6, 4, 18, 29)
  local arrow = line(mask(), 19, 16, 26, 16, 3)
  poly(arrow, { { 24, 10 }, { 31, 16.5 }, { 24, 23 } })
  local all = union(frame, arrow)
  dropShadow(img, all, 1, 2)
  outline(img, all, INK, INK_SOFT)
  fill(img, frame, W[5])
  shadeBox(img, door, W, 2, 2)
  for y = 7, 14 do px(img, 8, y, W[3]); px(img, 16, y, W[3]) end
  for y = 18, 26 do px(img, 8, y, W[3]); px(img, 16, y, W[3]) end
  local knob = circle(mask(), 16, 17, 1.4); fill(img, knob, R.gold[2]); px(img, 15, 16, R.gold[1])
  shadeBox(img, arrow, R.red, 2)
end)

icon("deco_mug", function(img)
  local Ce = R.ceramic
  local body = rrect(mask(), 6, 10, 22, 28, 3)
  local handle = subtract(subtract(circle(mask(), 23, 18.5, 5.5), circle(mask(), 23, 18.5, 2.8)), rect(mask(), 0, 0, 21, 31))
  local all = union(body, handle)
  dropShadow(img, all, 1, 2)
  outline(img, all, INK, INK_SOFT)
  shadeSphere(img, handle, Ce, 22, 15, 8, 0.3)
  shadeSphere(img, body, Ce, 11, 15, 16, 0.4)
  for x = 6, 22 do for y = 15, 17 do if has(body, x, y) then px(img, x, y, (y == 15) and R.red[1] or R.red[2]) end end end
  for x = 8, 20 do px(img, x, 11, hex("5e3530")); px(img, x, 10, hex("7a4a3c")) end -- café
  local steam = hex("ffffff", 150)
  for y = 1, 8 do px(img, 11 + ((y // 2) % 2), y, steam); px(img, 16 + (((y + 1) // 2) % 2), y - 1, steam) end
end)

-- ==================================================================
-- JOKERS (32x32)
-- ==================================================================

icon("joker_linkedin_premium", function(img)
  local T, G = R.tech, R.gold
  local card = rrect(mask(), 3, 13, 28, 28, 2)
  local crown = poly(mask(), { { 8, 12 }, { 8, 4 }, { 12, 8 }, { 16, 2 }, { 20, 8 }, { 24, 4 }, { 24, 12 } })
  local all = union(card, crown)
  dropShadow(img, all, 1, 2)
  outline(img, all, INK, INK_SOFT)
  shadeSphere(img, card, T, 10, 16, 22, 0.35)
  local avatar = circle(mask(), 9.5, 20.5, 3.3); shadeSphere(img, avatar, R.ceramic, 8.5, 19.5, 4, 0.3)
  for x = 15, 25 do px(img, x, 18, T[1]) end; for x = 15, 22 do px(img, x, 21, T[2]) end; for x = 15, 24 do px(img, x, 24, T[2]) end
  shadeSphere(img, crown, G, 12, 4, 14, 0.25)
  local gem = circle(mask(), 16.5, 9.5, 1.5); fill(img, gem, R.red[2]); px(img, 16, 9, R.red[1])
end)

icon("joker_carne_carretillero", function(img)
  local G, M = R.gold, R.metal
  local mast = rect(mask(), 5, 3, 7, 26)
  local forks = rect(mask(), 1, 24, 9, 25)
  local body = rrect(mask(), 9, 14, 27, 24, 2)
  local cage = union(rect(mask(), 13, 5, 14, 14), rect(mask(), 24, 5, 25, 14), rect(mask(), 13, 5, 25, 6))
  local w1, w2 = circle(mask(), 13.5, 25.5, 3.6), circle(mask(), 23.5, 25.5, 3.6)
  local all = union(mast, forks, body, cage, w1, w2)
  dropShadow(img, all, 1, 1)
  outline(img, all, INK, INK_SOFT)
  shadeBox(img, mast, M, 3); fill(img, forks, M[3])
  fill(img, cage, R.suit[4])
  shadeSphere(img, body, G, 13, 15, 16, 0.3)
  for x = 11, 25 do px(img, x, 19, G[3]) end
  for _, w in ipairs({ { w1, 13.5 }, { w2, 23.5 } }) do
    shadeSphere(img, w[1], R.tyre, w[2] - 1, 24.5, 4.5, 0.2)
    px(img, math.floor(w[2]), 25, M[2]); px(img, math.floor(w[2]) - 1, 24, M[1])
  end
  local beacon = circle(mask(), 19.5, 3.5, 1.6); fill(img, beacon, R.orange[2]); px(img, 19, 3, R.orange[1])
end)

icon("joker_ingles_nativo", function(img)
  local Ce, T = R.ceramic, R.tech
  local bubble = rrect(mask(), 2, 3, 29, 21, 6)
  poly(bubble, { { 7, 20 }, { 14, 20 }, { 6, 28 } })
  dropShadow(img, bubble, 1, 2)
  outline(img, bubble, INK, INK_SOFT)
  shadeSphere(img, bubble, Ce, 10, 8, 22, 0.45)
  local txt = textMask("B1", 2, 2, 5, 5)
  dropShadow(img, txt, 1, 1, T[5])
  each(txt, function(x, y) px(img, x, y, (y >= 15) and T[4] or T[3]) end)
  for x = 23, 27 do px(img, x, 15 + (x % 2), R.red[2]) end -- subrayado de corrección
end)

-- El primo del jefe: personaje chibi.
icon("joker_primo_del_jefe", function(img)
  local body, head, ears, hair = mask(), mask(), mask(), mask()
  rrect(body, 7, 22, 24, 33, 5)
  circle(head, 16, 13, 8.6)
  circle(ears, 7.4, 14.5, 1.9); circle(ears, 24.6, 14.5, 1.9)
  local hcap = circle(mask(), 16, 11.5, 9.6)
  each(hcap, function(x, y)
    local fringe = 9 + ((x % 4 == 0) and 1 or 0) + ((x > 18) and 1 or 0)
    if y <= fringe or ((x <= 8 or x >= 24) and y <= 13) then hair[y][x] = true end
  end)
  local all = union(body, head, ears, hair)
  outline(img, all, INK, R.suit[5])
  shadeSphere(img, body, R.suit, 12, 22, 14)
  for y = 22, 26 do for x = 16 - (26 - y) // 2, 15 + (26 - y) // 2 + 1 do px(img, x, y, R.paper[2]) end end
  for y = 23, 31 do px(img, 15, y, R.red[2]); px(img, 16, y, R.red[3]) end
  px(img, 15, 23, R.red[1]); px(img, 16, 23, R.red[2]); px(img, 15, 24, R.red[1])
  for y = 23, 31 do px(img, 12, y, R.suit[4]); px(img, 19, y, R.suit[4]) end
  shadeSphere(img, ears, R.skin, 7, 13.5, 4, 0.25)
  shadeSphere(img, head, R.skin, 15, 12, 11.5, 0.38)
  each(hair, function(x, y) if has(head, x, y + 1) and not has(hair, x, y + 1) then px(img, x, y + 1, R.skin[3]) end end)
  shadeSphere(img, hair, R.hair, 14, 7.5, 11, 0.22)
  for _, p in ipairs({ { 12, 5 }, { 13, 5 }, { 14, 4 }, { 11, 6 } }) do px(img, p[1], p[2], R.hair[1]) end
  for _, e in ipairs({ 12, 19 }) do
    for y = 13, 15 do px(img, e, y, INK); px(img, e + 1, y, INK) end
    px(img, e, 13, WHITE); px(img, e + 1, 15, R.suit[3])
  end
  px(img, 11, 11, R.hair[3]); px(img, 12, 11, R.hair[3]); px(img, 13, 11, R.hair[3])
  px(img, 19, 10, R.hair[3]); px(img, 20, 10, R.hair[3]); px(img, 21, 11, R.hair[3])
  local blush = app.pixelColor.rgba(232, 82, 74, 110)
  px(img, 10, 17, blush); px(img, 11, 17, blush); px(img, 20, 17, blush); px(img, 21, 17, blush)
  px(img, 14, 18, R.skin[4]); px(img, 15, 19, R.red[3]); px(img, 16, 19, R.red[3]); px(img, 17, 19, R.red[3]); px(img, 18, 18, R.red[3])
end)

icon("joker_he_hecho_de_todo", function(img)
  local gems = {
    { rrect(mask(), 2, 2, 14, 14, 3), R.tech, 6, 6 },
    { rrect(mask(), 17, 2, 29, 14, 3), R.purple, 21, 6 },
    { rrect(mask(), 2, 17, 14, 29, 3), R.orange, 6, 21 },
    { rrect(mask(), 17, 17, 29, 29, 3), R.green, 21, 21 },
  }
  for _, g in ipairs(gems) do
    dropShadow(img, g[1], 1, 1)
    outline(img, g[1], g[2][#g[2]], g[2][#g[2] - 1])
    shadeSphere(img, g[1], g[2], g[3], g[4], 11, 0.3)
    px(img, g[3] - 1, g[4] - 1, WHITE)
  end
end)

icon("joker_erasmus_praga", function(img)
  local B, Ce = R.beer, R.ceramic
  local glass = rrect(mask(), 5, 9, 21, 29, 2)
  local foam = union(circle(mask(), 7, 8.5, 3), circle(mask(), 12, 6.5, 3.6), circle(mask(), 17, 7, 3.6), circle(mask(), 21, 9, 2.6))
  local handle = subtract(subtract(circle(mask(), 22.5, 19, 5.5), circle(mask(), 22.5, 19, 3)), rect(mask(), 0, 0, 21, 31))
  local all = union(glass, foam, handle)
  dropShadow(img, all, 1, 2)
  outline(img, all, INK, INK_SOFT)
  shadeSphere(img, handle, R.tech, 21, 16, 8, 0.6)
  shadeSphere(img, glass, B, 9, 12, 18, 0.25)
  for y = 11, 28 do px(img, 7, y, B[1]) end -- reflejo del vidrio
  for _, b in ipairs({ { 12, 20 }, { 16, 15 }, { 14, 25 }, { 18, 22 } }) do px(img, b[1], b[2], hex("fff6d0", 200)) end
  shadeSphere(img, foam, Ce, 10, 4, 12, 0.35)
end)

icon("joker_cv_minimalista", function(img)
  local P = R.paper
  local sheet = rrect(mask(), 6, 2, 26, 29, 1)
  subtract(sheet, poly(mask(), { { 21, 1 }, { 27.5, 1 }, { 27.5, 7.5 } }))
  dropShadow(img, sheet, 1, 2)
  outline(img, sheet, P[5], P[4])
  shadeBox(img, sheet, P, 2)
  local fold = poly(mask(), { { 21, 2 }, { 21, 8 }, { 27, 8 } })
  fill(img, fold, P[3]); each(fold, function(x, y) if not has(fold, x - 1, y) then px(img, x, y, P[4]) end end)
  for x = 10, 18 do px(img, x, 9, P[5]); px(img, x, 10, P[4]) end -- una sola línea
end)

icon("joker_plantilla_canva", function(img)
  local P = R.paper
  local sheet = rrect(mask(), 3, 3, 28, 28, 2)
  dropShadow(img, sheet, 1, 2)
  outline(img, sheet, P[5], P[4])
  shadeBox(img, sheet, R.ceramic, 2)
  local head = rect(mask(), 6, 6, 25, 10); shadeBox(img, head, R.purple, 2)
  local pic = rect(mask(), 6, 13, 14, 21); shadeBox(img, pic, R.tech, 2)
  local sun = circle(mask(), 11, 15.5, 1.6); fill(img, sun, R.gold[1])
  for _, y in ipairs({ 14, 17, 20 }) do for x = 17, 25 do px(img, x, y, P[4]) end end
  local bar = rect(mask(), 6, 24, 25, 25); shadeBox(img, bar, R.gold, 2)
end)

icon("joker_fuente_arial_9", function(img)
  local S = R.suit
  local big = textMask("A", 4, 0, 2, 2)
  dropShadow(img, big, 1, 2)
  outline(img, big, INK, INK_SOFT)
  each(big, function(x, y)
    local c = S[3]
    if y < 10 then c = S[2] end
    if not has(big, x, y - 1) then c = S[1] end
    if not has(big, x, y + 1) then c = S[4] end
    px(img, x, y, c)
  end)
  local nine = textMask("9", 1, 0, 25, 23)
  outline(img, nine, R.red[4]); fill(img, nine, R.red[2])
end)

icon("joker_referencias_inventadas", function(img)
  local S, T = R.suit, R.tech
  local phone = rrect(mask(), 8, 2, 23, 29, 3)
  dropShadow(img, phone, 1, 2)
  outline(img, phone, INK, INK_SOFT)
  shadeBox(img, phone, S, 4)
  for y = 6, 23 do for x = 10, 21 do px(img, x, y, (y < 11) and T[3] or T[4]) end end
  for i = 0, 4 do px(img, 18 + (i % 2), 7 + i, T[2]) end
  local q = textMask("?", 1, 0, 13, 11)
  local q2 = mask(); each(q, function(x, y) rect(q2, x, y, x, y) end)
  dropShadow(img, q2, 1, 1, T[5]); fill(img, q2, R.red[1])
  for x = 14, 17 do px(img, x, 4, S[2]) end
  local home = circle(mask(), 16, 26.5, 1.5); fill(img, home, S[2])
  local alert = circle(mask(), 24, 4, 2.8)
  outline(img, alert, R.red[4]); shadeSphere(img, alert, R.red, 23, 3, 3.5, 0.3)
end)

icon("joker_me_reinvento", function(img)
  local Pu, O = R.purple, R.orange
  local ul, ur = ellipse(mask(), 9.5, 10.5, 7.5, 6.5), ellipse(mask(), 22.5, 10.5, 7.5, 6.5)
  local ll, lr = ellipse(mask(), 11, 21, 5, 4.5), ellipse(mask(), 21, 21, 5, 4.5)
  local body = rrect(mask(), 15, 7, 16, 26, 1)
  local ant = union(line(mask(), 15, 7, 11, 2, 1), line(mask(), 16, 7, 20, 2, 1))
  local all = union(ul, ur, ll, lr, body)
  dropShadow(img, all, 1, 2)
  outline(img, all, INK, INK_SOFT)
  shadeSphere(img, ul, Pu, 6, 7, 10, 0.3); shadeSphere(img, ur, Pu, 19, 7, 10, 0.3)
  shadeSphere(img, ll, O, 8, 19, 7, 0.3); shadeSphere(img, lr, O, 18, 19, 7, 0.3)
  for _, s in ipairs({ { 8, 10 }, { 23, 10 }, { 10, 21 }, { 21, 21 } }) do px(img, s[1], s[2], WHITE); px(img, s[1] + 1, s[2], Pu[1]) end
  fill(img, body, R.suit[5]); fill(img, ant, INK)
  px(img, 11, 2, R.gold[2]); px(img, 20, 2, R.gold[2])
end)

icon("joker_proactivo_resolutivo", function(img)
  local G = R.gold
  glow(img, 16, 16, 16, { 255, 230, 120 }, 80)
  local bolt = poly(mask(), { { 19, 1 }, { 7, 17 }, { 15, 17 }, { 11, 31 }, { 26, 12 }, { 18, 12 }, { 23, 1 } })
  dropShadow(img, bolt, 1, 2)
  outline(img, bolt, G[4], G[3])
  each(bolt, function(x, y)
    local c = G[2]
    if not has(bolt, x - 1, y) or not has(bolt, x, y - 1) then c = G[1]
    elseif not has(bolt, x + 1, y) or not has(bolt, x, y + 1) then c = G[3] end
    px(img, x, y, c)
  end)
end)

-- ==================================================================
-- LOGO Y SELLOS
-- ==================================================================

-- Logo: letras de papel recortado con volumen, contorno morado, sombra y subrayado de rotulador.
do
  local pad = 3
  local txt, tw, th = textMask("PALATRO", 3, 3, pad, pad)
  local W, H = tw + pad * 2 + 3, th + pad * 2 + 9
  local spr, img = new(W, H)
  dropShadow(img, union(txt), 2, 3, hex("2b2140", 140))
  outline(img, txt, INK, INK_SOFT)
  local P = R.paper
  each(txt, function(x, y)
    local t = (y - pad) / th
    local c = P[2]
    if t > 0.72 then c = P[3] end
    if not has(txt, x, y - 1) then c = P[1] end
    if not has(txt, x, y + 1) then c = P[4] end
    if not has(txt, x + 1, y) and t > 0.3 then c = P[3] end
    px(img, x, y, c)
  end)
  local base = pad + th + 4
  for x = 3, W - 5 do
    local wob = (x % 11 < 5) and 0 or 1
    px(img, x, base + wob, R.red[1]); px(img, x, base + wob + 1, R.red[2]); px(img, x, base + wob + 2, R.red[3])
  end
  save(spr, "logo_palatro")
end

-- Sello de tampón: doble marco con huecos de tinta; letras enteras para que se lean.
local function stamp(text, color, name, seed)
  local txt, tw, th = textMask(text, 1, 1, 5, 4)
  local W, H = tw + 10, th + 8
  local spr, img = new(W, H)
  math.randomseed(seed)
  local function ink(x, y, dropout) if math.random() >= dropout then px(img, x, y, color) end end
  for x = 0, W - 1 do ink(x, 0, 0.15); ink(x, H - 1, 0.15); ink(x, 2, 0.1); ink(x, H - 3, 0.1) end
  for y = 0, H - 1 do ink(0, y, 0.15); ink(W - 1, y, 0.15) end
  for y = 2, H - 3 do ink(2, y, 0.1); ink(W - 3, y, 0.1) end
  fill(img, txt, color)
  save(spr, name)
end

stamp("CONTRATADO", R.red[2], "stamp_hired", 11)
stamp("SALTADA", R.tech[4], "stamp_skipped", 23)

-- ==================================================================
-- ENTREVISTADORA (fondo animado), estilo de la referencia de Mónica:
--   * contorno casi negro de 1 px en TODAS las formas, también entre pelo, cara y ropa
--   * sombreado plano por bandas (base + sombra + filo de luz), sin degradados
--   * cabeza grande, cara anime sencilla, de tres cuartos mirando al portátil
-- Rubia y con camisa azul celeste para que no sea igual que la referencia.
-- Cuerpo en 2 fotogramas (tecleo) + caras en capas aparte; mismo lienzo para todo.
-- ==================================================================

local BLOND = ramp({ "fff4c4", "f6d77a", "e0b552", "b8863a", "7a5430" })
local SHIRT = ramp({ "f4faff", "cfe4f8", "a6c6ea", "7798c8", "4c6aa0" })
local SKIN2 = ramp({ "fff3e8", "ffe1cd", "f4c1a6", "d99a85", "a8665e" })
local DARKG = ramp({ "8a8aa2", "5e5e76", "40404f", "2c2c38" })   -- cascos
local LAPG  = ramp({ "eef0f6", "cdd0da", "a4a8b8", "7c8094" })   -- portátil
local IRIS  = ramp({ "a8e6ee", "56b4c8", "2f7f9a", "1d4a60" })
local LIP   = ramp({ "ffb0b0", "ec7480", "c04a60", "8a2e44" })
local LINE  = hex("2a1f2e")
local IW, IH, DESK_ROW = 192, 176, 172

-- Sombreado plano: base, banda de sombra (lado derecho/abajo) y filo de luz (izquierda/arriba).
local function cel(img, m, base, shadow, light, sw, lw)
  sw = sw or 3
  lw = lw or 1
  each(m, function(x, y)
    local c = base
    if light and (not has(m, x - lw, y) or not has(m, x, y - lw)) then c = light end
    if shadow and (not has(m, x + sw, y) or not has(m, x, y + sw)) then c = shadow end
    px(img, x, y, c)
  end)
end

local function ink(img, m) outline(img, m, LINE, LINE) end

local function intersect(a, b)
  local r = mask()
  each(a, function(x, y) if has(b, x, y) then r[y][x] = true end end)
  return r
end

local function officeBody(frame)
  local spr, img = new(IW, IH)
  -- tecleo: en un fotograma la mano derecha sube y la izquierda baja, en el otro al revés
  local upR = (frame == 1) and -2 or 0
  local upL = (frame == 1) and 1 or -1

  -- ---------------------------------------------------------------- pelo de atrás
  -- melena con las puntas desiguales (no un "casco" de lados rectos)
  local lockL = poly(mask(), { { 74, 60 }, { 98, 60 }, { 101, 96 }, { 98, 128 }, { 95, 150 }, { 90, 141 },
                               { 86, 153 }, { 82, 140 }, { 77, 147 }, { 76, 112 } })
  local lockR = poly(mask(), { { 124, 60 }, { 150, 60 }, { 153, 100 }, { 151, 132 }, { 148, 147 }, { 143, 138 },
                               { 139, 150 }, { 134, 136 }, { 129, 143 }, { 127, 100 } })
  local hairBack = union(ellipse(mask(), 112, 58, 38, 42), lockL, lockR)
  cel(img, hairBack, BLOND[3], BLOND[4], BLOND[2], 5, 2)
  -- mechones: líneas oscuras con su brillo al lado, ligeramente curvadas
  for _, s in ipairs({ { 80, 70, 82, 140 }, { 88, 66, 91, 146 }, { 95, 72, 96, 126 },
                       { 131, 70, 133, 132 }, { 139, 66, 141, 140 }, { 146, 74, 147, 128 } }) do
    local dark = line(mask(), s[1], s[2], s[3], s[4], 1)
    each(dark, function(x, y) if has(hairBack, x, y) then px(img, x, y, BLOND[4]); if has(hairBack, x - 1, y) then px(img, x - 1, y, BLOND[2]) end end end)
  end
  ink(img, hairBack)

  -- ---------------------------------------------------------------- torso con camisa (hombros anchos y caídos)
  local torso = poly(mask(), { { 46, 134 }, { 66, 114 }, { 154, 114 }, { 174, 132 }, { 178, 173 }, { 42, 173 } })
  cel(img, torso, SHIRT[2], SHIRT[3], SHIRT[1], 6, 2)
  for y = 120, 172 do px(img, 109, y, SHIRT[4]) end                -- tapeta
  for _, by in ipairs({ 128, 142, 156, 168 }) do
    local b = circle(mask(), 112.5, by + 0.5, 1.6)
    fill(img, b, SHIRT[1]); outline(img, b, SHIRT[4], SHIRT[4])
  end
  ink(img, torso)

  -- ---------------------------------------------------------------- cuello
  local neck = rect(mask(), 101, 88, 121, 118)
  each(neck, function(x, y) px(img, x, y, (y <= 96 or x >= 117) and SKIN2[3] or SKIN2[2]) end)
  ink(img, neck)

  -- cuello de la camisa (dos solapas blancas)
  local collarL = poly(mask(), { { 96, 110 }, { 110, 119 }, { 101, 131 }, { 92, 117 } })
  local collarR = poly(mask(), { { 126, 110 }, { 110, 119 }, { 121, 131 }, { 130, 117 } })
  cel(img, collarL, SHIRT[1], SHIRT[2], nil, 2); ink(img, collarL)
  cel(img, collarR, SHIRT[1], SHIRT[3], nil, 3); ink(img, collarR)


  -- ---------------------------------------------------------------- cara
  local face = union(
    intersect(ellipse(mask(), 110, 60, 25.5, 29), rect(mask(), 0, 0, IW, 62)),
    poly(mask(), { { 84.5, 60 }, { 135.5, 60 }, { 133, 76 }, { 120, 91 }, { 107, 97 }, { 95, 91 }, { 87, 77 } }))
  cel(img, face, SKIN2[2], SKIN2[3], SKIN2[1], 4, 1)
  -- sombrita de la nariz (de tres cuartos)
  px(img, 106, 76, SKIN2[4]); px(img, 107, 77, SKIN2[4]); px(img, 105, 77, SKIN2[3])
  ink(img, face)

  -- ---------------------------------------------------------------- flequillo con mechones en punta
  -- mechones de distinto largo, peinados un poco hacia su derecha
  local bangs = poly(mask(), {
    { 83, 66 }, { 81, 44 }, { 89, 27 }, { 108, 16 }, { 129, 19 }, { 142, 32 }, { 145, 66 },
    { 140, 54 }, { 136, 63 }, { 131, 46 }, { 124, 58 }, { 118, 44 }, { 110, 57 }, { 104, 42 },
    { 97, 55 }, { 93, 46 }, { 88, 62 } })
  -- sombra del flequillo sobre la frente
  each(bangs, function(x, y)
    for d = 1, 2 do if has(face, x, y + d) and not has(bangs, x, y + d) then px(img, x, y + d, SKIN2[3]) end end
  end)
  cel(img, bangs, BLOND[2], BLOND[3], BLOND[1], 4, 1)
  -- brillo en arco ("anillo de luz") y raya de mechones
  for x = 92, 132 do
    local yc = 27 + math.floor(((x - 110) ^ 2) / 230)
    for d = 0, 1 do if has(bangs, x, yc + d) and (x % 6 ~= 0) then px(img, x, yc + d, BLOND[1]) end end
  end
  for _, s in ipairs({ { 104, 42, 101, 53 }, { 118, 44, 116, 54 }, { 131, 46, 131, 56 }, { 100, 28, 96, 44 }, { 114, 26, 112, 42 }, { 127, 26, 127, 42 } }) do
    fill(img, line(mask(), s[1], s[2], s[3], s[4], 1), BLOND[3])
  end
  ink(img, bangs)

  -- ---------------------------------------------------------------- cascos con micro
  local band = union(line(mask(), 85, 46, 90, 30, 2), line(mask(), 90, 30, 110, 19, 2),
                     line(mask(), 110, 19, 131, 23, 2), line(mask(), 131, 23, 143, 40, 2), line(mask(), 143, 40, 144, 56, 2))
  fill(img, band, DARKG[3]); ink(img, band)
  each(band, function(x, y) if not has(band, x, y - 1) then px(img, x, y, DARKG[1]) end end)
  local cup = rrect(mask(), 137, 54, 149, 76, 4)
  cel(img, cup, DARKG[2], DARKG[3], DARKG[1], 3); ink(img, cup)
  local boom = union(line(mask(), 140, 74, 134, 86, 2), line(mask(), 134, 86, 122, 90, 2))
  fill(img, boom, DARKG[3]); ink(img, boom)
  local micTip = ellipse(mask(), 120, 90, 3, 2.5)
  fill(img, micTip, DARKG[4]); ink(img, micTip); px(img, 119, 89, DARKG[1])

  -- ---------------------------------------------------------------- brazos: las dos manos en el teclado
  local function arm(shoulder, elbow, wrist, hand, up)
    local sleeve = poly(mask(), { shoulder[1], shoulder[2], { elbow[1] + 9, elbow[2] + up }, { wrist[1] + 6, wrist[2] + up },
                                  { wrist[1] - 6, wrist[2] + 4 + up }, { elbow[1] - 9, elbow[2] + 6 + up } })
    cel(img, sleeve, SHIRT[2], SHIRT[3], SHIRT[1], 4); ink(img, sleeve)
    local cuff = rrect(mask(), wrist[1] - 6, wrist[2] - 1 + up, wrist[1] + 6, wrist[2] + 3 + up, 1)
    cel(img, cuff, SHIRT[1], SHIRT[2], nil, 1); ink(img, cuff)
    local h = ellipse(mask(), hand[1], hand[2] + up, 8, 4.5)
    cel(img, h, SKIN2[2], SKIN2[3], SKIN2[1], 2)
    for i = -1, 1 do px(img, hand[1] - 3 + i * 4, hand[2] + 3 + up, SKIN2[4]) end -- dedos
    ink(img, h)
  end
  arm({ { 58, 124 }, { 76, 116 } }, { 80, 146 }, { 98, 160 }, { 104, 166 }, upL)
  arm({ { 148, 116 }, { 168, 126 } }, { 152, 148 }, { 134, 160 }, { 130, 166 }, upR)

  -- ---------------------------------------------------------------- portátil por detrás (gris, como en la referencia)
  local lap = poly(mask(), { { 4, 112 }, { 84, 112 }, { 90, 173 }, { 0, 173 } })
  cel(img, lap, LAPG[3], LAPG[4], LAPG[2], 4, 2)
  for i = 0, 4 do px(img, 40 + i, 136 + i, LAPG[2]); px(img, 50 - i, 136 + i, LAPG[2]) end -- logo
  ink(img, lap)

  save(spr, "interviewer_body_" .. frame)
end

officeBody(0)
officeBody(1)

-- ------------------------------------------------------------------ caras (solo los rasgos)
local EL_X, ER_X, EYE_Y = 98, 121, 66        -- centro de cada ojo
local MOUTH_X, MOUTH_Y = 108, 84

local function eyeOpen(img, cx, cy, w, h, iris)
  local x0, x1 = cx - w // 2, cx + (w - 1) // 2
  local top = cy - h // 2
  -- iris y pupila
  for y = top + 1, top + h - 1 do for x = x0, x1 do
    local c = (y <= top + 2) and IRIS[3] or IRIS[2]
    if y >= top + h - 2 then c = IRIS[1] end
    px(img, x, y, c)
  end end
  for y = top + 2, top + h - 3 do for x = cx - 1, cx do px(img, x, y, IRIS[4]) end end
  px(img, x0 + 1, top + 2, WHITE); px(img, x0 + 2, top + 2, WHITE); px(img, x0 + 1, top + 3, WHITE)
  px(img, x1 - 1, top + h - 3, WHITE)
  -- blanco del ojo a los lados
  for y = top + 2, top + h - 2 do px(img, x0 - 1, y, WHITE); px(img, x1 + 1, y, WHITE) end
  -- pestañas de arriba (gruesas, con ala hacia fuera) y raya de abajo
  for x = x0 - 2, x1 + 2 do px(img, x, top, LINE); if x > x0 - 2 and x < x1 + 2 then px(img, x, top + 1, LINE) end end
  local outer = (cx < 110) and x0 - 3 or x1 + 3
  px(img, outer, top - 1, LINE)
  for x = x0, x1 do px(img, x, top + h, SKIN2[4]) end
  px(img, (cx < 110) and x0 - 1 or x1 + 1, top + h - 1, LINE)
  for y = top + 1, top + h - 1 do px(img, x0 - 2, y, LINE); px(img, x1 + 2, y, LINE) end
end

local function eyesOpen(img, big)
  local h = big and 11 or 9
  eyeOpen(img, EL_X, EYE_Y, big and 8 or 7, h)
  eyeOpen(img, ER_X, EYE_Y, big and 9 or 8, h)
end

-- Ojos cerrados en arco: "happy" hacia arriba (^ ^), "blink" hacia abajo.
local function eyesArc(img, up)
  for _, e in ipairs({ { EL_X, 8 }, { ER_X, 9 } }) do
    local cx, w = e[1], e[2]
    for i = 0, w do
      local t = i / w
      local dy = math.floor(2.5 * math.sin(math.pi * t) + 0.5)
      local y = up and (EYE_Y + 1 - dy) or (EYE_Y + dy)
      local x = cx - w // 2 + i
      px(img, x, y, LINE); px(img, x, y + 1, LINE)
    end
    local outer = (cx < 110) and cx - w // 2 - 1 or cx + w // 2 + 1
    px(img, outer, up and EYE_Y + 2 or EYE_Y - 1, LINE)
  end
end

local function eyesHalf(img)
  for _, e in ipairs({ { EL_X, 7 }, { ER_X, 8 } }) do
    local cx, w = e[1], e[2]
    local x0, x1 = cx - w // 2, cx + (w - 1) // 2
    for x = x0 - 2, x1 + 2 do px(img, x, EYE_Y, LINE); px(img, x, EYE_Y + 1, LINE) end
    for y = EYE_Y + 2, EYE_Y + 4 do for x = x0, x1 do px(img, x, y, (y == EYE_Y + 2) and IRIS[3] or IRIS[2]) end end
    for x = cx - 1, cx do px(img, x, EYE_Y + 2, IRIS[4]); px(img, x, EYE_Y + 3, IRIS[4]) end
    px(img, x0 - 1, EYE_Y + 3, WHITE); px(img, x1 + 1, EYE_Y + 3, WHITE)
    for x = x0, x1 do px(img, x, EYE_Y + 5, SKIN2[4]) end
  end
end

local function eyesNarrow(img)   -- enfadada: párpado de arriba inclinado hacia dentro
  eyesOpen(img)
  for i = 0, 3 do
    px(img, EL_X - 4 + i * 2, EYE_Y - 4 + i, LINE); px(img, EL_X - 3 + i * 2, EYE_Y - 4 + i, LINE)
    px(img, ER_X + 4 - i * 2, EYE_Y - 4 + i, LINE); px(img, ER_X + 3 - i * 2, EYE_Y - 4 + i, LINE)
  end
end

local function brows(img, dy, kind)
  local c = BLOND[4]
  if kind == "angry" then
    fill(img, line(mask(), EL_X - 6, EYE_Y - 11 + dy, EL_X + 4, EYE_Y - 7 + dy, 2), c)
    fill(img, line(mask(), ER_X + 6, EYE_Y - 11 + dy, ER_X - 4, EYE_Y - 7 + dy, 2), c)
  elseif kind == "flat" then
    fill(img, line(mask(), EL_X - 5, EYE_Y - 8 + dy, EL_X + 4, EYE_Y - 8 + dy, 1), c)
    fill(img, line(mask(), ER_X - 4, EYE_Y - 8 + dy, ER_X + 5, EYE_Y - 8 + dy, 1), c)
  else
    fill(img, line(mask(), EL_X - 5, EYE_Y - 8 + dy, EL_X, EYE_Y - 10 + dy, 1), c)
    fill(img, line(mask(), EL_X, EYE_Y - 10 + dy, EL_X + 4, EYE_Y - 9 + dy, 1), c)
    fill(img, line(mask(), ER_X - 4, EYE_Y - 9 + dy, ER_X + 1, EYE_Y - 10 + dy, 1), c)
    fill(img, line(mask(), ER_X + 1, EYE_Y - 10 + dy, ER_X + 6, EYE_Y - 8 + dy, 1), c)
  end
end

local BLUSH2 = app.pixelColor.rgba(240, 110, 120, 110)
local function blush(img)
  for _, c in ipairs({ { 92, 76 }, { 124, 76 } }) do
    fill(img, ellipse(mask(), c[1], c[2], 5, 2), BLUSH2)
    for i = 0, 2 do px(img, c[1] - 2 + i * 2, c[2] - 1, hex("ec7480", 170)); px(img, c[1] - 3 + i * 2, c[2], hex("ec7480", 170)) end
  end
end

local function mouth(img, kind)
  local x, y = MOUTH_X, MOUTH_Y
  if kind == "smile" then
    px(img, x - 4, y - 1, LIP[3]); px(img, x - 3, y, LIP[3])
    for i = -2, 2 do px(img, x + i, y + 1, LIP[3]) end
    px(img, x + 3, y, LIP[3]); px(img, x + 4, y - 1, LIP[3])
    for i = -1, 1 do px(img, x + i, y + 2, LIP[1]) end
  elseif kind == "open" then
    local m = poly(mask(), { { x - 5, y - 1 }, { x + 6, y - 1 }, { x + 3, y + 4 }, { x - 2, y + 4 } })
    fill(img, m, LIP[4])
    fill(img, intersect(m, rect(mask(), x - 3, y + 2, x + 3, y + 4)), LIP[2])
    ink(img, m)
    for i = -3, 3 do px(img, x + i, y - 1, WHITE) end
  elseif kind == "o" then
    local m = ellipse(mask(), x + 0.5, y + 1.5, 2.5, 3.2)
    fill(img, m, LIP[4]); ink(img, m); px(img, x, y + 3, LIP[2])
  elseif kind == "flat" then
    for i = -3, 3 do px(img, x + i, y + 1, SKIN2[5]) end
    px(img, x + 4, y, SKIN2[5])
  elseif kind == "frown" then
    px(img, x - 4, y + 2, LIP[3]); px(img, x - 3, y + 1, LIP[3])
    for i = -2, 2 do px(img, x + i, y, LIP[3]) end
    px(img, x + 3, y + 1, LIP[3]); px(img, x + 4, y + 2, LIP[3])
  elseif kind == "talk" then
    local m = ellipse(mask(), x + 0.5, y + 1.5, 3.5, 2.6)
    fill(img, m, LIP[4]); ink(img, m)
    for i = -1, 1 do px(img, x + i, y + 3, LIP[2]) end
  end
end

local function face(name, draw)
  local spr, img = new(IW, IH)
  draw(img)
  save(spr, "interviewer_face_" .. name)
end

face("neutral",   function(img) brows(img, 0); eyesOpen(img); mouth(img, "smile"); blush(img) end)
face("blink",     function(img) brows(img, 0); eyesArc(img, false); mouth(img, "smile"); blush(img) end)
face("happy",     function(img) brows(img, -2); eyesArc(img, true); mouth(img, "open"); blush(img) end)
face("surprised", function(img) brows(img, -4); eyesOpen(img, true); mouth(img, "o") end)
face("bored",     function(img) brows(img, 1, "flat"); eyesHalf(img); mouth(img, "flat") end)
face("angry",     function(img) brows(img, 0, "angry"); eyesNarrow(img); mouth(img, "frown") end)
face("talk",      function(img) brows(img, 0); eyesOpen(img); mouth(img, "talk"); blush(img) end)

-- ==================================================================
-- PARED DE OFICINA (mosaico) Y SUPERFICIE DE LA MESA (9-slice, borde arriba 8)
-- ==================================================================

do
  local spr, img = new(32, 32)
  for y = 0, 31 do for x = 0, 31 do
    local c = hex("ece7f2")
    if (x // 8) % 2 == 1 then c = hex("e4def0") end
    if x % 8 == 0 then c = hex("f4f0f8") end
    px(img, x, y, c)
  end end
  for _, d in ipairs({ { 4, 6 }, { 20, 22 }, { 12, 14 }, { 28, 30 } }) do px(img, d[1], d[2], hex("d8d0e6")) end
  save(spr, "wall_office")
end

do
  local spr, img = new(32, 32)
  local Ce = R.ceramic
  for y = 0, 31 do for x = 0, 31 do
    local c = Ce[2]
    if y == 0 then c = INK_SOFT elseif y <= 2 then c = Ce[1] elseif y <= 4 then c = Ce[2] elseif y == 5 then c = Ce[3]
    elseif (y % 9 == 0) then c = hex("e4e7ef") end
    px(img, x, y, c)
  end end
  save(spr, "desk_surface")
end
