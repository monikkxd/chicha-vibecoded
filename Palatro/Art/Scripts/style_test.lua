-- Palatro: PRUEBA DE ESTILO (pixel art más detallado, sombreado con cambio de tono,
-- contorno de color selectivo y luz desde arriba a la izquierda).
-- No toca el arte del juego: guarda en las carpetas que se le pasan.
--   Aseprite.exe -b --script-param out=<png> --script-param src=<aseprite> --script Art/Scripts/style_test.lua

local out = app.params.out
local src = app.params.src
assert(out and src, "Faltan los parámetros out y src")

local function hex(h, a)
  return app.pixelColor.rgba(tonumber(h:sub(1, 2), 16), tonumber(h:sub(3, 4), 16), tonumber(h:sub(5, 6), 16), a or 255)
end

-- ------------------------------------------------------------------ paleta
-- Cada rampa va de la luz (1) a la sombra más profunda. Las sombras se van hacia
-- el morado/azul y las luces hacia el amarillo, en vez de solo oscurecer.

local function ramp(list)
  local r = {}
  for i, h in ipairs(list) do r[i] = hex(h) end
  return r
end

local INK = hex("2b2140") -- "negro" morado
local WHITE = hex("ffffff")

local R = {
  paper = ramp({ "fffaf0", "f6ecd6", "e8d8b8", "c9b493", "9c8a76" }),
  cork  = ramp({ "e8bb8f", "cf9566", "ad6f4a", "84503c", "5a3540" }),
  skin  = ramp({ "ffe6cc", "f9c49e", "de9575", "ad6660" }),
  hair  = ramp({ "a8704e", "7a4a3c", "523038", "35202e" }),
  suit  = ramp({ "c3cbe0", "8f9bbd", "616d96", "3f4670", "282b4a" }),
  red   = ramp({ "ff9a85", "e8524a", "b33045", "7a1f3f" }),
  tech  = ramp({ "b8e4ff", "6fb3f5", "3f7ad6", "2c4fa0", "1f2c66" }),
  gold  = ramp({ "fff3a8", "f5c84c", "d0903a", "94582e" }),
  metal = ramp({ "f0f4f8", "c4cdd8", "8a96a8", "5a6478", "3a3f55" }),
}

-- Luz desde arriba a la izquierda y un poco de frente.
local LX, LY, LZ = -0.55, -0.65, 0.52
do local n = math.sqrt(LX * LX + LY * LY + LZ * LZ); LX, LY, LZ = LX / n, LY / n, LZ / n end

-- ------------------------------------------------------------------ utilidades

local function new(w, h)
  local spr = Sprite(w, h, ColorMode.RGB)
  return spr, spr.cels[1].image
end

local function save(spr, name, scale)
  spr:saveAs(src .. "/" .. name .. ".aseprite")
  spr:saveCopyAs(out .. "/" .. name .. ".png")
  if scale then
    spr:resize(spr.width * scale, spr.height * scale) -- vecino más cercano: los píxeles se ven grandes
    spr:saveCopyAs(out .. "/" .. name .. "_x" .. scale .. ".png")
  end
  spr:close()
end

local function px(img, x, y, c)
  if x >= 0 and y >= 0 and x < img.width and y < img.height then img:drawPixel(x, y, c) end
end

local function mask() return setmetatable({}, { __index = function(t, k) local row = {}; rawset(t, k, row); return row end }) end
local function has(m, x, y) return m[y][x] == true end

local function rrect(m, x0, y0, x1, y1, r)
  for y = y0, y1 do for x = x0, x1 do
    local dx = math.max(x0 + r - x, 0, x - (x1 - r))
    local dy = math.max(y0 + r - y, 0, y - (y1 - r))
    if dx * dx + dy * dy <= r * r + r * 0.6 then m[y][x] = true end
  end end
end

local function circle(m, cx, cy, r)
  for y = math.floor(cy - r) - 1, math.ceil(cy + r) + 1 do
    for x = math.floor(cx - r) - 1, math.ceil(cx + r) + 1 do
      local dx, dy = x + 0.5 - cx, y + 0.5 - cy
      if dx * dx + dy * dy <= r * r then m[y][x] = true end
    end
  end
end

local function each(m, fn)
  for y, row in pairs(m) do for x, v in pairs(row) do if v then fn(x, y) end end end
end

-- Sombreado de esfera posterizado: cada píxel toma un tono de la rampa según la luz.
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

-- Contorno selectivo: por arriba/izquierda (donde da la luz) más suave; por abajo/derecha, el más oscuro.
local function outline(img, m, dark, soft)
  local done = {}
  each(m, function(x, y)
    for _, d in ipairs({ { 0, -1 }, { -1, 0 }, { 1, 0 }, { 0, 1 } }) do
      local ox, oy = x + d[1], y + d[2]
      local key = ox .. "," .. oy
      if not has(m, ox, oy) and not done[key] then
        done[key] = true
        local litSide = has(m, ox + 1, oy) or has(m, ox, oy + 1)
        px(img, ox, oy, litSide and soft or dark)
      end
    end
  end)
end

local function dropShadow(img, m, dx, dy, c)
  each(m, function(x, y) if not has(m, x + dx, y + dy) or true then px(img, x + dx, y + dy, c) end end)
end

-- ==================================================================
-- 1) CARTA (48x66): ficha de papel con chincheta, franja de Tecnología y etiqueta de fichas
-- ==================================================================
do
  local W, H = 48, 66
  local spr, img = new(W, H)
  local paper = mask()
  rrect(paper, 1, 4, 44, 62, 3)

  -- sombra proyectada suave (abajo a la derecha)
  local shadow = app.pixelColor.rgba(43, 33, 64, 80)
  each(paper, function(x, y) px(img, x + 1, y + 2, shadow) end)

  -- papel: base, canto iluminado arriba/izquierda, sombra abajo/derecha
  local P = R.paper
  each(paper, function(x, y)
    local c = P[2]
    if not has(paper, x, y + 1) or not has(paper, x + 1, y) then c = P[4]
    elseif not has(paper, x, y + 2) or not has(paper, x + 2, y) then c = P[3]
    elseif not has(paper, x, y - 1) or not has(paper, x - 1, y) then c = P[1] end
    px(img, x, y, c)
  end)
  outline(img, paper, P[5], P[4])

  -- franja del sector (Tecnología) con brillo arriba y sombra que cae sobre el papel
  local T = R.tech
  for y = 10, 23 do for x = 4, 41 do
    local c = T[3]
    if y == 10 then c = T[2] elseif y == 23 then c = T[4] elseif y == 22 then c = T[4] end
    px(img, x, y, c)
  end end
  for x = 5, 18 do px(img, x, 11, T[1]) end          -- reflejo
  for x = 4, 41 do px(img, x, 24, P[3]) end          -- sombra de la franja sobre el papel
  for y = 10, 23 do px(img, 3, y, T[5]); px(img, 42, y, T[5]) end

  -- monitor dentro de la franja
  local M = R.metal
  for y = 12, 19 do for x = 7, 20 do px(img, x, y, M[4]) end end
  for y = 13, 18 do for x = 8, 19 do px(img, x, y, T[5]) end end
  px(img, 9, 14, T[1]); px(img, 10, 15, T[1]); px(img, 9, 16, T[1])             -- ">"
  for x = 11, 13 do px(img, x, 17, T[1]) end                                     -- "_"
  for x = 15, 18 do px(img, x, 14, T[2]) end; for x = 15, 17 do px(img, x, 16, T[2]) end
  px(img, 19, 13, T[2])                                                          -- brillo de pantalla
  for x = 12, 15 do px(img, x, 20, M[3]) end; for x = 10, 17 do px(img, x, 21, M[2]) end
  for x = 7, 20 do px(img, x, 12, M[3]) end

  -- medalla dorada (icono de sección) a la derecha
  local medal = mask(); circle(medal, 35.5, 16.5, 5)
  shadeSphere(img, medal, R.gold, 35, 16, 6.5, 0.3)
  outline(img, medal, R.gold[4], R.gold[3])
  px(img, 34, 15, WHITE)

  -- "texto" de la carta: título y renglones (el juego pinta el texto real encima)
  for x = 8, 36 do px(img, x, 29, P[5]); px(img, x, 30, P[5]) end
  for x = 8, 30 do px(img, x, 34, P[4]) end
  for x = 8, 34 do px(img, x, 37, P[4]) end
  for x = 8, 24 do px(img, x, 40, P[4]) end

  -- etiqueta de fichas
  local tag = mask(); rrect(tag, 8, 48, 38, 57, 3)
  each(tag, function(x, y)
    local c = T[3]
    if not has(tag, x, y - 1) then c = T[2] elseif not has(tag, x, y + 1) or not has(tag, x, y + 2) then c = T[4] end
    px(img, x, y, c)
  end)
  outline(img, tag, T[5], T[4])
  for x = 11, 16 do px(img, x, 49, T[1]) end
  local coin = mask(); circle(coin, 13.5, 52.5, 3.4)
  shadeSphere(img, coin, R.gold, 13.2, 52.2, 4.6, 0.3)
  outline(img, coin, R.gold[4], R.gold[3])
  for y = 51, 54 do for x = 19, 34 do if (x + y) % 7 ~= 0 then px(img, x, y, T[1]) end end end -- "60 fichas"

  -- chincheta roja con brillo y su sombrita
  local pin = mask(); circle(pin, 22.5, 4.5, 3.9)
  px(img, 25, 8, shadow); px(img, 26, 9, shadow)
  px(img, 22, 8, M[3]); px(img, 23, 9, M[4])
  shadeSphere(img, pin, R.red, 22, 4, 5, 0.15)
  outline(img, pin, R.red[4], R.red[3])
  px(img, 21, 3, WHITE); px(img, 22, 3, R.red[1])

  save(spr, "test_card", 8)
end

-- ==================================================================
-- 2) JOKER "El primo del jefe" (32x32): personaje chibi
-- ==================================================================
do
  local spr, img = new(32, 32)
  local body, head, ears, hair = mask(), mask(), mask(), mask()
  rrect(body, 7, 22, 24, 33, 5)
  circle(head, 16, 13, 8.6)
  circle(ears, 7.4, 14.5, 1.9); circle(ears, 24.6, 14.5, 1.9)
  -- pelo: casquete de una esfera algo mayor, con flequillo en ondas
  local hcap = mask(); circle(hcap, 16, 11.5, 9.6)
  each(hcap, function(x, y)
    local fringe = 9 + ((x % 4 == 0) and 1 or 0) + ((x > 18) and 1 or 0)
    if y <= fringe or ((x <= 8 or x >= 24) and y <= 13) then hair[y][x] = true end
  end)

  -- silueta completa para el contorno
  local all = mask()
  for _, m in ipairs({ body, head, ears, hair }) do each(m, function(x, y) all[y][x] = true end) end
  outline(img, all, INK, R.suit[5])

  -- cuerpo: traje con camisa y corbata roja
  shadeSphere(img, body, R.suit, 12, 22, 14)
  for y = 22, 26 do for x = 16 - (26 - y) // 2, 15 + (26 - y) // 2 + 1 do px(img, x, y, R.paper[2]) end end
  for y = 23, 31 do px(img, 15, y, R.red[2]); px(img, 16, y, R.red[3]) end
  px(img, 15, 23, R.red[1]); px(img, 16, 23, R.red[2]); px(img, 15, 24, R.red[1])
  for y = 23, 31 do px(img, 12, y, R.suit[4]); px(img, 19, y, R.suit[4]) end   -- solapas

  -- cabeza
  shadeSphere(img, ears, R.skin, 7, 13.5, 4, 0.25)
  shadeSphere(img, head, R.skin, 15, 12, 11.5, 0.38)
  -- sombra del pelo sobre la frente
  each(hair, function(x, y) if has(head, x, y + 1) and not has(hair, x, y + 1) then px(img, x, y + 1, R.skin[3]) end end)
  shadeSphere(img, hair, R.hair, 14, 7.5, 11, 0.22)
  for _, p in ipairs({ { 12, 5 }, { 13, 5 }, { 14, 4 }, { 11, 6 } }) do px(img, p[1], p[2], R.hair[1]) end -- brillo del pelo

  -- ojos grandes con brillo, cejas (una levantada, chulito) y rubor
  for _, e in ipairs({ 12, 19 }) do
    for y = 13, 15 do px(img, e, y, INK); px(img, e + 1, y, INK) end
    px(img, e, 13, WHITE)
    px(img, e + 1, 15, R.suit[3])
  end
  px(img, 11, 11, R.hair[3]); px(img, 12, 11, R.hair[3]); px(img, 13, 11, R.hair[3])
  px(img, 19, 10, R.hair[3]); px(img, 20, 10, R.hair[3]); px(img, 21, 11, R.hair[3])
  local blush = app.pixelColor.rgba(232, 82, 74, 110)
  px(img, 10, 17, blush); px(img, 11, 17, blush); px(img, 20, 17, blush); px(img, 21, 17, blush)
  -- sonrisa de medio lado
  px(img, 14, 18, R.skin[4]); px(img, 15, 19, R.red[3]); px(img, 16, 19, R.red[3]); px(img, 17, 19, R.red[3]); px(img, 18, 18, R.red[3])

  save(spr, "test_joker_primo", 10)
end

-- ==================================================================
-- 3) CORCHO (48x48, mosaico sin costuras): grumos agrupados con luz, no ruido suelto
-- ==================================================================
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
          if dark then wp(x, y, lit and C[3] or C[4])
          else wp(x, y, lit and C[1] or C[2]) end
        end
      end
    end
    if dark and r > 1.4 then wp(cx + 1, cy + 1, C[5]) end -- hoyito profundo
  end
  -- algunos brillos sueltos que agrupan la textura
  for i = 1, 25 do local x, y = math.random(0, N - 1), math.random(0, N - 1); wp(x, y, C[1]); wp(x + 1, y, C[1]) end

  save(spr, "test_cork", 6)
end
