# 오캉과 엄마 데모 배경 모델 생성 스크립트 (Blender 5.x)
# 사용: blender -b -P make_scenery.py -- <출력 폴더>
# 각 모델을 저폴리 스타일로 만들어 FBX로 내보낸다. Unity에서 Resources/Scenery 로 불러 쓴다.
import bpy, bmesh, math, random, sys, os

OUT = sys.argv[sys.argv.index("--") + 1] if "--" in sys.argv else os.path.dirname(__file__)
random.seed(7)
_mats = {}


def mat(name, rgb, emit=0.0):
    key = name
    if key in _mats:
        return _mats[key]
    m = bpy.data.materials.new(name)
    m.diffuse_color = (rgb[0], rgb[1], rgb[2], 1)
    bsdf = m.node_tree.nodes.get("Principled BSDF")
    if bsdf:
        bsdf.inputs["Base Color"].default_value = (rgb[0], rgb[1], rgb[2], 1)
        bsdf.inputs["Roughness"].default_value = 0.7
        if emit > 0:
            bsdf.inputs["Emission Color"].default_value = (rgb[0], rgb[1], rgb[2], 1)
            bsdf.inputs["Emission Strength"].default_value = emit
    _mats[key] = m
    return m


def clear():
    bpy.ops.object.select_all(action="SELECT")
    bpy.ops.object.delete()
    for block in (bpy.data.meshes, bpy.data.materials):
        for b in list(block):
            if b.users == 0:
                block.remove(b)
    _mats.clear()


def setm(o, m):
    o.data.materials.clear()
    o.data.materials.append(m)
    return o


def box(loc, size, m, rot=(0, 0, 0)):
    bpy.ops.mesh.primitive_cube_add(size=1, location=loc, rotation=rot)
    o = bpy.context.active_object
    o.scale = size
    return setm(o, m)


def cyl(loc, r, h, m, verts=12, r2=None, rot=(0, 0, 0)):
    if r2 is None:
        bpy.ops.mesh.primitive_cylinder_add(vertices=verts, radius=r, depth=h, location=loc, rotation=rot)
    else:
        bpy.ops.mesh.primitive_cone_add(vertices=verts, radius1=r, radius2=r2, depth=h, location=loc, rotation=rot)
    return setm(bpy.context.active_object, m)


def sphere(loc, r, m, sub=2, scale=(1, 1, 1)):
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=sub, radius=r, location=loc)
    o = bpy.context.active_object
    o.scale = scale
    return setm(o, m)


def roof(loc, w, d, h, m, overhang=0.25):
    # 처마가 들린 일본식 지붕 (사각뿔대)
    bpy.ops.mesh.primitive_cone_add(vertices=4, radius1=1, radius2=0.35, depth=h, location=loc, rotation=(0, 0, math.pi / 4))
    o = bpy.context.active_object
    o.scale = ((w + overhang) * 0.7071, (d + overhang) * 0.7071, 1)
    return setm(o, m)


def finish(name, keep_children=None):
    objs = [o for o in bpy.context.scene.objects if o.type == "MESH"]
    keep_children = keep_children or []
    joinable = [o for o in objs if o.name not in keep_children]
    bpy.ops.object.select_all(action="DESELECT")
    for o in joinable:
        o.select_set(True)
    bpy.context.view_layer.objects.active = joinable[0]
    bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
    bpy.ops.object.join()
    root = bpy.context.active_object
    root.name = name
    # 원점을 바닥 중앙으로
    bpy.context.scene.cursor.location = (0, 0, 0)
    bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
    for c in keep_children:
        ch = bpy.data.objects[c]
        bpy.ops.object.select_all(action="DESELECT")
        ch.select_set(True)
        bpy.context.view_layer.objects.active = ch
        bpy.ops.object.transform_apply(location=False, rotation=True, scale=True)
        ch.parent = root
    for o in bpy.context.scene.objects:
        if o.type == "MESH":
            for p in o.data.polygons:
                p.use_smooth = False
    bpy.ops.object.select_all(action="SELECT")
    path = os.path.join(OUT, name + ".fbx")
    bpy.ops.export_scene.fbx(filepath=path, use_selection=True, apply_scale_options="FBX_SCALE_ALL",
                             axis_forward="-Z", axis_up="Y", bake_space_transform=True,
                             object_types={"MESH"}, mesh_smooth_type="FACE", add_leaf_bones=False)
    print("EXPORTED", path)


# ---------------------------------------------------------------- 광안대교
def bridge():
    clear()
    white = mat("BridgeWhite", (0.93, 0.94, 0.96))
    deck = mat("BridgeDeck", (0.55, 0.58, 0.64))
    cable = mat("BridgeCable", (0.85, 0.88, 0.95))
    light = mat("BridgeLight", (0.45, 0.75, 1.0), 2.0)
    L = 34.0
    box((0, 0, 3.0), (L, 2.2, 0.35), deck)
    box((0, 0, 2.6), (L, 1.8, 0.3), white)
    box((0, 1.15, 3.3), (L, 0.08, 0.25), white)
    box((0, -1.15, 3.3), (L, 0.08, 0.25), white)
    # 교각
    for x in range(-16, 17, 4):
        if abs(x) in (8,):
            continue
        cyl((x, 0, 1.25), 0.3, 2.5, white, 8)
    # 주탑 2개
    for tx in (-8, 8):
        for side in (-1, 1):
            box((tx, side * 1.0, 5.2), (0.45, 0.45, 10.4), white)
        box((tx, 0, 9.6), (0.5, 2.4, 0.5), white)
        box((tx, 0, 6.6), (0.4, 2.2, 0.35), white)
        # 케이블 (현수선 근사)
        for side in (-1, 1):
            for seg in range(-4, 4):
                x0 = tx + seg * 2.0
                x1 = x0 + 2.0

                def hy(x):
                    d = abs(x - tx)
                    return 10.0 - 6.4 * min(d / 8.0, 1.0) ** 0.7 + 0.3

                z0, z1 = hy(x0), hy(x1)
                mx, mz = (x0 + x1) / 2, (z0 + z1) / 2
                ang = math.atan2(z1 - z0, x1 - x0)
                ln = math.hypot(x1 - x0, z1 - z0)
                box((mx, side * 1.0, mz), (ln, 0.08, 0.08), cable, rot=(0, -ang, 0))
                # 수직 행어
                box((x0, side * 1.0, (z0 + 3.3) / 2), (0.04, 0.04, z0 - 3.3), cable)
    # 조명
    for x in range(-16, 17, 2):
        sphere((x, 1.2, 3.55), 0.12, light, 1)
        sphere((x, -1.2, 3.55), 0.12, light, 1)
    finish("Bridge")


# ---------------------------------------------------------------- 해운대 마천루
def skyline():
    clear()
    glass = mat("Glass", (0.42, 0.66, 0.88))
    glass2 = mat("Glass2", (0.55, 0.78, 0.95))
    band = mat("Band", (0.95, 0.97, 1.0))
    roofm = mat("Roof", (0.75, 0.8, 0.88))
    spots = [(-3.0, 0, 12, 1.6), (0.0, 0.6, 16, 1.9), (3.2, -0.2, 13, 1.7), (-5.6, 1.2, 8, 1.4), (5.8, 1.0, 9, 1.5),
             (-1.6, 2.6, 7, 1.3), (1.8, 2.8, 6.5, 1.4), (7.8, -0.6, 5.5, 1.3), (-7.8, -0.4, 5, 1.2)]
    for i, (x, y, h, w) in enumerate(spots):
        g = glass if i % 2 == 0 else glass2
        if i < 3:
            cyl((x, y, h / 2), w * 0.6, h, g, 8, r2=w * 0.45)
            cyl((x, y, h + 0.6), 0.08, 1.2, band, 6)
        else:
            box((x, y, h / 2), (w, w, h), g)
            box((x, y, h + 0.15), (w * 0.8, w * 0.8, 0.3), roofm)
        for k in range(1, int(h / 1.6)):
            if i < 3:
                r = w * 0.6 - (w * 0.15) * (k * 1.6 / h)
                cyl((x, y, k * 1.6), r + 0.03, 0.12, band, 8)
            else:
                box((x, y, k * 1.6), (w + 0.05, w + 0.05, 0.12), band)
    finish("Skyline")


# ---------------------------------------------------------------- 등대 (부산 빨간 등대)
def lighthouse():
    clear()
    red = mat("LhRed", (0.88, 0.2, 0.18))
    white = mat("LhWhite", (0.97, 0.97, 0.97))
    lamp = mat("LhLamp", (1.0, 0.92, 0.5), 3.0)
    rock = mat("LhRock", (0.55, 0.5, 0.46))
    cyl((0, 0, 0.3), 1.6, 0.6, rock, 7)
    cyl((0, 0, 2.6), 0.62, 4.0, red, 12, r2=0.45)
    for z in (1.4, 2.6, 3.8):
        cyl((0, 0, z), 0.6 - (z - 0.6) * 0.04, 0.3, white, 12)
    cyl((0, 0, 4.75), 0.7, 0.15, white, 12)
    cyl((0, 0, 5.15), 0.35, 0.65, lamp, 10)
    cyl((0, 0, 5.75), 0.48, 0.55, red, 10, r2=0.05)
    finish("Lighthouse")


# ---------------------------------------------------------------- 오사카성
def castle():
    clear()
    stone = mat("CsStone", (0.62, 0.6, 0.56))
    wall = mat("CsWall", (0.97, 0.97, 0.94))
    roofm = mat("CsRoof", (0.3, 0.6, 0.52))
    gold = mat("CsGold", (0.95, 0.75, 0.25), 0.4)
    dark = mat("CsDark", (0.2, 0.22, 0.25))
    cyl((0, 0, 1.0), 5.2, 2.0, stone, 4, r2=4.2, rot=(0, 0, math.pi / 4))
    z = 2.0
    w = 5.0
    for tier in range(5):
        h = 1.25 if tier < 4 else 1.1
        box((0, 0, z + h / 2), (w, w * 0.82, h), wall)
        # 창문 줄
        for s in (-1, 1):
            for k in range(-2, 3):
                box((k * w * 0.18, s * w * 0.41, z + h * 0.55), (w * 0.08, 0.05, h * 0.3), dark)
        roof((0, 0, z + h + 0.3), w, w * 0.82, 0.6, roofm, 0.9)
        # 금장 박공
        box((0, w * 0.45, z + h + 0.45), (w * 0.35, 0.1, 0.25), gold)
        z += h + 0.6
        w *= 0.8
    roof((0, 0, z + 0.4), w * 1.3, w * 1.1, 0.9, roofm, 0.4)
    for s in (-1, 1):
        sphere((s * w * 0.5, 0, z + 0.95), 0.25, gold, 1, (0.8, 0.5, 1.4))
    finish("OsakaCastle")


# ---------------------------------------------------------------- 츠텐카쿠풍 전망탑
def tower():
    clear()
    steel = mat("TwSteel", (0.78, 0.8, 0.84))
    deck = mat("TwDeck", (0.95, 0.95, 0.97))
    neon = mat("TwNeon", (1.0, 0.45, 0.6), 1.5)
    for sx in (-1, 1):
        for sy in (-1, 1):
            box((sx * 1.0, sy * 1.0, 2.5), (0.35, 0.35, 5.2), steel, rot=(sy * 0.12, -sx * 0.12, 0))
    box((0, 0, 1.2), (2.4, 2.4, 0.3), steel)
    box((0, 0, 3.6), (1.8, 1.8, 0.25), steel)
    cyl((0, 0, 7.0), 0.55, 4.0, steel, 8)
    cyl((0, 0, 9.4), 1.1, 1.3, deck, 8)
    cyl((0, 0, 8.65), 1.15, 0.25, neon, 8)
    cyl((0, 0, 10.4), 0.8, 0.8, deck, 8, r2=0.4)
    cyl((0, 0, 11.6), 0.08, 1.8, steel, 6)
    sphere((0, 0, 12.5), 0.18, neon, 1)
    finish("Tower")


# ---------------------------------------------------------------- 도톤보리 상점가
def shops():
    clear()
    walls = [mat("ShW0", (0.96, 0.9, 0.8)), mat("ShW1", (0.85, 0.6, 0.45)), mat("ShW2", (0.75, 0.82, 0.9)),
             mat("ShW3", (0.92, 0.8, 0.6))]
    signs = [mat("Sg0", (1.0, 0.3, 0.3), 1.5), mat("Sg1", (1.0, 0.85, 0.2), 1.5), mat("Sg2", (0.3, 0.85, 1.0), 1.5),
             mat("Sg3", (1.0, 0.45, 0.85), 1.5), mat("Sg4", (0.4, 1.0, 0.5), 1.5)]
    dark = mat("ShDark", (0.25, 0.22, 0.22))
    lantern = mat("ShLantern", (1.0, 0.35, 0.2), 1.2)
    crab = mat("ShCrab", (0.92, 0.25, 0.18))
    x = -9.0
    i = 0
    while x < 9.0:
        w = random.uniform(1.6, 2.4)
        h = random.uniform(3.0, 6.5)
        cx = x + w / 2
        box((cx, 0, h / 2), (w - 0.1, 2.2, h), walls[i % 4])
        box((cx, -1.12, 0.6), (w * 0.8, 0.05, 1.0), dark)
        # 세로 간판
        sg = signs[i % 5]
        box((cx + w * 0.35, -1.3, h * 0.6), (0.25, 0.25, h * 0.55), sg)
        # 가로 간판
        box((cx, -1.2, h - 0.5), (w * 0.85, 0.12, 0.6), signs[(i + 2) % 5])
        # 등롱
        for k in (-1, 1):
            sphere((cx + k * w * 0.3, -1.3, 1.4), 0.18, lantern, 1, (1, 1, 1.3))
        x += w
        i += 1
    # 큰 게 간판
    sphere((-3.0, -1.6, 5.8), 1.0, crab, 2, (1.3, 0.6, 0.8))
    for s in (-1, 1):
        for k in range(3):
            box((-3.0 + s * (1.3 + k * 0.1), -1.7, 5.4 - k * 0.3), (0.9, 0.18, 0.18), crab, rot=(0, s * (0.5 + k * 0.2), 0))
        sphere((-3.0 + s * 1.9, -1.8, 6.6), 0.35, crab, 1, (1.2, 0.6, 0.8))
    # 다리 + 운하
    finish("Shops")


# ---------------------------------------------------------------- 벚나무 / 소나무
def trees():
    clear()
    trunk = mat("Trunk", (0.45, 0.3, 0.22))
    pink = mat("Blossom", (1.0, 0.72, 0.82))
    pink2 = mat("Blossom2", (0.98, 0.82, 0.9))
    cyl((0, 0, 1.0), 0.22, 2.0, trunk, 6, r2=0.14)
    for k in range(6):
        a = k * math.pi / 3
        sphere((math.cos(a) * 0.9, math.sin(a) * 0.9, 2.3 + (k % 2) * 0.4), 0.9, pink if k % 2 else pink2, 1)
    sphere((0, 0, 3.0), 1.1, pink2, 1)
    finish("CherryTree")

    clear()
    trunk = mat("Trunk", (0.45, 0.3, 0.22))
    green = mat("Pine", (0.25, 0.55, 0.35))
    green2 = mat("Pine2", (0.32, 0.65, 0.4))
    cyl((0, 0, 0.8), 0.2, 1.6, trunk, 6)
    for k, (z, r) in enumerate([(1.8, 1.3), (2.8, 1.0), (3.6, 0.7)]):
        cyl((0, 0, z), r, 1.3, green if k % 2 == 0 else green2, 7, r2=0.05)
    finish("PineTree")


# ---------------------------------------------------------------- 산
def mountain():
    clear()
    g1 = mat("Mt1", (0.42, 0.66, 0.45))
    g2 = mat("Mt2", (0.55, 0.75, 0.5))
    rock = mat("MtRock", (0.6, 0.58, 0.52))
    bpy.ops.mesh.primitive_ico_sphere_add(subdivisions=3, radius=6)
    o = bpy.context.active_object
    bm = bmesh.new()
    bm.from_mesh(o.data)
    for v in bm.verts:
        n = 1.0 + random.uniform(-0.12, 0.12)
        v.co *= n
        if v.co.z < 0:
            v.co.z = 0
    bm.to_mesh(o.data)
    bm.free()
    o.scale = (1.4, 1.0, 0.75)
    o.data.materials.append(g1)
    o.data.materials.append(g2)
    o.data.materials.append(rock)
    for p in o.data.polygons:
        p.material_index = random.choice([0, 0, 1, 2]) if p.center.z > 2.5 else random.choice([0, 1])
    sphere((4.5, 2.0, 0), 3.5, g2, 2, (1.2, 1, 0.8))
    finish("Mountain")


# ---------------------------------------------------------------- 어선
def boat():
    clear()
    hull = mat("BtHull", (0.2, 0.45, 0.8))
    hull2 = mat("BtHull2", (0.96, 0.96, 0.96))
    cabin = mat("BtCabin", (0.98, 0.96, 0.9))
    red = mat("BtRed", (0.9, 0.25, 0.2))
    win = mat("BtWin", (0.3, 0.45, 0.6))
    bpy.ops.mesh.primitive_cube_add(size=1, location=(0, 0, 0.45))
    o = bpy.context.active_object
    o.scale = (4.0, 1.6, 0.9)
    bpy.ops.object.transform_apply(scale=True)
    bm = bmesh.new()
    bm.from_mesh(o.data)
    for v in bm.verts:
        if v.co.x > 0:
            v.co.y *= 0.35 if v.co.z > 0.4 else 0.1
            v.co.x *= 1.15
        if v.co.z < 0.45:
            v.co.y *= 0.7
    bm.to_mesh(o.data)
    bm.free()
    setm(o, hull)
    box((-0.2, 0, 0.95), (4.0, 1.5, 0.12), hull2)
    box((-0.6, 0, 1.5), (1.5, 1.1, 1.0), cabin)
    box((-0.6, 0, 2.05), (1.7, 1.3, 0.12), red)
    box((0.16, 0, 1.6), (0.02, 0.9, 0.4), win)
    cyl((-0.6, 0, 2.8), 0.05, 1.5, cabin, 6)
    box((-0.6, 0, 3.4), (0.05, 0.6, 0.35), red)
    finish("Boat")


# ---------------------------------------------------------------- 갈매기 (날개 분리: 유니티에서 퍼덕임)
def gull():
    clear()
    white = mat("GlWhite", (0.98, 0.98, 0.98))
    gray = mat("GlGray", (0.6, 0.64, 0.7))
    beak = mat("GlBeak", (1.0, 0.75, 0.2))
    sphere((0, 0, 0), 0.35, white, 2, (1.6, 0.8, 0.8))
    sphere((0.5, 0, 0.12), 0.2, white, 1)
    cyl((0.78, 0, 0.1), 0.06, 0.22, beak, 6, r2=0.0, rot=(0, math.pi / 2, 0))
    box((-0.6, 0, 0.0), (0.35, 0.25, 0.05), gray)
    for name, s in (("WingL", 1), ("WingR", -1)):
        bpy.ops.mesh.primitive_cube_add(size=1, location=(0, s * 0.6, 0.05))
        w = bpy.context.active_object
        w.scale = (0.45, 1.0, 0.04)
        bpy.ops.object.transform_apply(location=False, scale=True)
        bm = bmesh.new()
        bm.from_mesh(w.data)
        for v in bm.verts:
            if abs(v.co.y) > 0.3:
                v.co.x -= 0.15
                v.co.x *= 0.6
        bm.to_mesh(w.data)
        bm.free()
        w.data.materials.append(white)
        w.data.materials.append(gray)
        for p in w.data.polygons:
            p.material_index = 1 if abs(p.center.y) > 0.45 else 0
        # 날개 회전축을 몸통 쪽으로
        bpy.context.scene.cursor.location = (0, s * 0.12, 0.05)
        bpy.ops.object.origin_set(type="ORIGIN_CURSOR")
        w.name = name
    finish("Seagull", keep_children=["WingL", "WingR"])


# ---------------------------------------------------------------- 구름
def cloud():
    clear()
    c1 = mat("Cloud", (1.0, 1.0, 1.0))
    c2 = mat("CloudShade", (0.9, 0.93, 0.98))
    for k, (x, y, z, r) in enumerate([(0, 0, 0.6, 1.4), (1.4, 0.2, 0.4, 1.0), (-1.4, -0.1, 0.35, 1.0), (0.6, 0.6, 1.2, 0.9),
                                       (-0.6, -0.4, 1.0, 0.85), (2.4, 0, 0.2, 0.6), (-2.3, 0.2, 0.15, 0.6)]):
        sphere((x, y, z), r, c1 if k % 3 else c2, 2, (1, 0.9, 0.75))
    finish("Cloud")


for fn in (bridge, skyline, lighthouse, castle, tower, shops, trees, mountain, boat, gull, cloud):
    fn()
print("ALL DONE")
