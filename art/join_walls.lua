-- Joins the wall parts into the 47 tiles that fit any neighbours. Run by export.py.
--
-- The parts are drawn as a wall of 2 by 2 tiles, with a tile of inner corners to its right. Every tile is
-- put together from four quarters, each taken from where the drawing has the same neighbours.
-- The tiles come in the order of their neighbours, which scenes/level_tiles.tres relies on.

local QUARTER = 16
local COLUMNS = 8
local N, E, S, W, NE, SE, SW, NW = 1, 2, 4, 8, 16, 32, 64, 128

local function has(neighbours, side) return neighbours & side ~= 0 end

-- A diagonal neighbour only shows when both sides next to it are walls too.
local function isDistinct(neighbours)
  for diagonal, sides in pairs({ [NE] = N | E, [SE] = S | E, [SW] = S | W, [NW] = N | W }) do
    if has(neighbours, diagonal) and neighbours & sides ~= sides then return false end
  end
  return true
end

-- right and bottom are 0 or 1 and say which quarter of the tile this is.
local function partFor(neighbours, right, bottom)
  local beside = has(neighbours, right == 1 and E or W)
  local above = has(neighbours, bottom == 1 and S or N)
  local diagonal = bottom == 1 and (right == 1 and SE or SW) or (right == 1 and NE or NW)
  if beside and above and not has(neighbours, diagonal) then
    return 4 + right, bottom
  end
  -- The outer ring of the drawing has the edges, the quarters further in have none.
  local column = beside and 2 - right or 3 * right
  local row = above and 2 - bottom or 3 * bottom
  return column, row
end

local source = app.open(app.params.parts)
-- Either "only" or "without" may name a layer outside of any group.
local named = app.params.only or app.params.without
if named then
  local found = false
  for _, layer in ipairs(source.layers) do
    local isNamed = layer.name == named
    found = found or isNamed
    if app.params.only then layer.isVisible = isNamed elseif isNamed then layer.isVisible = false end
  end
  assert(found, "no layer named " .. named .. " outside of a group")
end
local parts = Image(source.width, source.height, ColorMode.RGB)
parts:drawSprite(source, 1)

local size = 2 * QUARTER
local joined = Sprite(COLUMNS * size, 6 * size, ColorMode.RGB)
local tiles = joined.cels[1].image:clone()
local index = 0
for neighbours = 0, 255 do
  if isDistinct(neighbours) then
    for right = 0, 1 do
      for bottom = 0, 1 do
        local column, row = partFor(neighbours, right, bottom)
        local part = Image(parts, Rectangle(column * QUARTER, row * QUARTER, QUARTER, QUARTER))
        tiles:drawImage(part, Point(index % COLUMNS * size + right * QUARTER, index // COLUMNS * size + bottom * QUARTER))
      end
    end
    index = index + 1
  end
end
assert(index == 47)
joined.cels[1].image = tiles
joined:saveCopyAs(app.params.tiles)
