-- Palatro: MAQUETA del CV como papel desplegable (mecánica de documentos tipo mostrador/mesa).
-- Mismo estilo y rejilla que style_test_480.lua (480x270, 1 píxel de arte = 4x4 en 1920x1080).
-- No toca el arte del juego.
--   Aseprite.exe -b --script-param out=<carpeta> --script Art/Scripts/cv_paper_mockup.lua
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
-- MAQUETA: EL CV COMO PAPEL DESPLEGABLE (mecánica de documentos)
-- ==================================================================
-- letras que faltaban en la fuente provisional
F35.J = { "..#", "..#", "..#", "#.#", "###" }; F35.K = { "#.#", "#.#", "##.", "#.#", "#.#" }
F35.Q = { "###", "#.#", "#.#", "###", "..#" }; F35.W = { "#.#", "#.#", "###", "###", "#.#" }
F35.Z = { "###", "..#", ".#.", "#..", "###" }; F35["7"] = { "###", "..#", ".#.", ".#.", ".#." }
F35[":"] = { "...", ".#.", "...", ".#.", "..." }; F35["!"] = { ".#.", ".#.", ".#.", "...", ".#." }
F35["?"] = { "###", "..#", ".##", "...", ".#." }; F35["-"] = { "...", "...", "###", "...", "..." }
F35[","] = { "...", "...", "...", ".#.", "#.." }; F35["("] = { ".#.", "#..", "#..", "#..", ".#." }
F35[")"] = { ".#.", "..#", "..#", "..#", ".#." }

C.tray = hex("9aa0b0"); C.trayLight = hex("b8bdca"); C.trayDark = hex("7a8092")
C.crease = hex("ebe2cc"); C.ink = hex("8a7e92"); C.photo = hex("d8d4e0"); C.photoDark = hex("b4aec2")
C.hint = hex("a89cb4"); C.hl = hex("f2c14e"); C.shadow = hex("cfcad8")

local W, H, DESK = 480, 270, 188

local function centered(img, s, cx, y, c, scale) text(img, s, cx - math.floor(textWidth(s, scale) / 2), y, c, scale) end

-- borde punteado (2 px encendido, 2 apagado)
local function dashed(img, x0, y0, x1, y1, c)
  for x = x0, x1 do if (x // 2) % 2 == 0 then px(img, x, y0, c); px(img, x, y1, c) end end
  for y = y0, y1 do if (y // 2) % 2 == 0 then px(img, x0, y, c); px(img, x1, y, c) end end
end

-- Fondo común: pared, mesa, barra superior, fichas x mult y entrevistadora.
local function room(img, expr)
  for y = 0, H - 1 do for x = 0, W - 1 do px(img, x, y, (x % 8 == 0) and C.wallLine or C.wall) end end
  hline(img, 0, W - 1, DESK, C.deskTop); hline(img, 0, W - 1, DESK + 1, C.deskTop)
  rect(img, 0, DESK + 2, W - 1, H - 1, C.desk); hline(img, 0, W - 1, DESK + 2, C.deskShadow)
  rect(img, 0, H - 4, W - 1, H - 1, C.deskFront)
  rect(img, 0, 0, W - 1, 22, C.wood); hline(img, 0, W - 1, 0, C.woodLight); hline(img, 0, W - 1, 22, C.woodDark)
  text(img, "TALLERES PEPE", 6, 4, C.white); text(img, "BUSCA TECNOLOGIA", 6, 13, C.textSoft)
  centered(img, "3240 / 9000", W // 2, 6, C.white, 2)
  text(img, "TIRADA 2/3", W - 6 - textWidth("TIRADA 2/3"), 4, C.white); text(img, "6 €", W - 6 - textWidth("6 €"), 13, C.gold)
  rect(img, 366, 28, 410, 54, C.chips); hline(img, 366, 410, 54, C.blueShadow); text(img, "FICHAS", 377, 31, C.white); text(img, "540", 377, 40, C.white, 2)
  text(img, "x", 416, 37, C.textDark, 2)
  rect(img, 428, 28, 472, 54, C.mult); hline(img, 428, 472, 54, C.redShadow); text(img, "MULT", 443, 31, C.white); text(img, "6", 446, 40, C.white, 2)
  interviewer(img, 368, DESK - 52, expr or "neutral", false)
end

-- Bandeja de entrada sobre la mesa (donde vive el CV doblado).
local TRAY = { x = 8, y = 196 }
local function trayBack(img)
  local x, y = TRAY.x, TRAY.y
  rect(img, x, y + 6, x + 47, y + 66, C.trayDark)        -- fondo
  rect(img, x + 2, y + 8, x + 45, y + 64, C.tray)
end
-- El frente bajo de la bandeja va por delante del CV (el papel asoma por arriba).
local function trayFront(img, label)
  local x, y = TRAY.x, TRAY.y
  rect(img, x, y + 52, x + 47, y + 66, C.trayLight)      -- frente bajo de la bandeja
  hline(img, x, x + 47, y + 52, C.white); hline(img, x, x + 47, y + 66, C.trayDark)
  if label then centered(img, label, x + 24, y + 57, C.trayDark) end
end

-- CV doblado 32x40: tres cuerpos con dos pliegues, foto, "CV" y líneas de texto.
local function cvFolded(img, x, y, stamp)
  rect(img, x + 1, y + 1, x + 32, y + 40, C.paperEdge)   -- sombra
  rect(img, x, y, x + 31, y + 39, C.paperEdge); rect(img, x + 1, y + 1, x + 30, y + 38, C.paper)
  hline(img, x + 1, x + 30, y + 13, C.crease); hline(img, x + 1, x + 30, y + 26, C.crease)
  hline(img, x + 1, x + 30, y + 14, C.paperShadow); hline(img, x + 1, x + 30, y + 27, C.paperShadow)
  rect(img, x + 3, y + 3, x + 10, y + 11, C.photo); rect(img, x + 5, y + 4, x + 8, y + 7, C.photoDark); rect(img, x + 4, y + 8, x + 9, y + 11, C.photoDark)
  text(img, "CV", x + 14, y + 5, C.textDark, 2)
  for i = 0, 2 do hline(img, x + 4, x + 27 - i * 5, y + 17 + i * 3, C.ink) end
  for i = 0, 2 do hline(img, x + 4, x + 25 - i * 4, y + 30 + i * 3, C.ink) end
  if stamp then
    -- sello CONTRATADO en diagonal simplificado: caja roja con texto
    rect(img, x + 3, y + 22, x + 28, y + 30, C.red); rect(img, x + 4, y + 23, x + 27, y + 29, C.paper)
    centered(img, "OK!", x + 16, y + 24, C.red)
  end
end

-- CV a medio desplegar (fotograma intermedio): cuerpo de arriba ya abierto, el resto aún doblado.
local function cvHalf(img, x, y)
  rect(img, x + 1, y + 1, x + 48, y + 56, C.paperEdge)
  rect(img, x, y, x + 47, y + 55, C.paperEdge); rect(img, x + 1, y + 1, x + 46, y + 54, C.paper)
  rect(img, x + 1, y + 28, x + 46, y + 54, C.paperShadow)  -- solapa que aún cae (en sombra)
  hline(img, x + 1, x + 46, y + 27, C.crease)
  rect(img, x + 4, y + 4, x + 13, y + 14, C.photo); rect(img, x + 6, y + 5, x + 10, y + 9, C.photoDark); rect(img, x + 5, y + 10, x + 12, y + 14, C.photoDark)
  text(img, "CV", x + 18, y + 6, C.textDark, 2)
  for i = 0, 2 do hline(img, x + 4, x + 42 - i * 6, y + 18 + i * 3, C.ink) end
end

-- Carta apaisada (como se ve colocada dentro del CV): 92x24.
local function placed(img, x, y, sector, l1, l2, chips)
  local sc = SECTORS[sector]
  rect(img, x, y, x + 91, y + 23, C.paperEdge); rect(img, x + 1, y + 1, x + 90, y + 22, C.paper)
  rect(img, x + 1, y + 1, x + 14, y + 22, sc[1]); vline(img, x + 14, y + 1, y + 22, sc[2])
  sectorIcon(img, x + 4, y + 8, sector)
  text(img, l1, x + 18, y + 5, C.textDark); text(img, l2, x + 18, y + 13, C.textSoft)
  rect(img, x + 72, y + 6, x + 88, y + 17, sc[1]); hline(img, x + 72, x + 88, y + 17, sc[2])
  centered(img, tostring(chips), x + 80, y + 9, C.white)
end

-- CV abierto, grande, en la zona de lectura: 330x156.
local function cvOpen(img, x, y, hover)
  local w, h = 330, 156
  rect(img, x + 2, y + 2, x + w + 1, y + h + 1, C.shadow)                -- sombra sobre la pared
  rect(img, x, y, x + w - 1, y + h - 1, C.paperEdge); rect(img, x + 1, y + 1, x + w - 2, y + h - 2, C.paper)
  hline(img, x + 1, x + w - 2, y + h - 2, C.paperShadow); vline(img, x + w - 2, y + 1, y + h - 2, C.paperShadow)
  -- pliegues de cuando estaba doblado (muy suaves)
  for _, cy in ipairs({ 52, 104 }) do hline(img, x + 1, x + w - 2, y + cy, C.crease) end
  -- cabecera: foto, nombre, título (la cabecera es el "asa" para arrastrar el papel)
  rect(img, x + 6, y + 5, x + 19, y + 20, C.photo); rect(img, x + 9, y + 7, x + 16, y + 13, C.photoDark); rect(img, x + 8, y + 14, x + 17, y + 20, C.photoDark)
  text(img, "CURRICULUM VITAE", x + 26, y + 6, C.textDark, 2)
  hline(img, x + 26, x + 96, y + 19, C.ink); hline(img, x + 102, x + 140, y + 19, C.ink)
  text(img, "OFERTA: TALLERES PEPE", x + w - 6 - textWidth("OFERTA: TALLERES PEPE"), y + 7, C.textSoft)
  text(img, "BUSCA TECNOLOGIA", x + w - 6 - textWidth("BUSCA TECNOLOGIA"), y + 15, C.tech)
  hline(img, x + 4, x + w - 5, y + 25, C.paperShadow)
  -- tres secciones con sus huecos
  local cols = { { "FORMACION" }, { "EXPERIENCIA" }, { "HABILIDADES" } }
  for i, col in ipairs(cols) do
    local cx = x + 8 + (i - 1) * 106
    centered(img, col[1], cx + 48, y + 30, C.textDark)
    hline(img, cx, cx + 96, y + 37, C.paperShadow)
    for s = 0, 2 do
      local sy = y + 41 + s * 37
      if s == 2 then
        rect(img, cx, sy, cx + 96, sy + 31, C.closed)
        for yy = sy, sy + 31 do for xx = cx, cx + 96 do if (xx + yy) % 6 == 0 then px(img, xx, yy, C.closedLine) end end end
        centered(img, "TIRADA 3", cx + 48, sy + 13, C.textSoft)
      else
        dashed(img, cx, sy, cx + 96, sy + 31, (hover and i == 2 and s == 1) and C.hl or C.slotDash)
        if hover and i == 2 and s == 1 then rect(img, cx + 1, sy + 1, cx + 95, sy + 30, hex("fbf0cc")) end
        if s == 0 and i ~= 3 then
          local data = { { "tech", "MASTER", "TEC", 60 }, { "crea", "5 ANOS", "CREA", 50 } }
          local d = data[i]
          placed(img, cx + 2, sy + 4, d[1], d[2], d[3], d[4])
        else
          centered(img, "HUECO " .. (s + 1), cx + 48, sy + 8, C.textSoft)
          centered(img, s == 0 and "x2" or "x1", cx + 48, sy + 16, C.textDark, 2)
        end
      end
    end
  end
end

-- Mano de cartas sobre la mesa (a la derecha de la bandeja).
local HAND = { { "tech", { "PYTHON", "BASICO" }, 20 }, { "crea", { "CURSO", "CREA" }, 20 }, { "sales", { "5 ANOS", "VENTAS" }, 50 },
               { "ops", { "INGLES", "B2" }, 30 }, { "tech", { "8 ANOS", "TEC" }, 80 } }
local function hand(img, skip)
  for i, c in ipairs(HAND) do
    if i ~= skip then card(img, 64 + (i - 1) * 46, DESK + 8, c[1], c[2], c[3]) end
  end
  -- descartar (enviar ya no es un botón: se le da el papel a ella)
  rect(img, 300, DESK + 14, 356, DESK + 34, C.red); rect(img, 300, DESK + 32, 356, DESK + 34, C.redShadow)
  centered(img, "DESCARTAR", 328, DESK + 21, C.white)
end

-- Puntero (flecha blanca con borde de tinta).
local function cursor(img, x, y)
  local rows = { "#", "##", "#.#", "#..#", "#...#", "#....#", "#..###", "#.#", "##", "#" }
  for r, s in ipairs(rows) do for k = 1, #s do
    local ch = s:sub(k, k)
    if ch == "#" then px(img, x + k - 1, y + r - 1, C.textDark) elseif ch == "." then px(img, x + k - 1, y + r - 1, C.white) end
  end end
end

-- Flecha de pista punteada (de a a b, horizontal y luego vertical).
local function hintArrow(img, x0, y0, x1, y1)
  for x = math.min(x0, x1), math.max(x0, x1) do if (x // 3) % 2 == 0 then px(img, x, y0, C.hint) end end
  for y = math.min(y0, y1), math.max(y0, y1) do if (y // 3) % 2 == 0 then px(img, x1, y, C.hint) end end
end

local function save(spr, name)
  spr:saveCopyAs(out .. "/" .. name .. "_480x270.png")
  spr:resize(W * 4, H * 4)
  spr:saveCopyAs(out .. "/" .. name .. "_1920x1080.png")
  spr:close()
end

-- ---------------------------------------------------------------- 1) CV doblado en la bandeja
do
  local spr, img = new(W, H)
  room(img, "neutral")
  -- zona de lectura vacía, con pista
  dashed(img, 12, 30, 350, 182, C.hint)
  centered(img, "ARRASTRA AQUI TU CV PARA ABRIRLO", 181, 100, C.hint)
  trayBack(img); cvFolded(img, TRAY.x + 8, TRAY.y + 14); trayFront(img, "CV")
  hintArrow(img, TRAY.x + 24, 120, TRAY.x + 24, TRAY.y - 4)
  hand(img)
  cursor(img, TRAY.x + 26, TRAY.y + 28)
  save(spr, "cv_1_doblado")
end

-- ---------------------------------------------------------------- 2) CV abierto: colocando una carta
do
  local spr, img = new(W, H)
  room(img, "neutral")
  cvOpen(img, 14, 28, true)
  trayBack(img); trayFront(img, "CV")
  hand(img, 3)
  -- la carta que se arrastra, encima del hueco 2 de experiencia (con sombra: está levantada)
  local cx, cy = 136, 120
  rect(img, cx + 3, cy + 3, cx + 42, cy + 66, C.shadow)
  card(img, cx, cy, "sales", { "5 ANOS", "VENTAS" }, 50)
  cursor(img, cx + 22, cy + 30)
  save(spr, "cv_2_abierto")
end

-- ---------------------------------------------------------------- 3) Entrega: el CV doblado va a la entrevistadora
do
  local spr, img = new(W, H)
  room(img, "happy")
  -- el CV se ha doblado al salir de la zona de lectura; zona de entrega resaltada sobre ella
  dashed(img, 362, 120, 432, 188, C.hl); dashed(img, 361, 119, 433, 189, C.hl)
  centered(img, "SUELTA PARA ENVIAR", 397, 110, C.textDark)
  trayBack(img); trayFront(img, nil)
  hand(img)
  local fx, fy = 376, 158
  rect(img, fx + 4, fy + 4, fx + 35, fy + 43, C.shadow)
  cvFolded(img, fx, fy)
  cursor(img, fx + 18, fy + 18)
  hintArrow(img, TRAY.x + 24, 160, fx - 6, 160)
  save(spr, "cv_3_entrega")
end

-- ---------------------------------------------------------------- 4) Vuelve con sello
do
  local spr, img = new(W, H)
  room(img, "happy")
  trayBack(img); cvFolded(img, TRAY.x + 8, TRAY.y + 14, true); trayFront(img, "CV")
  hand(img)
  centered(img, "TE DEVUELVE EL CV SELLADO", 181, 100, C.hint)
  save(spr, "cv_4_sellado")
end

-- ---------------------------------------------------------------- fotogramas del despliegue (x8)
do
  local fw, fh = 150, 64
  local spr, img = new(fw, fh)
  for y = 0, fh - 1 do for x = 0, fw - 1 do px(img, x, y, C.wall) end end
  cvFolded(img, 4, 4)
  cvHalf(img, 46, 4)
  -- miniatura del abierto (proporción del grande)
  local x, y = 104, 4
  rect(img, x, y, x + 41, y + 55, C.paperEdge); rect(img, x + 1, y + 1, x + 40, y + 54, C.paper)
  rect(img, x + 3, y + 3, x + 8, y + 9, C.photo); hline(img, x + 11, x + 36, y + 5, C.textDark); hline(img, x + 11, x + 30, y + 8, C.ink)
  for c = 0, 2 do for s = 0, 2 do dashed(img, x + 3 + c * 12, y + 14 + s * 13, x + 12 + c * 12, y + 24 + s * 13, C.slotDash) end end
  for _, cy in ipairs({ 18, 36 }) do hline(img, x + 1, x + 40, y + cy, C.crease) end
  spr:resize(fw * 6, fh * 6)
  spr:saveCopyAs(out .. "/cv_fotogramas_x6.png")
  spr:close()
end
