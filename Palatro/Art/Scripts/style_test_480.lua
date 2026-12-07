-- Palatro: PRUEBA DE ESTILO "pixel perfect" a 480x270 (1 píxel de arte = 4x4 en 1920x1080).
-- Estilo de la referencia de Mónica: colores planos, 2-3 tonos por material, SIN contorno negro,
-- rasgos mínimos y el mismo tamaño de píxel para todo (fondo, cartas, personaje y texto).
-- No toca el arte del juego.
--   Aseprite.exe -b --script-param out=<carpeta> --script Art/Scripts/style_test_480.lua

local out = app.params.out
assert(out, "Falta el parámetro out")

local function hex(h, a)
  return app.pixelColor.rgba(tonumber(h:sub(1, 2), 16), tonumber(h:sub(3, 4), 16), tonumber(h:sub(5, 6), 16), a or 255)
end

-- ------------------------------------------------------------------ paleta (plana, pocos tonos)
local C = {
  wall = hex("ebe8f0"), wallLine = hex("e0dbe8"),
  deskTop = hex("ffffff"), desk = hex("dcdee6"), deskShadow = hex("c4c7d2"), deskFront = hex("b3b6c4"),
  paper = hex("f7f1e3"), paperShadow = hex("e4d8bf"), paperEdge = hex("c9b996"),
  textDark = hex("4a4050"), textSoft = hex("b8ab90"),
  skin = hex("f7e4ca"), skinShadow = hex("e8c8a6"), blush = hex("f2b4a6"),
  hair = hex("e6be60"), hairShadow = hex("c79a3c"), hairDark = hex("9a7232"), hairLight = hex("f7dc8e"),
  eye = hex("3a2c30"), lip = hex("d6454f"), lipLight = hex("ef7a78"),
  shirt = hex("a8caec"), shirtShadow = hex("84a8d6"), collar = hex("f5f9fd"), button = hex("dce8f6"),
  headset = hex("4a4a58"), headsetLight = hex("7c7c8c"),
  laptop = hex("8e8f98"), laptopShadow = hex("75767f"), logo = hex("b2b3bc"),
  wood = hex("5a4034"), woodLight = hex("74563f"), woodDark = hex("3e2b24"),
  white = hex("ffffff"), gold = hex("f2c14e"),
  pin = hex("d6454f"), pinLight = hex("f08a84"),
  tech = hex("5f9ee8"), techShadow = hex("4a80c8"), techLight = hex("9cc8f4"),
  crea = hex("b47ade"), creaShadow = hex("9460c0"),
  sales = hex("f2a04c"), salesShadow = hex("d07e34"),
  ops = hex("6cc07a"), opsShadow = hex("4ea060"),
  slot = hex("f4f1ea", 150), slotDash = hex("a89cb4"),
  closed = hex("d8d4e0"), closedLine = hex("cac4d4"),
  blue = hex("4f86d9"), blueShadow = hex("3a6ab8"), red = hex("d9564a"), redShadow = hex("b03e36"),
  chips = hex("4f86d9"), mult = hex("d9564a"),
}

local function new(w, h)
  local spr = Sprite(w, h, ColorMode.RGB)
  return spr, spr.cels[1].image
end
local function px(img, x, y, c) if x >= 0 and y >= 0 and x < img.width and y < img.height then img:drawPixel(x, y, c) end end
local function rect(img, x0, y0, x1, y1, c) for y = y0, y1 do for x = x0, x1 do px(img, x, y, c) end end end
local function hline(img, x0, x1, y, c) for x = x0, x1 do px(img, x, y, c) end end
local function vline(img, x, y0, y1, c) for y = y0, y1 do px(img, x, y, c) end end
local function list(img, pts, c) for _, p in ipairs(pts) do px(img, p[1], p[2], c) end end
local function ellipseFill(img, cx, cy, rx, ry, c, test)
  for y = math.floor(cy - ry) - 1, math.ceil(cy + ry) + 1 do
    for x = math.floor(cx - rx) - 1, math.ceil(cx + rx) + 1 do
      local dx, dy = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
      if dx * dx + dy * dy <= 1 and (not test or test(x, y)) then px(img, x, y, c) end
    end
  end
end
local function saveSprite(spr, name) spr:saveCopyAs(out .. "/" .. name .. ".png"); return spr end

-- ------------------------------------------------------------------ fuente provisional 3x5 y 5x7
local F35 = {
  A = { "###", "#.#", "###", "#.#", "#.#" }, B = { "##.", "#.#", "##.", "#.#", "##." },
  C = { "###", "#..", "#..", "#..", "###" }, D = { "##.", "#.#", "#.#", "#.#", "##." },
  E = { "###", "#..", "##.", "#..", "###" }, F = { "###", "#..", "##.", "#..", "#.." },
  G = { "###", "#..", "#.#", "#.#", "###" }, H = { "#.#", "#.#", "###", "#.#", "#.#" },
  I = { "###", ".#.", ".#.", ".#.", "###" }, L = { "#..", "#..", "#..", "#..", "###" },
  M = { "#.#", "###", "###", "#.#", "#.#" }, N = { "##.", "#.#", "#.#", "#.#", "#.#" },
  O = { "###", "#.#", "#.#", "#.#", "###" }, P = { "###", "#.#", "###", "#..", "#.." },
  R = { "##.", "#.#", "##.", "#.#", "#.#" }, S = { "###", "#..", "###", "..#", "###" },
  T = { "###", ".#.", ".#.", ".#.", ".#." }, U = { "#.#", "#.#", "#.#", "#.#", "###" },
  V = { "#.#", "#.#", "#.#", "#.#", ".#." }, X = { "#.#", "#.#", ".#.", "#.#", "#.#" },
  Y = { "#.#", "#.#", ".#.", ".#.", ".#." }, ["0"] = { "###", "#.#", "#.#", "#.#", "###" },
  ["1"] = { ".#.", "##.", ".#.", ".#.", "###" }, ["2"] = { "###", "..#", "###", "#..", "###" },
  ["3"] = { "###", "..#", "###", "..#", "###" }, ["4"] = { "#.#", "#.#", "###", "..#", "..#" },
  ["5"] = { "###", "#..", "###", "..#", "###" }, ["6"] = { "###", "#..", "###", "#.#", "###" },
  ["8"] = { "###", "#.#", "###", "#.#", "###" }, ["9"] = { "###", "#.#", "###", "..#", "###" },
  ["."] = { "...", "...", "...", "...", ".#." }, ["/"] = { "..#", "..#", ".#.", "#..", "#.." },
  [" "] = { "...", "...", "...", "...", "..." }, ["x"] = { "...", "#.#", ".#.", "#.#", "..." },
  ["€"] = { ".##", "#..", "###", "#..", ".##" },
}
local function text(img, s, x, y, c, scale)
  scale = scale or 1
  for i = 1, #s do
    local ch = s:sub(i, i)
    local g = F35[ch] or F35[" "]
    for gy = 1, 5 do for gx = 1, 3 do
      if g[gy]:sub(gx, gx) == "#" then rect(img, x + (gx - 1) * scale, y + (gy - 1) * scale, x + gx * scale - 1, y + gy * scale - 1, c) end
    end end
    x = x + 4 * scale
  end
end
local function textWidth(s, scale) return #s * 4 * (scale or 1) - (scale or 1) end

-- ==================================================================
-- PIEZAS
-- ==================================================================

-- Icono de sector 8x8 (monitor, paleta, gráfica, caja), plano.
local function sectorIcon(img, x, y, kind)
  if kind == "tech" then
    rect(img, x, y, x + 7, y + 5, C.white); rect(img, x + 1, y + 1, x + 6, y + 4, C.techShadow)
    px(img, x + 2, y + 2, C.techLight); px(img, x + 3, y + 3, C.techLight)
    rect(img, x + 3, y + 6, x + 4, y + 6, C.white); rect(img, x + 2, y + 7, x + 5, y + 7, C.white)
  elseif kind == "crea" then
    ellipseFill(img, x + 4, y + 4, 4, 3.5, C.white)
    px(img, x + 2, y + 3, C.red); px(img, x + 4, y + 2, C.tech); px(img, x + 6, y + 3, C.gold); px(img, x + 3, y + 5, C.ops)
  elseif kind == "sales" then
    rect(img, x, y + 5, x + 1, y + 7, C.white); rect(img, x + 3, y + 3, x + 4, y + 7, C.white); rect(img, x + 6, y + 1, x + 7, y + 7, C.white)
  else
    rect(img, x, y + 2, x + 7, y + 7, C.white); rect(img, x + 3, y + 2, x + 4, y + 7, C.opsShadow); hline(img, x + 1, x + 6, y + 1, C.white)
  end
end

-- Carta de la mano 40x64: papel plano con borde de tono, franja de sector, chincheta y fichas.
local SECTORS = {
  tech = { C.tech, C.techShadow }, crea = { C.crea, C.creaShadow },
  sales = { C.sales, C.salesShadow }, ops = { C.ops, C.opsShadow },
}
local function card(img, x, y, sector, title, chips)
  local W, H = 40, 64
  local col = SECTORS[sector]
  -- papel con esquinas recortadas, borde de un tono más oscuro (no negro) y sombra de 1 px
  rect(img, x + 1, y + 1, x + W, y + H, C.paperEdge)               -- sombra proyectada
  rect(img, x, y, x + W - 1, y + H - 1, C.paperEdge)
  rect(img, x + 1, y + 1, x + W - 2, y + H - 2, C.paper)
  hline(img, x + 1, x + W - 2, y + H - 2, C.paperShadow); vline(img, x + W - 2, y + 1, y + H - 2, C.paperShadow)
  for _, p in ipairs({ { x, y }, { x + W - 1, y }, { x, y + H - 1 }, { x + W - 1, y + H - 1 } }) do px(img, p[1], p[2], C.wall) end
  -- franja del sector con su icono
  rect(img, x + 2, y + 5, x + W - 3, y + 16, col[1]); hline(img, x + 2, x + W - 3, y + 16, col[2])
  sectorIcon(img, x + 4, y + 7, sector)
  -- chincheta
  rect(img, x + 19, y - 1, x + 21, y + 1, C.pin); px(img, x + 19, y - 1, C.pinLight); px(img, x + 20, y + 2, C.laptopShadow)
  -- título (2 líneas) y fichas
  local lines = { title[1], title[2] }
  for i, l in ipairs(lines) do
    if l then text(img, l, x + math.floor((W - textWidth(l)) / 2), y + 20 + (i - 1) * 7, C.textDark) end
  end
  rect(img, x + 4, y + H - 13, x + W - 5, y + H - 5, col[1]); hline(img, x + 4, x + W - 5, y + H - 5, col[2])
  local t = chips .. " F"
  text(img, t, x + math.floor((W - textWidth(t)) / 2), y + H - 11, C.white)
end

-- Entrevistadora (unos 56x52), estilo de la referencia: plano, sin contorno, rasgos mínimos.
local function interviewer(img, ox, oy, expr, typing)
  local function P(x, y, c) px(img, ox + x, oy + y, c) end
  local function R(x0, y0, x1, y1, c) rect(img, ox + x0, oy + y0, ox + x1, oy + y1, c) end
  local function E(cx, cy, rx, ry, c, t) ellipseFill(img, ox + cx, oy + cy, rx, ry, c, t and function(x, y) return t(x - ox, y - oy) end) end

  -- pelo de atrás (melena hasta los hombros, con puntas)
  E(34.5, 15, 10.5, 11.5, C.hair)
  R(23, 15, 27, 35, C.hair); R(42, 15, 46, 33, C.hair)
  R(45, 15, 46, 33, C.hairShadow); R(42, 20, 43, 33, C.hairShadow)
  list(img, {}, C.hair)
  P(23, 36, C.hair); P(25, 36, C.hair); P(27, 36, C.hair); P(43, 34, C.hairShadow); P(45, 34, C.hairShadow)
  vline(img, ox + 24, oy + 18, oy + 34, C.hairDark); vline(img, ox + 44, oy + 18, oy + 32, C.hairDark)

  -- camisa (hombros anchos), con el lado derecho en sombra
  local rows = { [28] = { 27, 41 }, [29] = { 24, 44 }, [30] = { 22, 46 } }
  for y = 28, 51 do
    local r = rows[y] or { 20, 48 }
    for x = r[1], r[2] do P(x, y, (x >= 41) and C.shirtShadow or C.shirt) end
  end
  -- mangas (líneas de pliegue) y tapeta con botones
  for i = 0, 14 do P(25 + math.floor(i / 5), 32 + i, C.shirtShadow); P(43 - math.floor(i / 5), 32 + i, C.shirtShadow) end
  vline(img, ox + 34, oy + 30, oy + 51, C.shirtShadow)
  for _, by in ipairs({ 33, 38, 43 }) do P(35, by, C.button) end
  -- cuello de la camisa en V y cuello
  R(31, 24, 37, 28, C.skin); R(31, 24, 37, 25, C.skinShadow)
  list(img, {}, C.collar)
  for _, p in ipairs({ { 30, 27 }, { 31, 27 }, { 31, 28 }, { 32, 28 }, { 32, 29 }, { 38, 27 }, { 37, 27 }, { 37, 28 }, { 36, 28 }, { 36, 29 } }) do P(p[1], p[2], C.collar) end
  P(33, 29, C.skin); P(34, 29, C.skin); P(35, 29, C.skin); P(34, 30, C.skin)

  -- cara (sin contorno), barbilla afinada y lado derecho en sombra
  E(34.5, 17, 7.6, 8.6, C.skin, function(x, y)
    if y >= 23 and math.abs(x + 0.5 - 34.5) > 5 then return false end
    if y >= 25 and math.abs(x + 0.5 - 34.5) > 3 then return false end
    return true
  end)
  for y = 12, 24 do P(41, y, C.skinShadow); if y >= 18 then P(40, y, C.skinShadow) end end
  -- flequillo con mechones y laterales sobre la cara
  local fringe = { [27] = 14, [28] = 12, [29] = 11, [30] = 13, [31] = 11, [32] = 10, [33] = 12, [34] = 10,
                   [35] = 11, [36] = 13, [37] = 11, [38] = 10, [39] = 12, [40] = 11, [41] = 13, [42] = 15 }
  for x = 25, 44 do
    local fy = fringe[x] or 22
    for y = 4, fy do
      local c = C.hair
      if x >= 39 then c = C.hairShadow end
      if y == 6 and x >= 29 and x <= 34 then c = C.hairLight end
      P(x, y, c)
    end
  end
  for y = 12, 22 do P(26, y, C.hair); P(27, y, (y > 16) and C.hair or C.hair); P(42, y, C.hairShadow); P(43, y, C.hairShadow) end
  hline(img, ox + 28, ox + 40, oy + 9, C.hair)

  -- cascos con micro
  for _, p in ipairs({ { 25, 8 }, { 25, 7 }, { 26, 6 }, { 27, 5 }, { 28, 4 }, { 29, 3 }, { 30, 3 }, { 31, 3 }, { 32, 3 }, { 33, 3 },
                       { 34, 3 }, { 35, 3 }, { 36, 3 }, { 37, 3 }, { 38, 3 }, { 39, 3 }, { 40, 4 }, { 41, 4 }, { 42, 5 }, { 43, 6 }, { 44, 7 }, { 44, 8 }, { 44, 9 }, { 44, 10 }, { 44, 11 } }) do
    P(p[1], p[2], C.headset)
  end
  R(43, 12, 46, 18, C.headset); P(44, 13, C.headsetLight); P(44, 14, C.headsetLight)
  for _, p in ipairs({ { 43, 19 }, { 42, 20 }, { 41, 20 }, { 40, 21 }, { 39, 21 } }) do P(p[1], p[2], C.headset) end
  P(38, 21, C.headsetLight)

  -- rasgos según la expresión
  P(35, 19, C.skinShadow) -- nariz: un píxel
  P(29, 20, C.blush); P(30, 20, C.blush); P(38, 20, C.blush); P(39, 20, C.blush)
  if expr == "happy" then
    -- ojos cerrados sonriendo (como en la referencia): línea con las puntas hacia abajo
    hline(img, ox + 29, ox + 32, oy + 16, C.eye); P(28, 17, C.eye)
    hline(img, ox + 36, ox + 39, oy + 16, C.eye); P(40, 17, C.eye)
    hline(img, ox + 33, ox + 36, oy + 22, C.lip); P(34, 23, C.lipLight); P(35, 23, C.lipLight)
  else
    -- neutral: ojos abiertos de 2x2 con pestaña
    hline(img, ox + 28, ox + 32, oy + 15, C.eye); R(30, 16, 31, 17, C.eye); P(30, 16, C.white)
    hline(img, ox + 36, ox + 40, oy + 15, C.eye); R(37, 16, 38, 17, C.eye); P(37, 16, C.white)
    hline(img, ox + 33, ox + 36, oy + 22, C.lip); P(34, 22, C.lipLight)
  end

  -- manos tecleando (a la derecha del portátil) y puños blancos
  local l, r = typing and -1 or 0, typing and 0 or -1
  R(24, 46 + l, 29, 46 + l, C.collar); R(24, 47 + l, 29, 49 + l, C.skin); P(29, 49 + l, C.skinShadow)
  R(36, 46 + r, 41, 46 + r, C.collar); R(36, 47 + r, 41, 49 + r, C.skin); P(41, 49 + r, C.skinShadow)

  -- portátil por detrás
  R(1, 33, 23, 51, C.laptop); R(22, 33, 23, 51, C.laptopShadow); R(1, 50, 23, 51, C.laptopShadow)
  P(10, 40, C.logo); P(11, 41, C.logo); P(12, 42, C.logo); P(13, 41, C.logo); P(14, 40, C.logo)
end

-- ==================================================================
-- PANTALLA DE PRUEBA 480x270
-- ==================================================================
local W, H = 480, 270
local spr, img = new(W, H)

-- pared con rayas finas
for y = 0, H - 1 do for x = 0, W - 1 do px(img, x, y, (x % 8 == 0) and C.wallLine or C.wall) end end

-- mesa a lo ancho de abajo
local DESK = 188
hline(img, 0, W - 1, DESK, C.deskTop); hline(img, 0, W - 1, DESK + 1, C.deskTop)
rect(img, 0, DESK + 2, W - 1, H - 1, C.desk)
hline(img, 0, W - 1, DESK + 2, C.deskShadow)
rect(img, 0, H - 4, W - 1, H - 1, C.deskFront)

-- barra superior de madera
rect(img, 0, 0, W - 1, 22, C.wood); hline(img, 0, W - 1, 0, C.woodLight); hline(img, 0, W - 1, 22, C.woodDark)
text(img, "TALLERES PEPE", 6, 4, C.white); text(img, "BUSCA TECNOLOGIA", 6, 13, C.textSoft)
local score = "3240 / 9000"
text(img, score, math.floor((W - textWidth(score, 2)) / 2), 6, C.white, 2)
text(img, "TIRADA 2/3", W - 6 - textWidth("TIRADA 2/3"), 4, C.white); text(img, "6 €", W - 6 - textWidth("6 €"), 13, C.gold)

-- huecos del CV: 3 columnas x 3 huecos, con cabecera
local cols = { { "FORMACION", "tech", { "MASTER", "TEC" }, 60 }, { "EXPERIENCIA", "crea", { "5 ANOS", "CREA" }, 50 }, { "HABILIDADES", "sales", { "NEGOCIA", "EXPERTO" }, 50 } }
for i, col in ipairs(cols) do
  local x = 8 + (i - 1) * 118
  rect(img, x, 28, x + 110, 38, C.paper); hline(img, x, x + 110, 38, C.paperShadow)
  text(img, col[1], x + math.floor((110 - textWidth(col[1])) / 2), 31, C.textDark)
  for s = 0, 2 do
    local y = 42 + s * 48
    if s == 2 then
      rect(img, x, y, x + 110, y + 43, C.closed)
      for k = 0, 110, 6 do for d = 0, 43 do local xx = x + k + d; if xx <= x + 110 and (d % 6 < 1) then end end end
      for yy = y, y + 43 do for xx = x, x + 110 do if (xx + yy) % 6 == 0 then px(img, xx, yy, C.closedLine) end end end
      text(img, "CERRADO", x + math.floor((110 - textWidth("CERRADO")) / 2), y + 19, C.textSoft)
    else
      -- hueco abierto: papel translúcido y borde punteado
      for yy = y, y + 43 do for xx = x, x + 110 do
        local edge = (yy == y or yy == y + 43 or xx == x or xx == x + 110)
        if edge then if ((xx + yy) // 2) % 2 == 0 then px(img, xx, yy, C.slotDash) end else px(img, xx, yy, hex("f4f1ea")) end
      end end
      if s == 0 then
        -- carta apaisada colocada
        rect(img, x + 3, y + 3, x + 107, y + 40, C.paperEdge); rect(img, x + 4, y + 4, x + 106, y + 39, C.paper)
        local sc = SECTORS[col[2]]
        rect(img, x + 4, y + 4, x + 20, y + 39, sc[1]); vline(img, x + 20, y + 4, y + 39, sc[2])
        sectorIcon(img, x + 8, y + 17, col[2])
        text(img, col[3][1], x + 25, y + 13, C.textDark); text(img, col[3][2], x + 25, y + 21, C.textSoft)
        rect(img, x + 86, y + 15, x + 103, y + 27, sc[1]); hline(img, x + 86, x + 103, y + 27, sc[2])
        text(img, tostring(col[4]), x + 95 - math.floor(textWidth(tostring(col[4])) / 2), y + 19, C.white)
      else
        text(img, "HUECO 2", x + math.floor((110 - textWidth("HUECO 2")) / 2), y + 14, C.textSoft)
        text(img, "x1", x + math.floor((110 - textWidth("x1", 2)) / 2), y + 22, C.textDark, 2)
      end
    end
  end
end

-- fichas x mult
rect(img, 366, 28, 410, 54, C.chips); hline(img, 366, 410, 54, C.blueShadow); text(img, "FICHAS", 377, 31, C.white); text(img, "540", 377, 40, C.white, 2)
text(img, "x", 416, 37, C.textDark, 2)
rect(img, 428, 28, 472, 54, C.mult); hline(img, 428, 472, 54, C.redShadow); text(img, "MULT", 443, 31, C.white); text(img, "6", 446, 40, C.white, 2)

-- entrevistadora sobre la mesa, a la derecha
interviewer(img, 368, DESK - 52, "happy", false)

-- mano de 5 cartas sobre la mesa
local hand = { { "tech", { "PYTHON", "BASICO" }, 20 }, { "crea", { "CURSO", "CREA" }, 20 }, { "sales", { "5 ANOS", "VENTAS" }, 50 },
               { "ops", { "INGLES", "B2" }, 30 }, { "tech", { "8 ANOS", "TEC" }, 80 } }
for i, c in ipairs(hand) do card(img, 10 + (i - 1) * 46, DESK + 8 + ((i == 3) and -6 or 0), c[1], c[2], c[3]) end

-- botones
rect(img, 252, DESK + 10, 332, DESK + 36, C.blue); rect(img, 252, DESK + 34, 332, DESK + 36, C.blueShadow)
text(img, "ENVIAR CV", 292 - math.floor(textWidth("ENVIAR CV") / 2), DESK + 19, C.white)
rect(img, 252, DESK + 42, 332, DESK + 64, C.red); rect(img, 252, DESK + 62, 332, DESK + 64, C.redShadow)
text(img, "DESCARTAR", 292 - math.floor(textWidth("DESCARTAR") / 2), DESK + 50, C.white)

spr:saveCopyAs(out .. "/mockup_480x270.png")
spr:resize(W * 4, H * 4)
spr:saveCopyAs(out .. "/mockup_1920x1080.png")
spr:close()

-- piezas sueltas (ampliadas x8 para verlas bien)
do
  local s, i = new(42, 66)
  for y = 0, 65 do for x = 0, 41 do px(i, x, y, C.wall) end end
  card(i, 0, 1, "tech", { "MASTER", "TEC" }, 60)
  s:resize(42 * 8, 66 * 8); s:saveCopyAs(out .. "/pieza_carta_x8.png"); s:close()
end
for _, e in ipairs({ "happy", "neutral" }) do
  local s, i = new(56, 54)
  for y = 0, 53 do for x = 0, 55 do px(i, x, y, C.wall) end end
  interviewer(i, 0, 1, e, false)
  s:resize(56 * 8, 54 * 8); s:saveCopyAs(out .. "/pieza_entrevistadora_" .. e .. "_x8.png"); s:close()
end
