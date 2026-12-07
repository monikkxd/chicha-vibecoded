-- Palatro: genera todo el arte con Aseprite (estilo v3, "pixel perfect").
-- Uso: powershell -ExecutionPolicy Bypass -File Art/Scripts/build_art.ps1
--
-- Estilo v3 (aprobado por Mónica a partir de su referencia):
--   * UNA sola escala para todo el juego: 1 píxel de arte = 4x4 en 1920x1080 (cuadrícula 480x270).
--     En Unity: 25 px/u y tamaño nativo x4; nada se dibuja a otra escala.
--   * colores planos, 2-3 tonos por material, sin degradados
--   * sin contorno negro: las formas se separan por color; como mucho un borde de un tono
--     oscuro del mismo color del objeto
--   * rasgos mínimos (ojos de una línea, nariz de un píxel, boca de dos tonos)
-- Versiones anteriores en Art/Scripts/legacy/.

local out = app.params.out
local src = app.params.src
assert(out and src, "Faltan los parámetros out y src")

local function hex(h, a)
  return app.pixelColor.rgba(tonumber(h:sub(1, 2), 16), tonumber(h:sub(3, 4), 16), tonumber(h:sub(5, 6), 16), a or 255)
end
local CLEAR = app.pixelColor.rgba(0, 0, 0, 0)

-- ------------------------------------------------------------------ paleta plana
local C = {
  wall = hex("ebe8f0"), wallLine = hex("e0dbe8"),
  deskTop = hex("ffffff"), desk = hex("dcdee6"), deskShadow = hex("c4c7d2"), deskFront = hex("b3b6c4"),
  paper = hex("f7f1e3"), paperShadow = hex("e4d8bf"), paperEdge = hex("c9b996"), paperDark = hex("9c8a76"),
  ink = hex("4a4050"),
  skin = hex("f7e4ca"), skinShadow = hex("e8c8a6"), blush = hex("f2b4a6"),
  hair = hex("e6be60"), hairShadow = hex("c79a3c"), hairDark = hex("9a7232"), hairLight = hex("f7dc8e"),
  eye = hex("3a2c30"), lip = hex("d6454f"), lipLight = hex("ef7a78"),
  shirt = hex("a8caec"), shirtShadow = hex("84a8d6"), collar = hex("f5f9fd"), button = hex("dce8f6"),
  headset = hex("4a4a58"), headsetLight = hex("7c7c8c"),
  laptop = hex("8e8f98"), laptopShadow = hex("75767f"), logo = hex("b2b3bc"),
  wood = hex("5a4034"), woodLight = hex("74563f"), woodDark = hex("3e2b24"),
  white = hex("ffffff"), grey = hex("d0d0d0"), greyDark = hex("a8a8a8"),
  gold = hex("f2c14e"), goldDark = hex("c99a3c"),
  red = hex("d9564a"), redDark = hex("b03e36"), redLight = hex("f08a84"),
  blue = hex("5f9ee8"), blueDark = hex("4a80c8"), blueLight = hex("9cc8f4"),
  purple = hex("b47ade"), purpleDark = hex("9460c0"),
  orange = hex("f2a04c"), orangeDark = hex("d07e34"),
  green = hex("6cc07a"), greenDark = hex("4ea060"),
  slotFill = hex("f4f1ea"), slotDash = hex("a89cb4"),
  closed = hex("d8d4e0"), closedLine = hex("cac4d4"),
  postit = hex("f7e26b"), postitShadow = hex("e3c94a"),
}

-- Paleta de los iconos 16x16 heredados de la v1, recoloreados en plano.
-- "k" (el antiguo contorno negro) se pinta con un tono oscuro propio de cada icono.
local P = {
  x = hex("3e3a52"), w = hex("ffffff"), p = hex("f7f1e3"), s = hex("e4d8bf"), d = hex("c9b996"),
  g = hex("e6e8ee"), m = hex("b2b3bc"), n = hex("75767f"),
  b = hex("5f9ee8"), B = hex("4a80c8"), c = hex("9cc8f4"),
  v = hex("b47ade"), V = hex("9460c0"), l = hex("d8b4f0"),
  o = hex("f2a04c"), O = hex("d07e34"), y = hex("f8cc8a"),
  e = hex("6cc07a"), E = hex("4ea060"), f = hex("a8e0b0"),
  r = hex("d9564a"), R = hex("b03e36"),
  a = hex("f2c14e"), A = hex("c99a3c"),
  t = hex("c8956a"), T = hex("9a6a48"),
  z = hex("8e8f98"), Z = hex("c4c6ce"),
}
local EDGE_DEFAULT = hex("5a5068")
local EDGES = {
  pin = hex("b03e36"),
  section_education = hex("3e3a52"), section_experience = hex("6a4a34"), section_skills = hex("9a7232"),
  tier_small = hex("6a4a34"), tier_big = hex("5a5a72"), tier_boss = hex("2e2a40"),
  icon_strike = hex("9c8a76"), icon_play = hex("9c8a76"), icon_options = hex("5a5a72"), icon_exit = hex("5a3a2c"),
  deco_mug = hex("6a6a80"),
  joker_linkedin_premium = hex("2c4f8a"), joker_carne_carretillero = hex("8a6420"), joker_ingles_nativo = hex("4a6aa0"),
  joker_primo_del_jefe = hex("3e3a52"), joker_he_hecho_de_todo = hex("5a5068"), joker_erasmus_praga = hex("8a6420"),
  joker_cv_minimalista = hex("9c8a76"), joker_plantilla_canva = hex("5a4a80"), joker_fuente_arial_9 = hex("4a4050"),
  joker_referencias_inventadas = hex("3e3a52"), joker_me_reinvento = hex("5a3a80"), joker_proactivo_resolutivo = hex("9a6a20"),
}

-- ------------------------------------------------------------------ utilidades
local function new(w, h)
  local spr = Sprite(w, h, ColorMode.RGB)
  return spr, spr.cels[1].image
end
local function save(spr, name)
  spr:saveAs(src .. "/" .. name .. ".aseprite")
  spr:saveCopyAs(out .. "/" .. name .. ".png")
  spr:close()
end
local function px(img, x, y, c) if x >= 0 and y >= 0 and x < img.width and y < img.height then img:drawPixel(x, y, c) end end
local function rect(img, x0, y0, x1, y1, c) for y = y0, y1 do for x = x0, x1 do px(img, x, y, c) end end end
local function hline(img, x0, x1, y, c) for x = x0, x1 do px(img, x, y, c) end end
local function vline(img, x, y0, y1, c) for y = y0, y1 do px(img, x, y, c) end end
local function ellipseFill(img, cx, cy, rx, ry, c, test)
  for y = math.floor(cy - ry) - 1, math.ceil(cy + ry) + 1 do
    for x = math.floor(cx - rx) - 1, math.ceil(cx + rx) + 1 do
      local dx, dy = (x + 0.5 - cx) / rx, (y + 0.5 - cy) / ry
      if dx * dx + dy * dy <= 1 and (not test or test(x, y)) then px(img, x, y, c) end
    end
  end
end

-- Sprite a partir de filas de texto ("." transparente, "k" = borde oscuro del icono).
local function ascii(name, rows, palette, edge)
  palette = palette or P
  edge = edge or EDGES[name] or EDGE_DEFAULT
  local h, w = #rows, #rows[1]
  local spr, img = new(w, h)
  for y = 1, h do
    local row = rows[y]
    assert(#row == w, name .. ": la fila " .. y .. " mide " .. #row .. " y debería medir " .. w)
    for x = 1, w do
      local ch = row:sub(x, x)
      if ch == "k" then img:drawPixel(x - 1, y - 1, edge)
      elseif ch ~= "." then
        local c = palette[ch]
        assert(c, name .. ": color desconocido '" .. ch .. "'")
        img:drawPixel(x - 1, y - 1, c)
      end
    end
  end
  save(spr, name)
end

-- ==================================================================
-- 9-SLICES Y FONDOS (bordes en PixelArtImporter.cs, en píxeles de arte)
-- ==================================================================

-- Ficha de papel (12x16, borde 3): borde de tono, sombra interior abajo/derecha y sombra proyectada.
do
  local spr, img = new(12, 16)
  rect(img, 1, 1, 11, 15, C.paperEdge)                       -- sombra proyectada
  rect(img, 0, 0, 10, 14, C.paperEdge)
  rect(img, 1, 1, 9, 13, C.paper)
  hline(img, 1, 9, 13, C.paperShadow); vline(img, 9, 1, 13, C.paperShadow)
  for _, p in ipairs({ { 0, 0 }, { 10, 0 }, { 0, 14 }, { 10, 14 }, { 11, 1 }, { 1, 15 } }) do px(img, p[1], p[2], CLEAR) end
  save(spr, "card_paper")
end

-- Franja para teñir (4x4, borde 1): blanco con la fila de abajo en gris.
do
  local spr, img = new(4, 4)
  rect(img, 0, 0, 3, 3, C.white); hline(img, 0, 3, 3, C.grey)
  save(spr, "band")
end

-- Etiqueta para teñir (6x6, borde 2).
do
  local spr, img = new(6, 6)
  rect(img, 0, 0, 5, 5, C.white); hline(img, 0, 5, 5, C.grey)
  save(spr, "tag")
end

-- Botón para teñir (8x8, borde 3): cara blanca y labio inferior de 2 filas.
do
  local spr, img = new(8, 8)
  rect(img, 0, 0, 7, 5, C.white); rect(img, 0, 6, 7, 7, C.greyDark)
  px(img, 0, 0, CLEAR); px(img, 7, 0, CLEAR); px(img, 0, 7, CLEAR); px(img, 7, 7, CLEAR)
  save(spr, "button")
end

-- Hueco abierto (8x8, borde 2): relleno claro y borde punteado.
do
  local spr, img = new(8, 8)
  rect(img, 0, 0, 7, 7, C.slotFill)
  for i = 0, 7 do
    local c = (i % 2 == 0) and C.slotDash or C.slotFill
    px(img, i, 0, c); px(img, i, 7, c); px(img, 0, i, c); px(img, 7, i, c)
  end
  save(spr, "slot_open")
end

-- Hueco cerrado (6x6, en mosaico): rayado diagonal suave.
do
  local spr, img = new(6, 6)
  for y = 0, 5 do for x = 0, 5 do px(img, x, y, ((x + y) % 6 == 0) and C.closedLine or C.closed) end end
  save(spr, "slot_closed")
end

-- Pared de oficina (8x8, en mosaico): raya fina cada 8 píxeles.
do
  local spr, img = new(8, 8)
  for y = 0, 7 do for x = 0, 7 do px(img, x, y, (x == 0) and C.wallLine or C.wall) end end
  save(spr, "wall_office")
end

-- Superficie de la mesa (8x8, 9-slice con borde arriba 3): canto blanco, sombra y tablero.
do
  local spr, img = new(8, 8)
  rect(img, 0, 0, 7, 1, C.deskTop); hline(img, 0, 7, 2, C.deskShadow); rect(img, 0, 3, 7, 7, C.desk)
  save(spr, "desk_surface")
end

-- Panel de madera (8x8, borde 2): canto claro arriba, oscuro abajo.
do
  local spr, img = new(8, 8)
  rect(img, 0, 0, 7, 7, C.wood); hline(img, 0, 7, 0, C.woodLight); hline(img, 0, 7, 7, C.woodDark)
  save(spr, "panel_dark")
end

-- Certificado (12x12, borde 3): papel con marco dorado y filete interior.
do
  local spr, img = new(12, 12)
  rect(img, 0, 0, 11, 11, C.gold); rect(img, 1, 1, 10, 10, C.paper)
  for i = 2, 9 do px(img, i, 2, C.goldDark); px(img, i, 9, C.goldDark); px(img, 2, i, C.goldDark); px(img, 9, i, C.goldDark) end
  hline(img, 0, 11, 11, C.goldDark); vline(img, 11, 0, 11, C.goldDark)
  save(spr, "certificate")
end

-- Post-it (8x8, borde 2).
do
  local spr, img = new(8, 8)
  rect(img, 0, 0, 7, 7, C.postit); hline(img, 0, 7, 0, C.postitShadow); hline(img, 0, 7, 7, C.postitShadow); vline(img, 7, 0, 7, C.postitShadow)
  save(spr, "postit")
end

-- Casillas (6x6) y riel del deslizador (6x3, bordes 2/1).
do
  local function box(img)
    rect(img, 0, 0, 5, 5, C.paperEdge); rect(img, 1, 1, 4, 4, C.paper); hline(img, 1, 4, 1, C.paperShadow)
  end
  local spr, img = new(6, 6); box(img); save(spr, "checkbox_off")
  spr, img = new(6, 6); box(img)
  for i = 1, 4 do px(img, i, i, C.red); px(img, 5 - i, i, C.red) end
  save(spr, "checkbox_on")
  spr, img = new(6, 3)
  rect(img, 0, 0, 5, 2, C.ink); hline(img, 1, 4, 2, C.slotDash)
  save(spr, "slider_track")
end

-- ==================================================================
-- ICONOS 8x8 (sectores y secciones): glifo blanco con borde del color del sector
-- ==================================================================
local function glyphIcon(name, rows, glyph, edge)
  local spr, img = new(8, 8)
  local on = {}
  for y = 1, 8 do for x = 1, 8 do if rows[y]:sub(x, x) == "#" then on[(y - 1) * 8 + (x - 1)] = true end end end
  for y = 0, 7 do for x = 0, 7 do
    if on[y * 8 + x] then img:drawPixel(x, y, glyph)
    elseif on[y * 8 + x + 1] and x < 7 or on[y * 8 + x - 1] and x > 0 or on[(y + 1) * 8 + x] and y < 7 or on[(y - 1) * 8 + x] and y > 0 then
      img:drawPixel(x, y, edge)
    end
  end end
  save(spr, name)
end

glyphIcon("sector_technology", { "........", ".######.", ".#....#.", ".#....#.", ".######.", "...##...", "..####..", "........" }, C.white, C.blueDark)
glyphIcon("sector_creativity", { "........", "..####..", ".##.####", ".######.", ".####..#", "..#####.", "...###..", "........" }, C.white, C.purpleDark)
glyphIcon("sector_sales",      { "........", "......#.", "......#.", "....#.#.", "....#.#.", "..#.#.#.", "..#.#.#.", "........" }, C.white, C.orangeDark)
glyphIcon("sector_operations", { "........", ".######.", ".#.##.#.", ".######.", ".#....#.", ".#....#.", ".######.", "........" }, C.white, C.greenDark)

ascii("section_education", {
  "...kk...", ".kxxxxk.", "kxxxxxxk", ".kxxxxka", "..kzzk.a", "..kzzk.a", "...kk..A", "........" })
ascii("section_experience", {
  "..kkkk..", "..k..k..", "kkkkkkkk", "kttttttk", "kTTaaTTk", "kttttttk", "kttttttk", "kkkkkkkk" })
ascii("section_skills", {
  "..kkkk..", ".kaaaak.", "kawaaaak", "kaaaaaak", ".kaaaak.", "..kmmk..", "..kmmk..", "...kk..." })

ascii("pin", {
  "..kkkk..",
  ".krrrrk.",
  "krwrrrrk",
  "krrrrrrk",
  ".kRRRRk.",
  "..kRRk..",
  "...kk...",
  "...nn...",
})

ascii("icon_strike", {
  "................",
  "..kkkkkkkkkk....",
  "..kwwwwwwwwk....",
  "..krrwwwwrrk....",
  "..kwrrwwrrwk....",
  "..kwwrrrrwwk....",
  "..kwwwrrwwwk....",
  "..kwwrrrrwwk....",
  "..kwrrwwrrwk....",
  "..krrwwwwrrk....",
  "..kwwwwwwwwk....",
  "..kkkkkkkkkk....",
  "................",
  "................",
  "................",
  "................",
})

ascii("joker_linkedin_premium", {
  "................",
  "...a...a...a....",
  "...aa.aaa.aa....",
  "...aaaaaaaaa....",
  "...AAAAAAAAA....",
  "................",
  ".kkkkkkkkkkkkkk.",
  ".kbbbbbbbbbbbbk.",
  ".kbwwbbbbbbbbbk.",
  ".kbwwbcccccccbk.",
  ".kbbbbbbbbbbbbk.",
  ".kbwwbcccccbbbk.",
  ".kbbbbbbbbbbbbk.",
  ".kkkkkkkkkkkkkk.",
  "................",
  "................",
})

ascii("joker_carne_carretillero", {
  "................",
  "................",
  "..k....kkkkk....",
  "..k....k...k....",
  "..k....k...k....",
  "..k..kkaaaaaak..",
  "..k..kaaaaaaak..",
  "..k..kaaaaaaak..",
  "..k..kAAAAAAAk..",
  "kkkkkkAAAAAAAk..",
  "....kkkkkkkkkk..",
  ".....kxxk.kxxk..",
  ".....kxxk.kxxk..",
  "......kk...kk...",
  "................",
  "................",
})

ascii("joker_ingles_nativo", {
  "................",
  ".kkkkkkkkkkkkkk.",
  ".kwwwwwwwwwwwwk.",
  ".kwwbbwwwwbwwwk.",
  ".kwwbwbwwwbbwwk.",
  ".kwwbbwwwwwbwwk.",
  ".kwwbwbwwwwbwwk.",
  ".kwwbbwwwwbbbwk.",
  ".kwwwwwwwwwwwwk.",
  ".kkkkwwkkkkkkkk.",
  "....kwk.........",
  "....kk..........",
  "................",
  "................",
  "................",
  "................",
})

ascii("joker_primo_del_jefe", {
  "................",
  ".....kkkkkk.....",
  "....kTTTTTTk....",
  "....kyyyyyyk....",
  "....kykyykyk....",
  "....kyyyyyyk....",
  "....kyrrrryk....",
  ".....kyyyyk.....",
  "...kkkkwwkkkk...",
  "..kzzzkrrkzzzk..",
  "..kzzzzkrkzzzk..",
  "..kzzzkrrkzzzk..",
  "..kzzzzkkzzzzk..",
  "..kkkkkkkkkkkk..",
  "................",
  "................",
})

ascii("joker_he_hecho_de_todo", {
  "................",
  ".kkkkkk..kkkkkk.",
  ".kbbbbk..kvvvvk.",
  ".kbccbk..kvllvk.",
  ".kbbbbk..kvvvvk.",
  ".kbbbbk..kvvvvk.",
  ".kkkkkk..kkkkkk.",
  "................",
  "................",
  ".kkkkkk..kkkkkk.",
  ".kooook..keeeek.",
  ".koyyok..keffek.",
  ".kooook..keeeek.",
  ".kooook..keeeek.",
  ".kkkkkk..kkkkkk.",
  "................",
})

ascii("joker_erasmus_praga", {
  "................",
  "...wwwwwww......",
  "..wwwwwwwww.....",
  "..kwwwwwwwk.....",
  "..kaaaaaaak.....",
  "..kaayaaaakkkk..",
  "..kaayaaaak..k..",
  "..kaayaaaak..k..",
  "..kaayaaaak..k..",
  "..kaayaaaakkkk..",
  "..kaaaaaaak.....",
  "..kAAAAAAAk.....",
  "..kkkkkkkkk.....",
  "................",
  "................",
  "................",
})

ascii("joker_cv_minimalista", {
  "................",
  "...kkkkkkkkk....",
  "...kwwwwwwwkk...",
  "...kwwwwwwwkwk..",
  "...kwwwwwwwkkkk.",
  "...kwwwwwwwwwwk.",
  "...kwkkkkwwwwwk.",
  "...kwwwwwwwwwwk.",
  "...kwwwwwwwwwwk.",
  "...kwwwwwwwwwwk.",
  "...kwwwwwwwwwwk.",
  "...kwwwwwwwwwwk.",
  "...kwwwwwwwwwwk.",
  "...kwwwwwwwwwwk.",
  "...kkkkkkkkkkkk.",
  "................",
})

ascii("joker_plantilla_canva", {
  "................",
  ".kkkkkkkkkkkkkk.",
  ".kvvvvvvvvvvvvk.",
  ".kvvvvvvvvvvvvk.",
  ".kkkkkkkkkkkkkk.",
  ".kccccckwwwwwwk.",
  ".kccccckwkkkkwk.",
  ".kccccckwwwwwwk.",
  ".kccccckwkkkwwk.",
  ".kkkkkkkwwwwwwk.",
  ".kyyyyykwkkkkwk.",
  ".kyyyyykwwwwwwk.",
  ".kkkkkkkkkkkkkk.",
  "................",
  "................",
  "................",
})

ascii("joker_fuente_arial_9", {
  "................",
  "................",
  ".....kkk........",
  "....kk.kk.......",
  "....kk.kk.......",
  "...kk...kk......",
  "...kk...kk......",
  "..kkkkkkkkk.....",
  "..kk.....kk.....",
  ".kk.......kk.kkk",
  ".kk.......kk.k.k",
  "kkkk.....kkkkkkk",
  "...............k",
  ".............kkk",
  "................",
  "................",
})

ascii("joker_referencias_inventadas", {
  "................",
  "....kkkkkkkk....",
  "....knnnnnnk....",
  "....kckkkkck....",
  "....kcccckck....",
  "....kccckcck....",
  "....kccckcck....",
  "....kcccccck....",
  "....kccckcck....",
  "....knnnnnnk....",
  "....knkknknk....",
  "....knnnnnnk....",
  "....kkkkkkkk....",
  "................",
  "................",
  "................",
})

ascii("joker_me_reinvento", {
  "................",
  "......k..k......",
  ".kkkk......kkkk.",
  "kvvvvk....kvvvvk",
  "kvllvvk..kvvllvk",
  "kvllvvvkkvvvllvk",
  "kvvvvvvkkvvvvvvk",
  ".kvvvvvkkvvvvvk.",
  "..kkkkkkkkkkkk..",
  ".kooookkkkooook.",
  ".kooyokkkkoyook.",
  "..kookk..kkook..",
  "...kk......kk...",
  "................",
  "................",
  "................",
})

ascii("joker_proactivo_resolutivo", {
  "........kkkk....",
  ".......kaaak....",
  "......kaaak.....",
  ".....kaaak......",
  "....kaaak.......",
  "...kaaakkkkk....",
  "..kaaaaaaaak....",
  "..kkkkkaaak.....",
  "......kaak......",
  ".....kaak.......",
  "....kaak........",
  "...kaak.........",
  "...kak..........",
  "...kk...........",
  "................",
  "................",
})

ascii("tier_small", {
  "................",
  "................",
  "................",
  "................",
  "..kkkkkkkkkkkk..",
  ".krwrwrwrwrwrwk.",
  "kkkkkkkkkkkkkkkk",
  "..kTk......kTk..",
  "..kTk......kTk..",
  "..kTk......kTk..",
  ".kkkkkkkkkkkkkk.",
  ".kttttttttttttk.",
  ".ktaatttttyyttk.",
  ".kttttttttttttk.",
  ".kkkkkkkkkkkkkk.",
  "................",
})

ascii("tier_big", {
  "................",
  "....kkkkkkkk....",
  "....kZZZZZZk....",
  "....kZcZZcZk....",
  "....kZZZZZZk....",
  "..kkkkkkkkkkkk..",
  "..kZZZZZZZZZZk..",
  "..kZcZcZZcZcZk..",
  "..kZZZZZZZZZZk..",
  "..kZcZcZZcZcZk..",
  "..kZZZZZZZZZZk..",
  "..kZcZcZZcZcZk..",
  "..kZZZZkkZZZZk..",
  "..kZZZZkkZZZZk..",
  "kkkkkkkkkkkkkkkk",
  "................",
})

ascii("tier_boss", {
  ".......kk.......",
  ".......kk.......",
  "......kxxk......",
  ".....kxxxxk.....",
  "....kxxxxxxk....",
  "....kxrxxrxk....",
  "....kxxxxxxk....",
  "....kxzxxzxk....",
  "....kxxxxxxk....",
  "...kxxxxxxxxk...",
  "...kxzxxxxzxk...",
  "...kxxxxxxxxk...",
  "...kxzxxxxzxk...",
  "...kxxxkkxxxk...",
  "kkkkkkkkkkkkkkkk",
  "................",
})

ascii("icon_play", {
  "................",
  "................",
  "................",
  ".kkkkkkkkkkkkkk.",
  ".kkwwwwwwwwwwkk.",
  ".kwkwwwwwwwwkwk.",
  ".kwwkwwwwwwkwwk.",
  ".kwwwkwwwwkwwwk.",
  ".kwwwwkrrkwwwwk.",
  ".kwwwwwrrwwwwwk.",
  ".kwwwwwwwwwwwwk.",
  ".kwwwwwwwwwwwwk.",
  ".kkkkkkkkkkkkkk.",
  "................",
  "................",
  "................",
})

ascii("icon_options", {
  "................",
  "......kkkk......",
  "...kk.kmmk.kk...",
  "..kmmkkmmkkmmk..",
  "..kmmmmggmmmmk..",
  "...kmmmkkmmmk...",
  ".kkkmmk..kmmkkk.",
  ".kmmmmk..kmmmmk.",
  ".kmmmmk..kmmmmk.",
  ".kkkmmk..kmmkkk.",
  "...kmmmkkmmmk...",
  "..kmmmmmmmmmmk..",
  "..kmmkkmmkkmmk..",
  "...kk.kmmk.kk...",
  "......kkkk......",
  "................",
})

ascii("icon_exit", {
  "................",
  "..kkkkkkkk......",
  "..ktttttTk......",
  "..ktttttTk......",
  "..ktttttTk......",
  "..ktttttTk......",
  "..ktttttTk...r..",
  "..kttattTkrrrrr.",
  "..ktttttTk...r..",
  "..ktttttTk......",
  "..ktttttTk......",
  "..ktttttTk......",
  "..ktttttTk......",
  "..kkkkkkkk......",
  "kkkkkkkkkkkk....",
  "................",
})

ascii("deco_mug", {
  "................",
  "....w..w........",
  ".....w..w.......",
  "....w..w........",
  "..kkkkkkkkk.....",
  "..kwwwwwwwk.....",
  "..kwrrrrrwkkk...",
  "..kwwwwwwwk..k..",
  "..kwwwwwwwk..k..",
  "..kwwwwwwwkkk...",
  "..kwwwwwwwk.....",
  "..kswwwwwsk.....",
  "...kkkkkkk......",
  "................",
  "................",
  "................",
})

-- ==================================================================
-- ENTREVISTADORA (56x52): cuerpo en 2 fotogramas de tecleo + caras en capas aparte.
-- Estilo de la referencia: plano, sin contorno, rasgos mínimos. La fila 51 (abajo del
-- portátil) se apoya en el borde de la mesa del fondo.
-- ==================================================================
local IW, IH = 56, 52

local function interviewerBody(frame)
  local spr, img = new(IW, IH)
  local function P_(x, y, c) px(img, x, y, c) end
  local function R_(x0, y0, x1, y1, c) rect(img, x0, y0, x1, y1, c) end

  -- pelo de atrás, melena con puntas
  ellipseFill(img, 34.5, 15, 10.5, 11.5, C.hair)
  R_(23, 15, 27, 35, C.hair); R_(42, 15, 46, 33, C.hair)
  R_(45, 15, 46, 33, C.hairShadow); R_(42, 20, 43, 33, C.hairShadow)
  P_(23, 36, C.hair); P_(25, 36, C.hair); P_(27, 36, C.hair); P_(43, 34, C.hairShadow); P_(45, 34, C.hairShadow)
  vline(img, 24, 18, 34, C.hairDark); vline(img, 44, 18, 32, C.hairDark)

  -- camisa con hombros anchos y el lado derecho en sombra
  local rows = { [28] = { 27, 41 }, [29] = { 24, 44 }, [30] = { 22, 46 } }
  for y = 28, 51 do
    local r = rows[y] or { 20, 48 }
    for x = r[1], r[2] do P_(x, y, (x >= 41) and C.shirtShadow or C.shirt) end
  end
  for i = 0, 14 do P_(25 + math.floor(i / 5), 32 + i, C.shirtShadow); P_(43 - math.floor(i / 5), 32 + i, C.shirtShadow) end
  vline(img, 34, 30, 51, C.shirtShadow)
  for _, by in ipairs({ 33, 38, 43 }) do P_(35, by, C.button) end
  -- cuello y cuello de la camisa en V
  R_(31, 24, 37, 28, C.skin); R_(31, 24, 37, 25, C.skinShadow)
  for _, p in ipairs({ { 30, 27 }, { 31, 27 }, { 31, 28 }, { 32, 28 }, { 32, 29 }, { 38, 27 }, { 37, 27 }, { 37, 28 }, { 36, 28 }, { 36, 29 } }) do P_(p[1], p[2], C.collar) end
  P_(33, 29, C.skin); P_(34, 29, C.skin); P_(35, 29, C.skin); P_(34, 30, C.skin)

  -- cara sin contorno, barbilla afinada y lado derecho en sombra
  ellipseFill(img, 34.5, 17, 7.6, 8.6, C.skin, function(x, y)
    if y >= 23 and math.abs(x + 0.5 - 34.5) > 5 then return false end
    if y >= 25 and math.abs(x + 0.5 - 34.5) > 3 then return false end
    return true
  end)
  for y = 12, 24 do P_(41, y, C.skinShadow); if y >= 18 then P_(40, y, C.skinShadow) end end
  P_(35, 19, C.skinShadow) -- nariz: un píxel

  -- flequillo con mechones y laterales
  local fringe = { [27] = 14, [28] = 12, [29] = 11, [30] = 13, [31] = 11, [32] = 10, [33] = 12, [34] = 10,
                   [35] = 11, [36] = 13, [37] = 11, [38] = 10, [39] = 12, [40] = 11, [41] = 13, [42] = 15 }
  for x = 25, 44 do
    for y = 4, fringe[x] or 22 do
      local c = (x >= 39) and C.hairShadow or C.hair
      if y == 6 and x >= 29 and x <= 34 then c = C.hairLight end
      P_(x, y, c)
    end
  end
  for y = 12, 22 do P_(26, y, C.hair); P_(27, y, C.hair); P_(42, y, C.hairShadow); P_(43, y, C.hairShadow) end
  hline(img, 28, 40, 9, C.hair)

  -- cascos con micro
  for _, p in ipairs({ { 25, 8 }, { 25, 7 }, { 26, 6 }, { 27, 5 }, { 28, 4 }, { 40, 4 }, { 41, 4 }, { 42, 5 }, { 43, 6 }, { 44, 7 },
                       { 44, 8 }, { 44, 9 }, { 44, 10 }, { 44, 11 } }) do P_(p[1], p[2], C.headset) end
  hline(img, 29, 39, 3, C.headset)
  R_(43, 12, 46, 18, C.headset); P_(44, 13, C.headsetLight); P_(44, 14, C.headsetLight)
  for _, p in ipairs({ { 43, 19 }, { 42, 20 }, { 41, 20 }, { 40, 21 }, { 39, 21 } }) do P_(p[1], p[2], C.headset) end
  P_(38, 21, C.headsetLight)

  -- manos tecleando: en cada fotograma sube una
  local l, r = (frame == 1) and -1 or 0, (frame == 1) and 0 or -1
  R_(24, 46 + l, 29, 46 + l, C.collar); R_(24, 47 + l, 29, 49 + l, C.skin); P_(29, 49 + l, C.skinShadow)
  R_(36, 46 + r, 41, 46 + r, C.collar); R_(36, 47 + r, 41, 49 + r, C.skin); P_(41, 49 + r, C.skinShadow)

  -- portátil visto por detrás
  R_(1, 33, 23, 51, C.laptop); R_(22, 33, 23, 51, C.laptopShadow); R_(1, 50, 23, 51, C.laptopShadow)
  for _, p in ipairs({ { 10, 40 }, { 11, 41 }, { 12, 42 }, { 13, 41 }, { 14, 40 } }) do P_(p[1], p[2], C.logo) end

  save(spr, "interviewer_body_" .. frame)
end
interviewerBody(0)
interviewerBody(1)

-- Caras: solo ojos, boca y rubor, sobre un lienzo transparente del mismo tamaño.
local function face(name, draw)
  local spr, img = new(IW, IH)
  draw(img)
  save(spr, "interviewer_face_" .. name)
end
local function blush(img) for _, x in ipairs({ 29, 30, 38, 39 }) do px(img, x, 20, C.blush) end end
local function eyesOpen(img, tall)
  hline(img, 28, 32, 15, C.eye); hline(img, 36, 40, 15, C.eye)
  local h = tall and 18 or 17
  rect(img, 30, 16, 31, h, C.eye); rect(img, 37, 16, 38, h, C.eye)
  px(img, 30, 16, C.white); px(img, 37, 16, C.white)
end
local function mouthSmile(img) hline(img, 33, 36, 22, C.lip); px(img, 34, 22, C.lipLight) end

face("neutral", function(img) eyesOpen(img); mouthSmile(img); blush(img) end)
face("blink", function(img) hline(img, 29, 32, 17, C.eye); hline(img, 36, 39, 17, C.eye); mouthSmile(img); blush(img) end)
face("happy", function(img)
  -- ojos cerrados sonriendo, como en la referencia
  hline(img, 29, 32, 16, C.eye); px(img, 28, 17, C.eye); hline(img, 36, 39, 16, C.eye); px(img, 40, 17, C.eye)
  hline(img, 33, 36, 22, C.lip); px(img, 34, 23, C.lipLight); px(img, 35, 23, C.lipLight)
  blush(img)
end)
face("surprised", function(img)
  eyesOpen(img, true)
  rect(img, 34, 21, 35, 22, C.lip); px(img, 34, 21, C.eye)
end)
face("bored", function(img)
  hline(img, 28, 32, 16, C.eye); hline(img, 36, 40, 16, C.eye)
  rect(img, 30, 17, 31, 17, C.eye); rect(img, 37, 17, 38, 17, C.eye)
  hline(img, 33, 36, 22, C.skinShadow)
end)
face("angry", function(img)
  -- cejo fruncido: pestaña inclinada hacia dentro
  px(img, 28, 14, C.eye); px(img, 29, 14, C.eye); hline(img, 30, 32, 15, C.eye)
  px(img, 40, 14, C.eye); px(img, 39, 14, C.eye); hline(img, 36, 38, 15, C.eye)
  rect(img, 30, 16, 31, 17, C.eye); rect(img, 37, 16, 38, 17, C.eye)
  px(img, 33, 23, C.lip); hline(img, 34, 35, 22, C.lip); px(img, 36, 23, C.lip)
end)
face("talk", function(img)
  eyesOpen(img)
  rect(img, 33, 21, 36, 22, C.lip); hline(img, 34, 35, 22, C.lipLight)
  blush(img)
end)

-- ==================================================================
-- LOGO Y SELLOS (fuente 5x7)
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
}
local function textCells(text, scale, spacing)
  local cells = {}
  for i = 1, #text do
    local g = FONT[text:sub(i, i)]
    local gx0 = (i - 1) * (5 * scale + spacing)
    for gy = 1, 7 do for gx = 1, 5 do
      if g[gy]:sub(gx, gx) == "#" then
        for sy = 0, scale - 1 do for sx = 0, scale - 1 do
          cells[#cells + 1] = { gx0 + (gx - 1) * scale + sx, (gy - 1) * scale + sy }
        end end
      end
    end end
  end
  return cells, #text * (5 * scale + spacing) - spacing, 7 * scale
end

-- Logo: letras de papel planas con borde marrón, sombra de 1 px y subrayado rojo.
do
  local cells, tw, th = textCells("PALATRO", 3, 3)
  local pad = 2
  local W, H = tw + pad * 2 + 1, th + pad * 2 + 5
  local spr, img = new(W, H)
  local on = {}
  for _, c in ipairs(cells) do on[(c[2] + pad) * 1000 + c[1] + pad] = true end
  local function isOn(x, y) return on[y * 1000 + x] == true end
  for y = 0, H - 1 do for x = 0, W - 1 do
    if isOn(x - 1, y - 1) and not isOn(x, y) then px(img, x, y, C.paperEdge) end          -- sombra
  end end
  for y = 0, H - 1 do for x = 0, W - 1 do
    if not isOn(x, y) and (isOn(x + 1, y) or isOn(x - 1, y) or isOn(x, y + 1) or isOn(x, y - 1)) then px(img, x, y, C.wood) end
  end end
  for y = 0, H - 1 do for x = 0, W - 1 do
    if isOn(x, y) then px(img, x, y, ((y - pad) / th > 0.7) and C.paperShadow or C.paper) end
  end end
  local base = pad + th + 2
  hline(img, 1, W - 3, base, C.red); hline(img, 1, W - 3, base + 1, C.redDark)
  save(spr, "logo_palatro")
end

local function stamp(text, color, name, seed)
  local cells, tw, th = textCells(text, 1, 1)
  local W, H = tw + 10, th + 8
  local spr, img = new(W, H)
  math.randomseed(seed)
  local function inkAt(x, y, dropout) if math.random() >= dropout then px(img, x, y, color) end end
  for x = 0, W - 1 do inkAt(x, 0, 0.15); inkAt(x, H - 1, 0.15); inkAt(x, 2, 0.1); inkAt(x, H - 3, 0.1) end
  for y = 0, H - 1 do inkAt(0, y, 0.15); inkAt(W - 1, y, 0.15) end
  for y = 2, H - 3 do inkAt(2, y, 0.1); inkAt(W - 3, y, 0.1) end
  for _, c in ipairs(cells) do px(img, c[1] + 5, c[2] + 4, color) end
  save(spr, name)
end
stamp("CONTRATADO", C.red, "stamp_hired", 11)
stamp("SALTADA", C.blueDark, "stamp_skipped", 23)

-- ==================================================================
-- CV DESPLEGABLE (bandeja, CV doblado y a medio abrir, foto, sellos, zona punteada)
-- ==================================================================
FONT.V = { "#...#", "#...#", "#...#", "#...#", "#...#", ".#.#.", "..#.." }
FONT.K = { "#...#", "#..#.", "#.#..", "##...", "#.#..", "#..#.", "#...#" }

local function photo(img, x, y)
  rect(img, x, y, x + 13, y + 15, C.closed)
  rect(img, x + 4, y + 2, x + 9, y + 7, C.slotDash)       -- cabeza
  rect(img, x + 2, y + 9, x + 11, y + 15, C.slotDash)     -- hombros
end

-- CV doblado 32x40 (+1 de sombra): tres cuerpos con dos pliegues, foto, "CV" y renglones.
do
  local spr, img = new(33, 41)
  rect(img, 1, 1, 32, 40, C.paperEdge)
  rect(img, 0, 0, 31, 39, C.paperEdge); rect(img, 1, 1, 30, 38, C.paper)
  for _, y in ipairs({ 13, 26 }) do hline(img, 1, 30, y, C.paperShadow) end
  rect(img, 3, 3, 10, 11, C.closed); rect(img, 5, 4, 8, 7, C.slotDash); rect(img, 4, 8, 9, 11, C.slotDash)
  local cells = textCells("CV", 1, 1)
  for _, c in ipairs(cells) do px(img, c[1] + 15, c[2] + 4, C.ink) end
  for i = 0, 2 do hline(img, 4, 27 - i * 5, 17 + i * 3, C.slotDash) end
  for i = 0, 2 do hline(img, 4, 25 - i * 4, 30 + i * 3, C.slotDash) end
  save(spr, "cv_folded")
end

-- CV a medio desplegar 48x56 (+1): arriba abierto, la solapa de abajo aún cae (en sombra).
do
  local spr, img = new(49, 57)
  rect(img, 1, 1, 48, 56, C.paperEdge)
  rect(img, 0, 0, 47, 55, C.paperEdge); rect(img, 1, 1, 46, 54, C.paper)
  rect(img, 1, 28, 46, 54, C.paperShadow); hline(img, 1, 46, 27, C.paperEdge)
  rect(img, 4, 4, 13, 14, C.closed); rect(img, 6, 5, 10, 9, C.slotDash); rect(img, 5, 10, 12, 14, C.slotDash)
  local cells = textCells("CV", 1, 1)
  for _, c in ipairs(cells) do px(img, c[1] + 18, c[2] + 5, C.ink) end
  for i = 0, 2 do hline(img, 4, 42 - i * 6, 18 + i * 3, C.slotDash) end
  save(spr, "cv_half")
end

-- Foto de carné de la cabecera del CV abierto.
do local spr, img = new(14, 16); photo(img, 0, 0); save(spr, "cv_photo") end

-- Bandeja de entrada: el fondo va detrás del CV y el frente delante (el papel asoma por arriba).
do
  local spr, img = new(48, 61)
  rect(img, 0, 0, 47, 60, hex("7a8092")); rect(img, 2, 2, 45, 60, hex("9aa0b0"))
  save(spr, "tray_back")
end
do
  local spr, img = new(48, 15)
  rect(img, 0, 0, 47, 14, hex("b8bdca")); hline(img, 0, 47, 0, C.white); hline(img, 0, 47, 14, hex("7a8092"))
  save(spr, "tray_front")
end

-- Borde punteado blanco (se tiñe en Unity) para la zona de lectura y la de entrega. 9-slice en mosaico.
do
  local spr, img = new(8, 8)
  for i = 0, 7 do
    if (i // 2) % 2 == 0 then px(img, i, 0, C.white); px(img, i, 7, C.white); px(img, 0, i, C.white); px(img, 7, i, C.white) end
  end
  save(spr, "zone_dashed")
end

-- Sellos pequeños para el CV doblado.
local function miniStamp(text, color, name)
  local cells, tw, th = textCells(text, 1, 1)
  local W, H = tw + 6, th + 6
  local spr, img = new(W, H)
  for x = 0, W - 1 do px(img, x, 0, color); px(img, x, H - 1, color) end
  for y = 0, H - 1 do px(img, 0, y, color); px(img, W - 1, y, color) end
  for _, c in ipairs(cells) do px(img, c[1] + 3, c[2] + 3, color) end
  save(spr, name)
end
miniStamp("OK", C.red, "cv_stamp_hired")
miniStamp("NO", C.blueDark, "cv_stamp_rejected")
