-- Palatro: genera todo el arte en pixel art con Aseprite.
-- Uso (desde la raíz del proyecto):
--   Aseprite.exe -b --script-param out=<carpeta png> --script-param src=<carpeta .aseprite> --script Art/Scripts/build_art.lua
-- Guarda cada sprite como .aseprite (para retocarlo a mano) y como .png (lo que usa Unity).
-- Estilo: "oficina de papel". 1 píxel del sprite = 4 unidades de UI en Unity.

local out = app.params.out
local src = app.params.src
assert(out and src, "Faltan los parámetros out y src")

-- ------------------------------------------------------------------ paleta

local function hex(h, a)
  local r = tonumber(h:sub(1, 2), 16)
  local g = tonumber(h:sub(3, 4), 16)
  local b = tonumber(h:sub(5, 6), 16)
  return app.pixelColor.rgba(r, g, b, a or 255)
end

local P = {
  k = hex("3b3340"), -- tinta / contorno
  x = hex("1e1a22"), -- negro
  w = hex("ffffff"), -- blanco
  p = hex("f4ecd8"), -- papel
  s = hex("e2d5b5"), -- papel sombra
  d = hex("c4b08a"), -- papel oscuro
  g = hex("d8dde2"), -- metal claro
  m = hex("9aa3ad"), -- metal
  n = hex("5e6670"), -- metal oscuro
  b = hex("3d7bd9"), B = hex("24508f"), c = hex("8fb8f0"), -- Tecnología
  v = hex("b25ac9"), V = hex("7a3a8e"), l = hex("dba3e8"), -- Creatividad
  o = hex("e8912f"), O = hex("a8601a"), y = hex("f5c07a"), -- Ventas
  e = hex("4fa45e"), E = hex("2f6e3b"), f = hex("9fd6a6"), -- Operaciones
  r = hex("c8433a"), R = hex("8a2a24"),                   -- rojo sello
  a = hex("e8b83a"), A = hex("a87d1e"),                   -- oro
  t = hex("b9845a"), T = hex("8f5f3b"),                   -- corcho / madera
  z = hex("7d7f86"), Z = hex("b5b7bd"),                   -- grises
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

local function rect(img, x0, y0, x1, y1, c)
  for y = y0, y1 do for x = x0, x1 do img:drawPixel(x, y, c) end end
end

-- Sprite a partir de filas de texto: cada carácter es una clave de P, "." es transparente.
local function ascii(name, rows)
  local h = #rows
  local w = #rows[1]
  local spr, img = new(w, h)
  for y = 1, h do
    local row = rows[y]
    assert(#row == w, name .. ": la fila " .. y .. " mide " .. #row .. " y debería medir " .. w)
    for x = 1, w do
      local ch = row:sub(x, x)
      if ch ~= "." then
        local c = P[ch]
        assert(c, name .. ": color desconocido '" .. ch .. "' en la fila " .. y)
        img:drawPixel(x - 1, y - 1, c)
      end
    end
  end
  save(spr, name)
end

-- ------------------------------------------------------------------ 9-slices y fondos

-- Ficha de papel de la carta (24x32, borde 6). Sombra de 1 px abajo a la derecha.
do
  local spr, img = new(24, 32)
  rect(img, 1, 1, 23, 31, app.pixelColor.rgba(0, 0, 0, 70))
  rect(img, 0, 0, 22, 30, P.k)
  rect(img, 1, 1, 21, 29, P.p)
  rect(img, 1, 1, 21, 1, P.w)
  rect(img, 1, 1, 1, 29, P.w)
  rect(img, 1, 29, 21, 29, P.s)
  rect(img, 21, 2, 21, 29, P.s)
  -- esquinas redondeadas
  img:drawPixel(0, 0, app.pixelColor.rgba(0, 0, 0, 0))
  img:drawPixel(22, 0, app.pixelColor.rgba(0, 0, 0, 0))
  img:drawPixel(0, 30, app.pixelColor.rgba(0, 0, 0, 0))
  img:drawPixel(22, 30, app.pixelColor.rgba(0, 0, 0, 0))
  save(spr, "card_paper")
end

-- Franja blanca para teñir con el color del sector (8x8, borde 2).
do
  local spr, img = new(8, 8)
  rect(img, 0, 0, 7, 7, P.w)
  rect(img, 0, 6, 7, 7, hex("c8c8c8"))
  rect(img, 0, 0, 7, 0, hex("eeeeee"))
  save(spr, "band")
end

-- Etiqueta redondeada para teñir (8x8, borde 3).
do
  local spr, img = new(8, 8)
  rect(img, 1, 0, 6, 7, hex("707070"))
  rect(img, 0, 1, 7, 6, hex("707070"))
  rect(img, 1, 1, 6, 6, P.w)
  rect(img, 1, 6, 6, 6, hex("d0d0d0"))
  save(spr, "tag")
end

-- Botón para teñir (16x16, borde 5): cara blanca y labio inferior más oscuro.
do
  local spr, img = new(16, 16)
  rect(img, 1, 0, 14, 15, P.k)
  rect(img, 0, 1, 15, 14, P.k)
  rect(img, 1, 1, 14, 14, P.w)
  rect(img, 1, 12, 14, 14, hex("a8a8a8"))
  rect(img, 2, 1, 13, 1, hex("ffffff"))
  save(spr, "button")
end

-- Hueco abierto del CV (16x16, borde 4): papel translúcido con borde de puntos.
do
  local spr, img = new(16, 16)
  rect(img, 1, 1, 14, 14, hex("f4ecd8", 150))
  local ink = hex("3b3340", 200)
  for i = 0, 15 do
    if i % 4 < 2 then
      img:drawPixel(i, 0, ink); img:drawPixel(i, 15, ink)
      img:drawPixel(0, i, ink); img:drawPixel(15, i, ink)
    end
  end
  save(spr, "slot_open")
end

-- Hueco cerrado (8x8, en mosaico): rayado oscuro.
do
  local spr, img = new(8, 8)
  for y = 0, 7 do for x = 0, 7 do
    if (x + y) % 4 == 0 then img:drawPixel(x, y, hex("5a5560", 200))
    else img:drawPixel(x, y, hex("2b2633", 170)) end
  end end
  save(spr, "slot_closed")
end

-- Corcho (32x32, en mosaico).
do
  local spr, img = new(32, 32)
  math.randomseed(7)
  rect(img, 0, 0, 31, 31, P.t)
  for i = 1, 140 do
    local x, y = math.random(0, 31), math.random(0, 31)
    local roll = math.random()
    local c = roll < 0.45 and P.T or (roll < 0.85 and hex("cf9e72") or hex("7a5233"))
    img:drawPixel(x, y, c)
  end
  save(spr, "cork")
end

-- Panel de madera oscura (16x16, borde 4).
do
  local spr, img = new(16, 16)
  rect(img, 1, 0, 14, 15, P.x)
  rect(img, 0, 1, 15, 14, P.x)
  rect(img, 1, 1, 14, 14, hex("4a3426"))
  rect(img, 1, 1, 14, 1, hex("6b4a33"))
  rect(img, 1, 1, 1, 14, hex("6b4a33"))
  rect(img, 1, 14, 14, 14, hex("33231a"))
  rect(img, 14, 2, 14, 14, hex("33231a"))
  save(spr, "panel_dark")
end

-- Marco de certificado para los jokers (24x24, borde 6): pergamino con doble filete dorado.
do
  local spr, img = new(24, 24)
  rect(img, 0, 0, 23, 23, P.A)
  rect(img, 1, 1, 22, 22, P.p)
  rect(img, 2, 2, 21, 2, P.a); rect(img, 2, 21, 21, 21, P.a)
  rect(img, 2, 2, 2, 21, P.a); rect(img, 21, 2, 21, 21, P.a)
  for _, c in ipairs({ { 4, 4 }, { 19, 4 }, { 4, 19 }, { 19, 19 } }) do
    img:drawPixel(c[1], c[2], P.A)
  end
  save(spr, "certificate")
end

-- ------------------------------------------------------------------ chincheta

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

-- ------------------------------------------------------------------ secciones

ascii("section_education", {
  "................",
  "................",
  ".......kk.......",
  ".....kkxxkk.....",
  "...kkxxxxxxkk...",
  ".kkxxxxxxxxxxkk.",
  "kxxxxxxxxxxxxxxk",
  ".kkxxxxxxxxxxkka",
  "...kkxxxxxxkk.a.",
  "....kzkkkkzk..a.",
  "....kzzzzzzk..a.",
  "....kzzzzzzk.aaa",
  ".....kkzzkk..aAa",
  ".......kk.......",
  "................",
  "................",
})

ascii("section_experience", {
  "................",
  "................",
  "......kkkk......",
  ".....kTkkTk.....",
  ".....kk..kk.....",
  ".kkkkkkkkkkkkkk.",
  ".kTttttttttttTk.",
  ".kttttttttttttk.",
  ".kttttttttttttk.",
  ".kTTTTTaaTTTTTk.",
  ".kttttkaakttttk.",
  ".kttttttttttttk.",
  ".kttttttttttttk.",
  ".kTTTTTTTTTTTTk.",
  ".kkkkkkkkkkkkkk.",
  "................",
})

ascii("section_skills", {
  "................",
  "......kkkk......",
  "....kkyyyykk....",
  "...kyywyyyyyk...",
  "...kywyyyyyyk...",
  "..kyyyyyyyyyyk..",
  "..kyyyyaayyyyk..",
  "..kyyyyaayyyyk..",
  "...kyyyaayyyk...",
  "....kyyaayyk....",
  ".....kaaaak.....",
  ".....kmmmmk.....",
  ".....kggggk.....",
  ".....kmmmmk.....",
  "......knnk......",
  ".......kk.......",
})

-- ------------------------------------------------------------------ sectores

ascii("sector_technology", {
  "................",
  ".kkkkkkkkkkkkkk.",
  ".kBBBBBBBBBBBBk.",
  ".kBbbbbbbbbbbBk.",
  ".kBbwbbbbbbbbBk.",
  ".kBbbwbbbbbbbBk.",
  ".kBbwbbwwwbbbBk.",
  ".kBbbbbbbbbbbBk.",
  ".kBBBBBBBBBBBBk.",
  ".kkkkkkkkkkkkkk.",
  "......kmmk......",
  "......kmmk......",
  "....kkmmmmkk....",
  "....kggggggk....",
  "....kkkkkkkk....",
  "................",
})

ascii("sector_creativity", {
  "................",
  "....kkkkkkkk....",
  "..kklllllllllk..",
  ".klllllllllllk..",
  ".kllrrllvvlllllk",
  ".kllrrllvvllaalk",
  "kllllllllllllaak",
  "kllbbllllllllllk",
  "klllllleellllllk",
  ".kllllleellllllk",
  ".kllllllllllllk.",
  "..kkllllllllkk..",
  "....kkkkkkkk....",
  "................",
  "................",
  "................",
})

ascii("sector_sales", {
  "................",
  "................",
  "................",
  "...........kkkk.",
  "...........kyok.",
  "...........kyok.",
  "...........kyok.",
  "......kkkk.kyok.",
  "......kyok.kyok.",
  "......kyok.kyok.",
  ".kkkk.kyok.kyok.",
  ".kyok.kyok.kyok.",
  ".kyok.kyok.kyok.",
  ".kyok.kyok.kyok.",
  ".kyok.kyok.kyok.",
  "kkkkkkkkkkkkkkkk",
})

ascii("sector_operations", {
  "................",
  "................",
  "...kkkkkkkkkk...",
  "..kffffffffffk..",
  ".kffffffffffffk.",
  ".kkkkkkkkkkkkkk.",
  ".keeeeeEEeeeeek.",
  ".keeeeeEEeeeeek.",
  ".keeeeeEEeeeeek.",
  ".keeeeeeeeeeeek.",
  ".kewwweeeeeeeek.",
  ".kewkweeeeeeeek.",
  ".kewwweeeeeeeek.",
  ".keeeeeeeeeeeek.",
  ".kEEEEEEEEEEEEk.",
  ".kkkkkkkkkkkkkk.",
})

-- ------------------------------------------------------------------ tienda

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

-- ------------------------------------------------------------------ jokers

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

-- ==================================================================
-- MENÚ PRINCIPAL
-- ==================================================================

-- Fuente de mapa de bits 5x7 para el logo ("#" = píxel).
local FONT57 = {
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

-- Fuente 3x5 para el sello.
local FONT35 = {
  C = { "###", "#..", "#..", "#..", "###" },
  O = { "###", "#.#", "#.#", "#.#", "###" },
  N = { "##.", "#.#", "#.#", "#.#", "#.#" },
  T = { "###", ".#.", ".#.", ".#.", ".#." },
  R = { "##.", "#.#", "##.", "#.#", "#.#" },
  A = { ".#.", "#.#", "###", "#.#", "#.#" },
  D = { "##.", "#.#", "#.#", "#.#", "##." },
}

-- Rejilla de máscara: mask[y][x] = true donde hay letra.
local function textMask(text, font, glyphW, glyphH, scale, spacing)
  local w = #text * (glyphW * scale + spacing) - spacing
  local h = glyphH * scale
  local mask = {}
  for y = 0, h - 1 do mask[y] = {} end
  for i = 1, #text do
    local glyph = font[text:sub(i, i)]
    assert(glyph, "Falta la letra " .. text:sub(i, i))
    local ox = (i - 1) * (glyphW * scale + spacing)
    for gy = 1, glyphH do
      for gx = 1, glyphW do
        if glyph[gy]:sub(gx, gx) == "#" then
          for sy = 0, scale - 1 do for sx = 0, scale - 1 do
            mask[(gy - 1) * scale + sy][ox + (gx - 1) * scale + sx] = true
          end end
        end
      end
    end
  end
  return mask, w, h
end

-- Logo: letras de papel recortado con contorno de tinta, sombra y subrayado de rotulador.
do
  local scale, spacing, pad = 3, 3, 2
  local mask, tw, th = textMask("PALATRO", FONT57, 5, 7, scale, spacing)
  local W, H = tw + pad * 2 + 2, th + pad * 2 + 8
  local spr, img = new(W, H)
  local function inMask(x, y)
    local row = mask[y - pad]
    return row ~= nil and row[x - pad] == true
  end
  local shadow = app.pixelColor.rgba(0, 0, 0, 110)
  -- sombra
  for y = 0, H - 1 do for x = 0, W - 1 do
    if inMask(x - 2, y - 2) then img:drawPixel(x, y, shadow) end
  end end
  -- contorno
  for y = 0, H - 1 do for x = 0, W - 1 do
    if not inMask(x, y) then
      for dy = -1, 1 do for dx = -1, 1 do
        if inMask(x + dx, y + dy) then img:drawPixel(x, y, P.k) end
      end end
    end
  end end
  -- relleno de papel con la parte baja sombreada
  for y = 0, H - 1 do for x = 0, W - 1 do
    if inMask(x, y) then
      local t = (y - pad) / th
      img:drawPixel(x, y, t > 0.7 and P.s or P.p)
    end
  end end
  -- subrayado de rotulador rojo, un poco ondulado
  local base = pad + th + 4
  for x = 2, W - 5 do
    local wobble = (x % 11 < 5) and 0 or 1
    for t = 0, 1 do img:drawPixel(x, base + wobble + t, P.r) end
    img:drawPixel(x, base + wobble + 2, P.R)
  end
  save(spr, "logo_palatro")
end

-- Sello de tampón: doble marco con huecos de tinta. Las letras van enteras para que se lean.
local function stamp(text, color, name, seed)
  local mask, tw, th = textMask(text, FONT57, 5, 7, 1, 1)
  local W, H = tw + 10, th + 8
  local spr, img = new(W, H)
  math.randomseed(seed)
  local function ink(x, y, dropout)
    if math.random() < dropout then return end -- tinta que no ha cogido
    img:drawPixel(x, y, color)
  end
  for x = 0, W - 1 do ink(x, 0, 0.15); ink(x, H - 1, 0.15); ink(x, 2, 0.1); ink(x, H - 3, 0.1) end
  for y = 0, H - 1 do ink(0, y, 0.15); ink(W - 1, y, 0.15) end
  for y = 2, H - 3 do ink(2, y, 0.1); ink(W - 3, y, 0.1) end
  for y = 0, th - 1 do for x = 0, tw - 1 do
    if mask[y][x] then ink(x + 5, y + 4, 0) end
  end end
  save(spr, name)
end

stamp("CONTRATADO", P.r, "stamp_hired", 11)
stamp("SALTADA", P.B, "stamp_skipped", 23)

-- ------------------------------------------------------------------ tipos de empresa (pantalla de la tanda)

-- Pocha: un chiringuito con toldo de rayas.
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

-- Tocha: edificio de oficinas.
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

-- Jefe: rascacielos oscuro con ventanas que parecen ojos.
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

-- Post-it para el panel de opciones (16x16, borde 4).
do
  local spr, img = new(16, 16)
  rect(img, 1, 1, 15, 15, app.pixelColor.rgba(0, 0, 0, 70))
  rect(img, 0, 0, 14, 14, hex("f7e26b"))
  rect(img, 0, 0, 14, 2, hex("f2d64e"))      -- tira adhesiva
  rect(img, 0, 13, 14, 14, hex("e3c94a"))
  rect(img, 13, 3, 14, 14, hex("e3c94a"))
  save(spr, "postit")
end

-- Casilla de formulario: vacía y marcada (12x12).
do
  local spr, img = new(12, 12)
  rect(img, 0, 0, 11, 11, P.k)
  rect(img, 1, 1, 10, 10, P.p)
  rect(img, 1, 1, 10, 1, P.w)
  save(spr, "checkbox_off")

  spr, img = new(12, 12)
  rect(img, 0, 0, 11, 11, P.k)
  rect(img, 1, 1, 10, 10, P.p)
  for i = 2, 9 do
    img:drawPixel(i, i, P.r); img:drawPixel(i + 1, i, P.r)
    img:drawPixel(11 - i, i, P.r); img:drawPixel(10 - i, i, P.r)
  end
  save(spr, "checkbox_on")
end

-- Riel del deslizador (12x6, borde 3 por los lados).
do
  local spr, img = new(12, 6)
  rect(img, 1, 0, 10, 5, P.k)
  rect(img, 0, 1, 11, 4, P.k)
  rect(img, 1, 1, 10, 4, hex("2b2633"))
  rect(img, 1, 4, 10, 4, hex("4a4352"))
  save(spr, "slider_track")
end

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
